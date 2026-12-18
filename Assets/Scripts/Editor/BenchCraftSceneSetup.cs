#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vuforia;

namespace StudioKarya.ARVR.Editor
{
    public static class BenchCraftSceneSetup
    {
        public const string MainScenePath = "Assets/Scenes/MainStudio.unity";

        [MenuItem("StudioKarya/1. Setup Scene Utama AR-VR (MainStudio)")]
        public static void SetupMainScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists("Assets/Resources/Materials")) Directory.CreateDirectory("Assets/Resources/Materials");

            // Pastikan shader Standard & Unlit tidak di-strip saat build Android
            EnsureFallbackMaterial("Assets/Resources/Materials/Safe_Standard.mat", Shader.Find("Standard"));
            EnsureFallbackMaterial("Assets/Resources/Materials/Safe_Unlit.mat", Shader.Find("Unlit/Color"));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Hapus Main Camera bawaan agar diganti ARCamera Vuforia
            Camera defaultCam = Camera.main;
            if (defaultCam != null)
            {
                Object.DestroyImmediate(defaultCam.gameObject);
            }

            // Buat ARCamera Vuforia
            GameObject arCam = new GameObject("ARCamera");
            arCam.tag = "MainCamera";
            Camera cam = arCam.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.10f, 0.12f, 1f);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.useOcclusionCulling = false;
            cam.nearClipPlane = 0.015f;
            cam.farClipPlane = 45f;

            arCam.AddComponent<AudioListener>();
            VuforiaBehaviour vb = arCam.AddComponent<VuforiaBehaviour>();
            arCam.AddComponent<DefaultInitializationErrorHandler>();

            if (vb != null)
            {
                SerializedObject so = new SerializedObject(vb);
                SerializedProperty wcm = so.FindProperty("mWorldCenterMode");
                if (wcm != null) wcm.intValue = 1; // FIRST_TARGET
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Buat cahaya utama hangat agar model terlihat tajam
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            foreach (Light l in lights)
            {
                l.color = new Color(1f, 0.96f, 0.90f);
                l.intensity = 1.25f;
                l.transform.rotation = Quaternion.Euler(45f, -32f, 0f);
            }

            GameObject fillLightGO = new GameObject("Studio_FillLight");
            Light fillLight = fillLightGO.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.55f;
            fillLight.color = new Color(0.84f, 0.90f, 1.0f);
            fillLightGO.transform.rotation = Quaternion.Euler(-20f, 145f, 0f);

            // Buat Controller Utama StudioKarya ARVR
            GameObject ctrl = new GameObject("StudioKarya_Controller");
            ctrl.AddComponent<InstantTargetManager>();
            ctrl.AddComponent<ObjectManipulationController>();
            ctrl.AddComponent<HandGestureTracker>();
            ctrl.AddComponent<StudioVRChamberBuilder>();
            ctrl.AddComponent<BenchCraftHUDController>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BenchCraftSceneSetup] Scene MainStudio.unity berhasil dibuat & dikonfigurasi!");
        }

        private static void EnsureFallbackMaterial(string path, Shader shader)
        {
            if (shader == null) return;
            if (!File.Exists(path))
            {
                Material mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
        }
    }
}
#endif
