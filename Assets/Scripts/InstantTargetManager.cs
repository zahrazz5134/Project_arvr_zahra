using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Vuforia;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Mengelola 5 target pengenalan objek Vuforia secara independen melalui Instant Image Targets
    /// (dibuat langsung dari Assets/StreamingAssets/VuforiaTargets/*.png saat runtime),
    /// dilengkapi Sticky AR Anchor agar model tidak hilang saat tangan menutupi kartu target.
    /// </summary>
    public class InstantTargetManager : MonoBehaviour
    {
        public static InstantTargetManager Instance { get; private set; }

        public class TargetSlot
        {
            public ObjectSpec spec;
            public ObserverBehaviour observer;
            public GameObject targetModel;
            public bool isPhysicallyTracked;
        }

        public readonly List<TargetSlot> slots = new List<TargetSlot>();
        public int activeIndex { get; private set; } = 0;
        public int activeStepIndex { get; private set; } = 0;
        public bool isStickyStageLocked { get; private set; } = false;
        public bool isAnyPhysicalTargetTracked { get; private set; } = false;
        public bool isTargetsInitialized { get; private set; } = false;

        public event Action OnStateRefreshed;

        private GameObject stageAnchor;
        private GameObject stageModelInstance;
        private StudioVRChamberBuilder vrChamber;
        private ObjectManipulationController manipulator;
        private Camera mainCam;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            QualitySettings.antiAliasing = 0;
            ConfigureSafeARCamera();

            manipulator = GetComponent<ObjectManipulationController>() ?? gameObject.AddComponent<ObjectManipulationController>();
            vrChamber = GetComponent<StudioVRChamberBuilder>() ?? gameObject.AddComponent<StudioVRChamberBuilder>();
        }

        private void Start()
        {
            ConfigureSafeARCamera();
            if (mainCam != null) vrChamber.EnsureChamberBuilt(mainCam.transform);

            if (VuforiaApplication.Instance != null)
            {
                VuforiaApplication.Instance.OnVuforiaStarted += HandleVuforiaStarted;
            }

            // Bangun slot awal agar mode pratinjau / Editor langsung siap
            BuildOfflinePreviewSlots();
            SelectObject(0, keepSticky: true);
        }

        private void OnDestroy()
        {
            if (VuforiaApplication.Instance != null)
            {
                VuforiaApplication.Instance.OnVuforiaStarted -= HandleVuforiaStarted;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].observer != null)
                {
                    slots[i].observer.OnTargetStatusChanged -= HandleTargetStatusChanged;
                }
            }
        }

        private void ConfigureSafeARCamera()
        {
            mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject arGo = GameObject.Find("ARCamera");
                if (arGo != null) mainCam = arGo.GetComponent<Camera>();
            }

            if (mainCam != null)
            {
                mainCam.allowMSAA = false;
                mainCam.allowHDR = false;
                mainCam.useOcclusionCulling = false;
                mainCam.nearClipPlane = 0.015f;
                mainCam.farClipPlane = 45f;
            }
        }

        private void BuildOfflinePreviewSlots()
        {
            slots.Clear();
            foreach (var spec in ObjectCatalogData.Items)
            {
                slots.Add(new TargetSlot
                {
                    spec = spec,
                    observer = null,
                    targetModel = null,
                    isPhysicallyTracked = false
                });
            }
        }

        private void HandleVuforiaStarted()
        {
            if (!isTargetsInitialized)
            {
                StartCoroutine(RegisterRuntimeVuforiaTargetsAsync());
            }
        }

        private IEnumerator RegisterRuntimeVuforiaTargetsAsync()
        {
            isTargetsInitialized = true;
            if (VuforiaBehaviour.Instance == null || VuforiaBehaviour.Instance.ObserverFactory == null)
            {
                yield break;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                TargetSlot slot = slots[i];
                string fileName = slot.spec.targetId + ".png";
                string fullPath = Path.Combine(Application.streamingAssetsPath, "VuforiaTargets", fileName);
                Texture2D loadedTex = null;

                if (fullPath.Contains("://") || fullPath.Contains(":///"))
                {
                    using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(fullPath, false))
                    {
                        yield return uwr.SendWebRequest();
                        if (uwr.result == UnityWebRequest.Result.Success)
                        {
                            loadedTex = DownloadHandlerTexture.GetContent(uwr);
                        }
                    }
                }
                else if (File.Exists(fullPath))
                {
                    byte[] raw = File.ReadAllBytes(fullPath);
                    loadedTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    loadedTex.LoadImage(raw);
                }

                if (loadedTex != null)
                {
                    try
                    {
                        ImageTargetBehaviour itb = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(
                            loadedTex,
                            slot.spec.targetWidthMeters,
                            slot.spec.targetId
                        );

                        if (itb != null)
                        {
                            itb.gameObject.name = "VuforiaTarget_" + slot.spec.targetId;
                            slot.observer = itb;
                            slot.targetModel = ProceduralModelsFactory.CreateModelForTarget(slot.spec.targetId, itb.transform);
                            slot.targetModel.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                            slot.targetModel.SetActive(false);

                            itb.OnTargetStatusChanged -= HandleTargetStatusChanged;
                            itb.OnTargetStatusChanged += HandleTargetStatusChanged;
                            Debug.Log("[InstantTargetManager] Registered Vuforia target: " + slot.spec.targetId);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[InstantTargetManager] CreateImageTarget warning for " + slot.spec.targetId + ": " + ex.Message);
                    }
                }

                yield return null;
            }

            OnStateRefreshed?.Invoke();
        }

        private void HandleTargetStatusChanged(ObserverBehaviour obs, TargetStatus status)
        {
            bool tracked = status.Status == Status.TRACKED ||
                           status.Status == Status.EXTENDED_TRACKED ||
                           status.Status == Status.LIMITED;

            int foundIdx = -1;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].observer == obs)
                {
                    slots[i].isPhysicallyTracked = tracked;
                    if (tracked) foundIdx = i;
                }
            }

            bool anyNow = false;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].isPhysicallyTracked) anyNow = true;
            }
            isAnyPhysicalTargetTracked = anyNow;

            if (foundIdx >= 0 && !vrChamber.isVRChamberActive)
            {
                // Saat target fisik ditemukan, kunci stage sticky agar saat tangan diangkat model tidak lenyap!
                activeIndex = foundIdx;
                activeStepIndex = 0;
                isStickyStageLocked = true;
                RebuildStageModel();
            }

            RefreshVisibility();
            OnStateRefreshed?.Invoke();
        }

        public void SelectObject(int index, bool keepSticky = true)
        {
            if (slots.Count == 0) return;
            activeIndex = ((index % slots.Count) + slots.Count) % slots.Count;
            activeStepIndex = 0;
            if (keepSticky) isStickyStageLocked = true;
            RebuildStageModel();
            RefreshVisibility();
            OnStateRefreshed?.Invoke();
        }

        public void NextStep()
        {
            ObjectSpec spec = GetActiveSpec();
            if (spec.steps == null || spec.steps.Length == 0) return;
            activeStepIndex = (activeStepIndex + 1) % spec.steps.Length;
            if (manipulator != null) manipulator.SetCalloutStep(spec.steps[activeStepIndex]);
            OnStateRefreshed?.Invoke();
        }

        public void PrevStep()
        {
            ObjectSpec spec = GetActiveSpec();
            if (spec.steps == null || spec.steps.Length == 0) return;
            activeStepIndex = ((activeStepIndex - 1) + spec.steps.Length) % spec.steps.Length;
            if (manipulator != null) manipulator.SetCalloutStep(spec.steps[activeStepIndex]);
            OnStateRefreshed?.Invoke();
        }

        public void ToggleVRMode()
        {
            bool next = !vrChamber.isVRChamberActive;
            vrChamber.SetVRChamberActive(next);
            if (next) isStickyStageLocked = true;
            RebuildStageModel();
            RefreshVisibility();
            OnStateRefreshed?.Invoke();
        }

        public void ToggleStereoVR()
        {
            bool nextStereo = !vrChamber.isStereoSplitActive;
            vrChamber.SetStereoSplitActive(nextStereo);
            isStickyStageLocked = true;
            RebuildStageModel();
            RefreshVisibility();
            OnStateRefreshed?.Invoke();
        }

        public void ToggleStickyOrRescan()
        {
            if (vrChamber.isVRChamberActive)
            {
                vrChamber.SetVRChamberActive(false);
            }
            isStickyStageLocked = !isStickyStageLocked;
            if (isStickyStageLocked) RebuildStageModel();
            RefreshVisibility();
            OnStateRefreshed?.Invoke();
        }

        public void ResetAll()
        {
            if (manipulator != null) manipulator.ResetTransformAndExplode();
            activeStepIndex = 0;
            ObjectSpec spec = GetActiveSpec();
            if (spec.steps != null && spec.steps.Length > 0 && manipulator != null)
            {
                manipulator.SetCalloutStep(spec.steps[0]);
            }
            OnStateRefreshed?.Invoke();
        }

        public ObjectSpec GetActiveSpec()
        {
            if (slots.Count == 0) return ObjectCatalogData.Items[0];
            return slots[Mathf.Clamp(activeIndex, 0, slots.Count - 1)].spec;
        }

        public InstructionStep GetActiveStep()
        {
            ObjectSpec spec = GetActiveSpec();
            if (spec.steps == null || spec.steps.Length == 0) return null;
            return spec.steps[Mathf.Clamp(activeStepIndex, 0, spec.steps.Length - 1)];
        }

        public bool IsVRMode => vrChamber != null && vrChamber.isVRChamberActive;
        public bool IsStereoMode => vrChamber != null && vrChamber.isStereoSplitActive;

        private void RebuildStageModel()
        {
            if (stageAnchor == null)
            {
                stageAnchor = new GameObject("StudioKarya_StageAnchor");
            }
            if (stageModelInstance != null)
            {
                Destroy(stageModelInstance);
                stageModelInstance = null;
            }

            ObjectSpec spec = GetActiveSpec();
            stageModelInstance = ProceduralModelsFactory.CreateModelForTarget(spec.targetId, stageAnchor.transform);
            stageModelInstance.transform.localPosition = new Vector3(0f, -0.045f, 0f);
            stageModelInstance.transform.localRotation = Quaternion.Euler(14f, -24f, 0f);

            if (manipulator != null)
            {
                manipulator.BindModel(stageModelInstance, GetActiveStep());
            }
        }

        private void RefreshVisibility()
        {
            bool useStage = isStickyStageLocked || IsVRMode;
            if (stageAnchor != null)
            {
                stageAnchor.SetActive(useStage);
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].targetModel != null)
                {
                    slots[i].targetModel.SetActive(!useStage && slots[i].isPhysicallyTracked);
                }
            }
        }

        private void Update()
        {
            if (mainCam == null) ConfigureSafeARCamera();

#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Space)) NextStep();
            if (Input.GetKeyDown(KeyCode.RightArrow)) SelectObject(activeIndex + 1, true);
            if (Input.GetKeyDown(KeyCode.LeftArrow)) SelectObject(activeIndex - 1, true);
            if (Input.GetKeyDown(KeyCode.V)) ToggleVRMode();
            if (Input.GetKeyDown(KeyCode.R)) ResetAll();
#endif

            if ((isStickyStageLocked || IsVRMode) && stageAnchor != null && mainCam != null)
            {
                Transform ct = mainCam.transform;
                float dist = IsVRMode ? 0.42f : 0.36f;
                float yOff = IsVRMode ? -0.03f : -0.01f;
                Vector3 targetPos = ct.position + ct.forward * dist + ct.up * yOff;
                Quaternion targetRot = Quaternion.LookRotation(ct.forward, ct.up);

                stageAnchor.transform.position = Vector3.Lerp(stageAnchor.transform.position, targetPos, 16f * Time.deltaTime);
                stageAnchor.transform.rotation = Quaternion.Slerp(stageAnchor.transform.rotation, targetRot, 16f * Time.deltaTime);
            }
        }
    }
}
