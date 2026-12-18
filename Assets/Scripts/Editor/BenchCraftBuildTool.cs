#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StudioKarya.ARVR.Editor
{
    public static class BenchCraftBuildTool
    {
        [MenuItem("StudioKarya/2. Build Android APK (StudioKarya_ARVR.apk)")]
        public static void BuildAndroidAPK()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += BuildAndroidAPK;
                return;
            }

            BenchCraftSceneSetup.SetupMainScene();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds");
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);
            string apkPath = Path.Combine(buildDir, "StudioKarya_ARVR.apk");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.companyName = "StudioKaryaLab";
            PlayerSettings.productName = "StudioKarya ARVR";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.StudioKaryaLab.StudioKaryaARVR");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { BenchCraftSceneSetup.MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                double mb = Math.Round(report.summary.totalSize / (1024.0 * 1024.0), 2);
                Debug.Log($"[BenchCraftBuildTool] BUILD APK SUKSES ({mb} MB): {apkPath}");
                EditorUtility.RevealInFinder(apkPath);
            }
            else
            {
                Debug.LogError($"[BenchCraftBuildTool] BUILD GAGAL: {report.summary.result}, Errors={report.summary.totalErrors}");
            }
        }
    }
}
#endif
