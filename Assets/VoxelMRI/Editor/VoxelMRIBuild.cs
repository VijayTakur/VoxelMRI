using System.IO;
using SynthVox.VoxelMRI.Core;
using UnityEditor;
using UnityEngine;

namespace SynthVox.VoxelMRI.Editor
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  VoxelMRIBuild.cs — Editor build and configuration utilities
    //  SynthVox VoxelMRI VR  |  v1.0.0
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public static class VoxelMRIBuild
    {
        const string MenuRoot = "VoxelMRI/";
        static string DefaultScene => File.Exists("Assets/Scenes/VoxelMRI.unity") ? "Assets/Scenes/VoxelMRI.unity" : "Assets/Scenes/Resonance.unity";

        // ── Build targets ─────────────────────────────────────────────────

        [MenuItem(MenuRoot + "Build/Android (Meta Quest)")]
        public static void BuildAndroid()
        {
            Configure();
            var opts = new BuildPlayerOptions
            {
                scenes           = new[] { DefaultScene },
                locationPathName = "Builds/VoxelMRI-Quest.apk",
                target           = BuildTarget.Android,
                options          = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[VoxelMRI] Android build: {report.summary.result}  " +
                      $"({report.summary.totalSize / 1024 / 1024} MB)");
        }

        [MenuItem(MenuRoot + "Build/Windows Desktop")]
        public static void BuildWindows()
        {
            Configure();
            var opts = new BuildPlayerOptions
            {
                scenes           = new[] { DefaultScene },
                locationPathName = "Builds/VoxelMRI-Windows/VoxelMRI.exe",
                target           = BuildTarget.StandaloneWindows64,
                options          = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[VoxelMRI] Windows build: {report.summary.result}");
        }

        // ── Project configuration ─────────────────────────────────────────

        [MenuItem(MenuRoot + "Configure Project Settings")]
        public static void Configure()
        {
            PlayerSettings.companyName    = "SynthVox";
            PlayerSettings.productName    = "VoxelMRI VR";
            PlayerSettings.bundleVersion  = "1.0.0";
            PlayerSettings.applicationIdentifier = "com.synthvox.voxelmri";

            // Android / Quest.
            PlayerSettings.Android.minSdkVersion    = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard);

            // Scripting and graphics.
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);

            // Frame rate.
            Application.targetFrameRate = 72;

            Debug.Log("[VoxelMRI] Project settings configured for SynthVox VoxelMRI VR v1.0.0.");
        }

        // ── Validation helpers ────────────────────────────────────────────

        [MenuItem(MenuRoot + "Validate/Check Required Resources")]
        public static void ValidateResources()
        {
            string[] required = {
                "Resonance/FieldTables",
                "Anatomy/HandLabels",
                "Anatomy/AnatomyManifest",
                "AtlasSansSDF"
            };
            int missing = 0;
            foreach (var r in required)
            {
                if (Resources.Load(r) == null)
                { Debug.LogError($"[VoxelMRI] Missing resource: {r}"); missing++; }
                else
                    Debug.Log($"[VoxelMRI] OK: {r}");
            }
            Debug.Log(missing == 0
                ? "[VoxelMRI] All required resources found."
                : $"[VoxelMRI] {missing} resource(s) missing — check Assets/Resources/.");
        }

        [MenuItem(MenuRoot + "Validate/Log Diagnostic Buffer")]
        public static void FlushDiagnostics()
        {
            Core.DiagnosticLogger.Instance.Flush(50);
        }

        // ── Utilities ─────────────────────────────────────────────────────

        [MenuItem(MenuRoot + "Open Scene")]
        public static void OpenMainScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/VoxelMRI.unity");
        }

        [MenuItem(MenuRoot + "About VoxelMRI VR")]
        public static void ShowAbout()
        {
            EditorUtility.DisplayDialog("VoxelMRI VR",
                "VoxelMRI VR — Interactive MRI Physics Simulator\n" +
                "Version 1.0.0\n" +
                "Developer: SynthVox\n\n" +
                "An immersive Unity VR application for teaching MRI physics.\n" +
                "Built with Unity 6000.5.5f1 for Meta Quest 3 and Windows desktop.",
                "OK");
        }
    }
}
