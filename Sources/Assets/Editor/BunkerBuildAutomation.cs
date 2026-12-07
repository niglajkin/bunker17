using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Bunker17.Editor
{
    [InitializeOnLoad]
    public static class BunkerBuildAutomation
    {
        private const string RequestFile = "Builds/REQUEST_MAC_BUILD";
        private const string ResultFile = "Builds/MAC_BUILD_RESULT.txt";
        private const string MacOutput = "Builds/macOS/Bunker 17.app";

        static BunkerBuildAutomation()
        {
            EditorApplication.delayCall += BuildIfRequested;
        }

        [MenuItem("Bunker 17/Build macOS")]
        public static void BuildMacFromMenu()
        {
            BuildMac();
        }

        [MenuItem("Bunker 17/Build Windows")]
        public static void BuildWindowsFromMenu()
        {
            BunkerSceneBuilder.RebuildScene();
            ConfigurePlayer();
            // StandaloneWindows64 supports both ARM64 and x86-64. Unity 6 stores
            // this choice in per-platform build settings, so set it explicitly
            // instead of inheriting the Apple-silicon editor architecture.
            string windows64Target = BuildPipeline.GetBuildTargetName(BuildTarget.StandaloneWindows64);
            EditorUserBuildSettings.SetPlatformSettings(windows64Target, "Architecture", "x64");
            Directory.CreateDirectory("Builds/Windows");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = "Builds/Windows/Bunker 17.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildPipeline.BuildPlayer(options);
        }

        public static void BuildMac()
        {
            BunkerSceneBuilder.RebuildScene();
            ConfigurePlayer();
            Directory.CreateDirectory("Builds/macOS");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = MacOutput,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            string result = report.summary.result == BuildResult.Succeeded
                ? $"SUCCESS\nOutput: {Path.GetFullPath(MacOutput)}\nSize: {report.summary.totalSize} bytes\nCompleted: {DateTime.Now:O}\n"
                : $"FAILED\nResult: {report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\nCompleted: {DateTime.Now:O}\n";
            File.WriteAllText(ResultFile, result);
            AssetDatabase.Refresh();
            Debug.Log(result);
        }

        private static void BuildIfRequested()
        {
            if (!File.Exists(RequestFile))
                return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildIfRequested;
                return;
            }

            File.Delete(RequestFile);
            BuildMac();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "University Project";
            PlayerSettings.productName = "Bunker 17";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.university.bunker17");
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static string[] EnabledScenes()
        {
            return Array.ConvertAll(
                Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled),
                scene => scene.path);
        }
    }
}
