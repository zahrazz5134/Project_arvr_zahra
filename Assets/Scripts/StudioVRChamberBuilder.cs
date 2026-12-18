using UnityEngine;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Membangun lingkungan VR "Warm Architectural Gallery" (sangat berbeda dari cyber-grid biru gelap)
    /// dengan pedestal Terrazzo & Kuningan, cincin kompas melayang, serta kamera Stereoskopik VR 2-Lensa + Giroskop.
    /// </summary>
    public class StudioVRChamberBuilder : MonoBehaviour
    {
        public GameObject chamberRoot { get; private set; }
        public bool isVRChamberActive { get; private set; }
        public bool isStereoSplitActive { get; private set; }

        private Camera mainCamera;
        private Camera leftEyeCam;
        private Camera rightEyeCam;
        private Quaternion gyroInitialOffset = Quaternion.identity;
        private bool gyroReady;

        private Material MakeStudioMat(string name, Color col, float smooth = 0.25f, float metal = 0.05f, Color emission = default)
        {
            Shader s = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
            Material m = new Material(s) { name = name, color = col };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        public void EnsureChamberBuilt(Transform camTransform)
        {
            if (chamberRoot != null) return;
            mainCamera = camTransform != null ? camTransform.GetComponent<Camera>() : Camera.main;

            chamberRoot = new GameObject("StudioVR_ArchitecturalGallery");
            chamberRoot.transform.SetParent(camTransform, false);
            chamberRoot.transform.localPosition = Vector3.zero;
            chamberRoot.transform.localRotation = Quaternion.identity;

            Material matCyclorama = MakeStudioMat("Mat_GalleryWall", new Color(0.16f, 0.18f, 0.21f), 0.12f, 0f);
            Material matFloor = MakeStudioMat("Mat_GalleryFloor", new Color(0.12f, 0.13f, 0.15f), 0.25f, 0.05f);
            Material matTerrazzo = MakeStudioMat("Mat_TerrazzoPedestal", new Color(0.88f, 0.85f, 0.79f), 0.55f, 0.05f);
            Material matBrass = MakeStudioMat("Mat_BrassRing", new Color(0.86f, 0.65f, 0.26f), 0.88f, 0.90f);
            Material matAmberGlow = MakeStudioMat("Mat_AmberGlow", new Color(0.92f, 0.48f, 0.14f), 0.5f, 0.1f, new Color(0.92f, 0.48f, 0.14f) * 1.1f);

            // Lantai galeri & dinding silinder lembut
            CreatePrimitive("Gallery_Floor", PrimitiveType.Cylinder, new Vector3(0f, -0.55f, 0f), new Vector3(4.2f, 0.04f, 4.2f), matFloor);
            CreatePrimitive("Gallery_BackWall", PrimitiveType.Cube, new Vector3(0f, 0.4f, 1.8f), new Vector3(4.6f, 2.8f, 0.08f), matCyclorama);
            CreatePrimitive("Gallery_LeftWall", PrimitiveType.Cube, new Vector3(-2.2f, 0.4f, 0f), new Vector3(0.08f, 2.8f, 4.2f), matCyclorama);
            CreatePrimitive("Gallery_RightWall", PrimitiveType.Cube, new Vector3(2.2f, 0.4f, 0f), new Vector3(0.08f, 2.8f, 4.2f), matCyclorama);
            CreatePrimitive("Gallery_Ceiling", PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(4.6f, 0.08f, 4.2f), matCyclorama);

            // Pedestal Terrazzo & Cincin Kuningan tepat di bawah area inspeksi objek
            CreatePrimitive("Pedestal_Base", PrimitiveType.Cylinder, new Vector3(0f, -0.34f, 0.42f), new Vector3(0.36f, 0.20f, 0.36f), matTerrazzo);
            CreatePrimitive("Pedestal_BrassCollar", PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0.42f), new Vector3(0.38f, 0.012f, 0.38f), matBrass);
            CreatePrimitive("Pedestal_AmberHalo", PrimitiveType.Cylinder, new Vector3(0f, -0.125f, 0.42f), new Vector3(0.32f, 0.004f, 0.32f), matAmberGlow);

            // Pilar arsitektural vertikal & balok aksen hangat di latar belakang
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                CreatePrimitive("Arch_Pillar_" + i, PrimitiveType.Cube, new Vector3(i * 0.65f, 0.45f, 1.68f), new Vector3(0.07f, 2.4f, 0.07f), matBrass);
            }

            // Lampu sorot galeri hangat
            GameObject spotGO = new GameObject("Studio_GalleryLight");
            spotGO.transform.SetParent(chamberRoot.transform, false);
            spotGO.transform.localPosition = new Vector3(0.25f, 0.85f, 0.1f);
            spotGO.transform.LookAt(chamberRoot.transform.TransformPoint(new Vector3(0f, -0.05f, 0.42f)));
            Light lt = spotGO.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 6f;
            lt.intensity = 1.85f;
            lt.color = new Color(1.0f, 0.92f, 0.80f);

            chamberRoot.SetActive(false);
        }

        private void CreatePrimitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(chamberRoot.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) DestroyImmediate(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        public void SetVRChamberActive(bool active)
        {
            isVRChamberActive = active;
            if (chamberRoot != null)
            {
                chamberRoot.SetActive(active);
            }

            if (active)
            {
                EnableGyro();
            }
            else if (isStereoSplitActive)
            {
                SetStereoSplitActive(false);
            }
        }

        public void SetStereoSplitActive(bool stereo)
        {
            isStereoSplitActive = stereo;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            if (stereo)
            {
                if (!isVRChamberActive) SetVRChamberActive(true);
                EnsureStereoCameras();
                mainCamera.enabled = false;
                if (leftEyeCam != null) leftEyeCam.enabled = true;
                if (rightEyeCam != null) rightEyeCam.enabled = true;
            }
            else
            {
                mainCamera.enabled = true;
                if (leftEyeCam != null) leftEyeCam.enabled = false;
                if (rightEyeCam != null) rightEyeCam.enabled = false;
            }
        }

        private void EnsureStereoCameras()
        {
            if (mainCamera == null) return;

            if (leftEyeCam == null)
            {
                GameObject lgo = new GameObject("StereoEye_Left");
                lgo.transform.SetParent(mainCamera.transform, false);
                lgo.transform.localPosition = new Vector3(-0.031f, 0f, 0f);
                leftEyeCam = lgo.AddComponent<Camera>();
                CopyCameraSettings(mainCamera, leftEyeCam, new Rect(0f, 0f, 0.5f, 1f));
            }
            if (rightEyeCam == null)
            {
                GameObject rgo = new GameObject("StereoEye_Right");
                rgo.transform.SetParent(mainCamera.transform, false);
                rgo.transform.localPosition = new Vector3(0.031f, 0f, 0f);
                rightEyeCam = rgo.AddComponent<Camera>();
                CopyCameraSettings(mainCamera, rightEyeCam, new Rect(0.5f, 0f, 0.5f, 1f));
            }
        }

        private static void CopyCameraSettings(Camera src, Camera dst, Rect viewport)
        {
            dst.clearFlags = CameraClearFlags.SolidColor;
            dst.backgroundColor = new Color(0.11f, 0.12f, 0.14f);
            dst.fieldOfView = src.fieldOfView;
            dst.nearClipPlane = src.nearClipPlane;
            dst.farClipPlane = src.farClipPlane;
            dst.allowMSAA = false;
            dst.allowHDR = false;
            dst.useOcclusionCulling = false;
            dst.rect = viewport;
            dst.depth = src.depth + 1;
        }

        private void EnableGyro()
        {
            if (SystemInfo.supportsGyroscope)
            {
                Input.gyro.enabled = true;
                gyroReady = true;
                gyroInitialOffset = Quaternion.Inverse(ConvertGyro(Input.gyro.attitude));
            }
        }

        private void Update()
        {
            if (!isVRChamberActive || chamberRoot == null) return;

            // Rotasi halus ruangan mengikuti giroskop perangkat Android agar terasa seperti VR Studio nyata
            if (gyroReady && SystemInfo.supportsGyroscope && Input.gyro.enabled)
            {
                Quaternion q = gyroInitialOffset * ConvertGyro(Input.gyro.attitude);
                chamberRoot.transform.localRotation = Quaternion.Slerp(chamberRoot.transform.localRotation, Quaternion.Inverse(q), 8f * Time.deltaTime);
            }
        }

        private static Quaternion ConvertGyro(Quaternion q)
        {
            return new Quaternion(q.x, q.y, -q.z, -q.w);
        }
    }
}
