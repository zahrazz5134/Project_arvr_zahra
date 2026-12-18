using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Vuforia;
using Mediapipe;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.HandLandmarker;

namespace StudioKarya.ARVR
{
    public enum HandPoseType
    {
        None = 0,
        OpenPalm = 1,
        Pinch = 2,
        Peace = 3,
        Fist = 4
    }

    public class AdaptiveOneEuroFilter
    {
        private readonly float minCutoff;
        private readonly float beta;
        private readonly float dCutoff;
        private Vector2 xPrev;
        private Vector2 dxPrev;
        private float tPrev;
        private bool initialized;

        public AdaptiveOneEuroFilter(float minCutoff = 1.35f, float beta = 0.025f, float dCutoff = 1.0f)
        {
            this.minCutoff = minCutoff;
            this.beta = beta;
            this.dCutoff = dCutoff;
        }

        public Vector2 Filter(Vector2 x, float t)
        {
            if (!initialized)
            {
                initialized = true;
                xPrev = x;
                dxPrev = Vector2.zero;
                tPrev = t;
                return x;
            }

            float dt = t - tPrev;
            if (dt <= 0.0001f) return xPrev;
            tPrev = t;

            Vector2 dx = (x - xPrev) / dt;
            float aD = Alpha(dt, dCutoff);
            dxPrev = Vector2.Lerp(dxPrev, dx, aD);

            float ax = Alpha(dt, minCutoff + beta * Mathf.Abs(dxPrev.x));
            float ay = Alpha(dt, minCutoff + beta * Mathf.Abs(dxPrev.y));

            xPrev = new Vector2(Mathf.Lerp(xPrev.x, x.x, ax), Mathf.Lerp(xPrev.y, x.y, ay));
            return xPrev;
        }

        private static float Alpha(float dt, float cutoff)
        {
            float tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / dt);
        }

        public void Reset() => initialized = false;
    }

    /// <summary>
    /// Pelacak tangan berbasis MediaPipe HandLandmarker (21 landmark) dengan klasifikasi gestur:
    /// OpenPalm (Orbit), Pinch (Skala/Bedah 3D), Peace (Langkah Berikutnya), Fist (Tahan/Reset).
    /// </summary>
    public class HandGestureTracker : MonoBehaviour
    {
        public static HandGestureTracker Instance { get; private set; }

        [Header("Threshold MediaPipe")]
        [Range(0.1f, 1f)] public float minDetectionConfidence = 0.5f;
        [Range(0.1f, 1f)] public float minPresenceConfidence = 0.5f;
        [Range(0.1f, 1f)] public float minTrackingConfidence = 0.5f;
        [Range(0.15f, 0.65f)] public float pinchRatioThreshold = 0.38f;

        [Header("Status Real-Time")]
        public bool isHandDetected;
        public HandPoseType activePose = HandPoseType.None;
        public float pinchStrength; // 0 (terbuka) .. 1 (mencubit rapat)
        public Vector2 handNormalizedPos = new Vector2(0.5f, 0.5f);
        public Vector2 handDelta;
        public readonly Vector2[] landmarksScreen = new Vector2[21];

        public event Action OnPeaceStepTriggered;
        public event Action OnFistHoldTriggered;

        private HandLandmarker landmarker;
        private HandLandmarkerResult resultBuffer;
        private bool isModelReady;
        private bool isInitializing;
        private bool isFormatRegistered;
        private long lastTimestampMs;

        private readonly AdaptiveOneEuroFilter[] filters = new AdaptiveOneEuroFilter[21];
        private Vector2 previousNormPos = new Vector2(0.5f, 0.5f);
        private HandPoseType previousPose = HandPoseType.None;
        private float lastHandSeenTime;
        private float peaceCooldownUntil;
        private float fistDwellTimer;
        private bool fistFired;

        public HandTelemetryOverlay telemetryOverlay;

#if UNITY_EDITOR
        private Vector3 lastMousePos;
#endif

        [AOT.MonoPInvokeCallback(typeof(Mediapipe.ImageFrame.Deleter))]
        private static void NoOpDeleter(IntPtr ptr) { }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            for (int i = 0; i < 21; i++)
            {
                filters[i] = new AdaptiveOneEuroFilter(1.35f, 0.025f, 1.0f);
            }
            resultBuffer = HandLandmarkerResult.Alloc(1);
        }

        private void Start()
        {
            StartCoroutine(LoadMediaPipeAsync());
            if (VuforiaApplication.Instance != null)
            {
                VuforiaApplication.Instance.OnVuforiaStarted += HandleVuforiaStarted;
            }
        }

        private void OnDestroy()
        {
            if (VuforiaApplication.Instance != null)
            {
                VuforiaApplication.Instance.OnVuforiaStarted -= HandleVuforiaStarted;
            }
            if (VuforiaBehaviour.Instance != null && VuforiaBehaviour.Instance.World != null)
            {
                VuforiaBehaviour.Instance.World.OnStateUpdated -= HandleVuforiaStateUpdated;
            }

            if (landmarker != null)
            {
                try
                {
                    landmarker.Close();
                    (landmarker as IDisposable)?.Dispose();
                }
                catch { }
                landmarker = null;
                isModelReady = false;
            }
        }

        private IEnumerator LoadMediaPipeAsync()
        {
            if (isInitializing || isModelReady) yield break;
            isInitializing = true;

            byte[] modelBytes = null;
            TextAsset resAsset = Resources.Load<TextAsset>("hand_landmarker");
            if (resAsset != null && resAsset.bytes != null && resAsset.bytes.Length > 0)
            {
                modelBytes = resAsset.bytes;
            }

            if (modelBytes == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "hand_landmarker.bytes");
                if (path.Contains("://") || path.Contains(":///"))
                {
                    using (UnityWebRequest req = UnityWebRequest.Get(path))
                    {
                        yield return req.SendWebRequest();
                        if (req.result == UnityWebRequest.Result.Success)
                        {
                            modelBytes = req.downloadHandler.data;
                        }
                    }
                }
                else if (File.Exists(path))
                {
                    modelBytes = File.ReadAllBytes(path);
                }
            }

            if (modelBytes == null || modelBytes.Length == 0)
            {
                Debug.LogError("[HandGestureTracker] hand_landmarker.bytes tidak ditemukan!");
                isInitializing = false;
                yield break;
            }

            try
            {
                var baseOptions = new BaseOptions(BaseOptions.Delegate.CPU, modelAssetBuffer: modelBytes);
                var options = new HandLandmarkerOptions(
                    baseOptions: baseOptions,
                    runningMode: RunningMode.VIDEO,
                    numHands: 1,
                    minHandDetectionConfidence: minDetectionConfidence,
                    minHandPresenceConfidence: minPresenceConfidence,
                    minTrackingConfidence: minTrackingConfidence
                );
                landmarker = HandLandmarker.CreateFromOptions(options);
                isModelReady = true;
                Debug.Log("[HandGestureTracker] MediaPipe HandLandmarker siap.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[HandGestureTracker] Gagal inisialisasi MediaPipe: " + ex.Message);
            }
            finally
            {
                isInitializing = false;
            }
        }

        private void HandleVuforiaStarted()
        {
            TryRegisterCameraFormat();
            if (VuforiaBehaviour.Instance != null && VuforiaBehaviour.Instance.World != null)
            {
                VuforiaBehaviour.Instance.World.OnStateUpdated -= HandleVuforiaStateUpdated;
                VuforiaBehaviour.Instance.World.OnStateUpdated += HandleVuforiaStateUpdated;
            }
        }

        private void TryRegisterCameraFormat()
        {
            if (VuforiaBehaviour.Instance == null || VuforiaBehaviour.Instance.CameraDevice == null) return;
            isFormatRegistered = VuforiaBehaviour.Instance.CameraDevice.SetFrameFormat(PixelFormat.RGB888, true);
        }

        private void Update()
        {
            if (!isFormatRegistered && Time.frameCount % 60 == 0)
            {
                TryRegisterCameraFormat();
            }

            if (isHandDetected)
            {
                handDelta = Vector2.Lerp(handDelta, Vector2.zero, 15f * Time.deltaTime);
                if (Time.time - lastHandSeenTime > 0.35f)
                {
                    ClearHandState();
                }
            }
            else
            {
                handDelta = Vector2.zero;
            }

#if UNITY_EDITOR
            SimulateInEditor();
#endif

            if (telemetryOverlay != null)
            {
                telemetryOverlay.UpdateTelemetry(isHandDetected, landmarksScreen, activePose, pinchStrength);
            }
        }

        private void HandleVuforiaStateUpdated()
        {
            if (!isModelReady || landmarker == null) return;
            if (VuforiaBehaviour.Instance == null || VuforiaBehaviour.Instance.CameraDevice == null) return;

            Vuforia.Image img = VuforiaBehaviour.Instance.CameraDevice.GetCameraImage(PixelFormat.RGB888);
            if (img == null || img.BufferWidth <= 0 || img.BufferHeight <= 0) return;

            int w = img.BufferWidth;
            int h = img.BufferHeight;
            int stride = img.Stride > 0 ? img.Stride : w * 3;

            using var mpImg = new Mediapipe.Image(
                ImageFormat.Types.Format.Srgb,
                w, h, stride, img.PixelBufferPtr, NoOpDeleter);

            long ts = (long)(Time.realtimeSinceStartup * 1000.0);
            if (ts <= lastTimestampMs) ts = lastTimestampMs + 1;
            lastTimestampMs = ts;

            int rotDeg = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            rotDeg = Screen.height > Screen.width ? 90 : 0;
#endif
            var procOpts = new ImageProcessingOptions(rotationDegrees: rotDeg);

            bool ok = false;
            try
            {
                ok = landmarker.TryDetectForVideo(mpImg, ts, procOpts, ref resultBuffer);
            }
            catch { return; }

            if (ok && resultBuffer.handLandmarks != null && resultBuffer.handLandmarks.Count > 0)
            {
                var lmList = resultBuffer.handLandmarks[0].landmarks;
                if (lmList != null && lmList.Count >= 21)
                {
                    float now = Time.time;
                    bool isPortrait = Screen.height > Screen.width;

                    for (int i = 0; i < 21; i++)
                    {
                        float nx = lmList[i].x;
                        float ny = lmList[i].y;
                        Vector2 mapped = MapNormalizedToScreen(nx, ny, isPortrait);
                        landmarksScreen[i] = filters[i].Filter(mapped, now);
                    }

                    ClassifyAndComputeMotion();
                    lastHandSeenTime = now;
                    return;
                }
            }

            if (isHandDetected && Time.time - lastHandSeenTime > 0.25f)
            {
                ClearHandState();
            }
        }

        private Vector2 MapNormalizedToScreen(float nx, float ny, bool isPortrait)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (isPortrait)
            {
                float sx = (1f - ny) * Screen.width;
                float sy = (1f - nx) * Screen.height;
                return new Vector2(sx, sy);
            }
#endif
            return new Vector2(nx * Screen.width, (1f - ny) * Screen.height);
        }

        private void ClassifyAndComputeMotion()
        {
            float palmScale = Mathf.Max(28f, Vector2.Distance(landmarksScreen[0], landmarksScreen[9]));
            float pinchDist = Vector2.Distance(landmarksScreen[4], landmarksScreen[8]);
            float ratio = pinchDist / palmScale;

            pinchStrength = Mathf.Clamp01(1f - Mathf.InverseLerp(pinchRatioThreshold * 0.6f, pinchRatioThreshold * 1.9f, ratio));
            bool isPinchNow = ratio < pinchRatioThreshold;

            // Cek jari terentang (jarak ujung jari ke pergelangan vs pangkal jari ke pergelangan)
            bool indexUp = IsFingerExtended(5, 8);
            bool middleUp = IsFingerExtended(9, 12);
            bool ringUp = IsFingerExtended(13, 16);
            bool pinkyUp = IsFingerExtended(17, 20);

            HandPoseType detectedPose;
            if (isPinchNow)
            {
                detectedPose = HandPoseType.Pinch;
            }
            else if (indexUp && middleUp && !ringUp && !pinkyUp)
            {
                detectedPose = HandPoseType.Peace;
            }
            else if (!indexUp && !middleUp && !ringUp && !pinkyUp)
            {
                detectedPose = HandPoseType.Fist;
            }
            else
            {
                detectedPose = HandPoseType.OpenPalm;
            }

            // Trigger event Peace Sign (ganti langkah instruksi) dengan cooldown
            if (detectedPose == HandPoseType.Peace && Time.time > peaceCooldownUntil)
            {
                peaceCooldownUntil = Time.time + 1.25f;
                OnPeaceStepTriggered?.Invoke();
            }

            // Trigger Fist Dwell (reset objek jika genggam 0.7 detik)
            if (detectedPose == HandPoseType.Fist)
            {
                fistDwellTimer += Time.deltaTime;
                if (fistDwellTimer > 0.7f && !fistFired)
                {
                    fistFired = true;
                    OnFistHoldTriggered?.Invoke();
                }
            }
            else
            {
                fistDwellTimer = 0f;
                fistFired = false;
            }

            Vector2 focusPt = detectedPose == HandPoseType.Pinch
                ? (landmarksScreen[4] + landmarksScreen[8]) * 0.5f
                : (landmarksScreen[0] + landmarksScreen[9]) * 0.5f;

            Vector2 norm = new Vector2(focusPt.x / Mathf.Max(1, Screen.width), focusPt.y / Mathf.Max(1, Screen.height));
            bool poseChanged = detectedPose != previousPose;

            if (isHandDetected && !poseChanged)
            {
                Vector2 delta = norm - previousNormPos;
                if (delta.sqrMagnitude > 0.00000001f)
                {
                    handDelta = Vector2.Lerp(handDelta, delta, 24f * Time.deltaTime);
                }
            }
            else
            {
                handDelta = Vector2.zero;
            }

            previousPose = detectedPose;
            activePose = detectedPose;
            previousNormPos = norm;
            handNormalizedPos = norm;
            isHandDetected = true;
        }

        private bool IsFingerExtended(int mcpIdx, int tipIdx)
        {
            float dMcp = Vector2.Distance(landmarksScreen[0], landmarksScreen[mcpIdx]);
            float dTip = Vector2.Distance(landmarksScreen[0], landmarksScreen[tipIdx]);
            return dTip > dMcp * 1.28f;
        }

        private void ClearHandState()
        {
            isHandDetected = false;
            activePose = HandPoseType.None;
            previousPose = HandPoseType.None;
            pinchStrength = 0f;
            handDelta = Vector2.zero;
            fistDwellTimer = 0f;
            fistFired = false;
            for (int i = 0; i < 21; i++) filters[i].Reset();
        }

#if UNITY_EDITOR
        private void SimulateInEditor()
        {
            // Di Unity Editor, Alt + Mouse mensimulasikan gestur tangan lengkap
            if (Input.GetKey(KeyCode.LeftAlt) && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                Vector3 mp = Input.mousePosition;
                if (!isHandDetected)
                {
                    lastMousePos = mp;
                }

                Vector2 delta = new Vector2((mp.x - lastMousePos.x) / Mathf.Max(1, Screen.width), (mp.y - lastMousePos.y) / Mathf.Max(1, Screen.height));
                lastMousePos = mp;

                isHandDetected = true;
                lastHandSeenTime = Time.time;
                activePose = Input.GetMouseButton(1) ? HandPoseType.Pinch : HandPoseType.OpenPalm;
                pinchStrength = activePose == HandPoseType.Pinch ? 0.92f : 0.1f;
                handNormalizedPos = new Vector2(mp.x / Mathf.Max(1, Screen.width), mp.y / Mathf.Max(1, Screen.height));
                handDelta = delta;

                // Buat dummy landmark tangan sintetis di sekitar kursor agar overlay blueprint tetap terlihat saat demo Editor
                Vector2 c = new Vector2(mp.x, mp.y);
                for (int i = 0; i < 21; i++)
                {
                    float angle = (i / 21f) * Mathf.PI * 1.2f;
                    float r = (i % 4) * 18f + 16f;
                    landmarksScreen[i] = c + new Vector2(Mathf.Cos(angle) * r * 0.8f, Mathf.Sin(angle) * r);
                }
                if (activePose == HandPoseType.Pinch)
                {
                    landmarksScreen[4] = c + new Vector2(-6f, 4f);
                    landmarksScreen[8] = c + new Vector2(6f, 4f);
                }
            }
        }
#endif
    }
}
