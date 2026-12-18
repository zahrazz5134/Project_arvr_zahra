using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StudioKarya.ARVR
{
    public enum ManipulationToolMode
    {
        Orbit = 0,
        Scale = 1,
        Explode = 2
    }

    /// <summary>
    /// Mengendalikan rotasi 360°, skala, dan animasi Bedah 3D (Exploded View) pada model aktif,
    /// menerima input dari HandGestureTracker MediaPipe maupun sentuhan layar/mouse.
    /// </summary>
    public class ObjectManipulationController : MonoBehaviour
    {
        public static ObjectManipulationController Instance { get; private set; }

        [Header("Mode & Parameter")]
        public ManipulationToolMode toolMode = ManipulationToolMode.Orbit;
        [Range(0f, 1f)] public float explodeProgress = 0f;
        [Range(0.55f, 2.2f)] public float scaleMultiplier = 1f;
        public bool autoTurntable = false;

        public event Action<float> OnExplodeChanged;

        private Transform activeTargetPivot;
        private ExplodablePart[] activeParts = Array.Empty<ExplodablePart>();
        private Transform calloutBeacon;
        private Vector3 calloutBasePos;
        private Vector3 basePivotScale = Vector3.one;
        private Quaternion basePivotRot = Quaternion.identity;
        private Vector2 angularVelocity;
        private Camera mainCam;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }
            mainCam = Camera.main;
        }

        public void BindModel(GameObject modelRoot, InstructionStep currentStep)
        {
            if (modelRoot == null)
            {
                activeTargetPivot = null;
                activeParts = Array.Empty<ExplodablePart>();
                calloutBeacon = null;
                return;
            }

            activeTargetPivot = modelRoot.transform;
            basePivotScale = activeTargetPivot.localScale;
            if (basePivotScale.sqrMagnitude < 0.0001f) basePivotScale = Vector3.one;
            basePivotRot = activeTargetPivot.localRotation;

            activeParts = modelRoot.GetComponentsInChildren<ExplodablePart>(true);
            Transform b = modelRoot.transform.Find("CalloutBeacon");
            calloutBeacon = b;
            SetCalloutStep(currentStep);

            foreach (var p in activeParts)
            {
                p.SnapExplode(explodeProgress);
            }
        }

        public void SetCalloutStep(InstructionStep step)
        {
            if (step == null) return;
            calloutBasePos = step.calloutLocalPos;
            if (calloutBeacon != null)
            {
                calloutBeacon.localPosition = calloutBasePos;
            }
        }

        public void SetExplodeProgress(float val, bool notify = true)
        {
            explodeProgress = Mathf.Clamp01(val);
            if (notify) OnExplodeChanged?.Invoke(explodeProgress);
        }

        public void ResetTransformAndExplode()
        {
            if (activeTargetPivot != null)
            {
                activeTargetPivot.localRotation = basePivotRot;
                activeTargetPivot.localScale = basePivotScale;
            }
            scaleMultiplier = 1f;
            angularVelocity = Vector2.zero;
            SetExplodeProgress(0f);
            foreach (var p in activeParts)
            {
                if (p != null) p.SnapExplode(0f);
            }
        }

        private void Update()
        {
            if (activeTargetPivot == null || !activeTargetPivot.gameObject.activeInHierarchy) return;
            if (mainCam == null) mainCam = Camera.main;

            bool interacted = ProcessHandInput();
            if (!interacted)
            {
                interacted = ProcessTouchOrMouseFallback();
            }

            if (!interacted)
            {
                // Terapkan inersia rotasi halus
                if (angularVelocity.sqrMagnitude > 0.05f)
                {
                    ApplyOrbitRotation(angularVelocity.y * Time.deltaTime, angularVelocity.x * Time.deltaTime);
                    angularVelocity = Vector2.Lerp(angularVelocity, Vector2.zero, 6f * Time.deltaTime);
                }
                else if (autoTurntable)
                {
                    activeTargetPivot.Rotate(Vector3.up, 26f * Time.deltaTime, Space.Self);
                }
            }

            // Terapkan skala halus
            Vector3 desiredScale = basePivotScale * scaleMultiplier;
            activeTargetPivot.localScale = Vector3.Lerp(activeTargetPivot.localScale, desiredScale, 12f * Time.deltaTime);

            // Terapkan animasi Bedah 3D pada setiap sub-komponen
            for (int i = 0; i < activeParts.Length; i++)
            {
                if (activeParts[i] != null)
                {
                    activeParts[i].ApplyExplode(explodeProgress);
                }
            }

            // Animasi denyut beacon penunjuk komponen
            if (calloutBeacon != null)
            {
                float bob = Mathf.Sin(Time.time * 3.5f) * 0.004f;
                calloutBeacon.localPosition = calloutBasePos + new Vector3(0f, bob + explodeProgress * 0.02f, 0f);
                float pulse = 1f + 0.18f * Mathf.Sin(Time.time * 5f);
                calloutBeacon.localScale = Vector3.one * pulse;
            }
        }

        private bool ProcessHandInput()
        {
            HandGestureTracker tracker = HandGestureTracker.Instance;
            if (tracker == null || !tracker.isHandDetected) return false;

            Vector2 d = tracker.handDelta;
            if (d.sqrMagnitude < 0.00000002f) return false;

            if (toolMode == ManipulationToolMode.Orbit)
            {
                float speed = tracker.activePose == HandPoseType.Pinch ? 380f : 260f;
                float ry = -d.x * speed;
                float rx = d.y * speed;
                ApplyOrbitRotation(ry, rx);
                angularVelocity = new Vector2(rx, ry) / Mathf.Max(Time.deltaTime, 0.001f) * 0.05f;
                return true;
            }

            if (toolMode == ManipulationToolMode.Scale)
            {
                float deltaScale = (d.y - d.x * 0.35f) * 2.4f;
                scaleMultiplier = Mathf.Clamp(scaleMultiplier + deltaScale, 0.55f, 2.2f);
                return true;
            }

            if (toolMode == ManipulationToolMode.Explode)
            {
                float deltaExplode = (d.y + d.x * 0.5f) * 2.2f;
                if (tracker.activePose == HandPoseType.Pinch)
                {
                    deltaExplode *= 1.4f;
                }
                SetExplodeProgress(explodeProgress + deltaExplode);
                return true;
            }

            return false;
        }

        private bool ProcessTouchOrMouseFallback()
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId)) return false;
                if (t.phase == TouchPhase.Moved)
                {
                    float ry = -t.deltaPosition.x * 0.38f;
                    float rx = t.deltaPosition.y * 0.38f;
                    ApplyOrbitRotation(ry, rx);
                    angularVelocity = new Vector2(rx, ry) * 6f;
                    return true;
                }
            }
            else if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                Vector2 p0 = t0.position - t0.deltaPosition;
                Vector2 p1 = t1.position - t1.deltaPosition;
                float prevDist = (p0 - p1).magnitude;
                float currDist = (t0.position - t1.position).magnitude;
                float diff = (currDist - prevDist) * 0.003f;
                scaleMultiplier = Mathf.Clamp(scaleMultiplier + diff, 0.55f, 2.2f);
                return true;
            }

#if UNITY_EDITOR
            if (!overUI && !Input.GetKey(KeyCode.LeftAlt) && Input.GetMouseButton(0))
            {
                float mx = Input.GetAxis("Mouse X");
                float my = Input.GetAxis("Mouse Y");
                if (Mathf.Abs(mx) > 0.001f || Mathf.Abs(my) > 0.001f)
                {
                    if (toolMode == ManipulationToolMode.Scale)
                    {
                        scaleMultiplier = Mathf.Clamp(scaleMultiplier + my * 0.08f, 0.55f, 2.2f);
                    }
                    else if (toolMode == ManipulationToolMode.Explode)
                    {
                        SetExplodeProgress(explodeProgress + my * 0.06f);
                    }
                    else
                    {
                        float ry = -mx * 6.5f;
                        float rx = my * 6.5f;
                        ApplyOrbitRotation(ry, rx);
                        angularVelocity = new Vector2(rx, ry) * 14f;
                    }
                    return true;
                }
            }
#endif
            return false;
        }

        private void ApplyOrbitRotation(float yawDeg, float pitchDeg)
        {
            if (activeTargetPivot == null) return;
            Vector3 up = mainCam != null ? mainCam.transform.up : Vector3.up;
            Vector3 right = mainCam != null ? mainCam.transform.right : Vector3.right;
            activeTargetPivot.Rotate(up, yawDeg, Space.World);
            activeTargetPivot.Rotate(right, pitchDeg, Space.World);
        }
    }
}
