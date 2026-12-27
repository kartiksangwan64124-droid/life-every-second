#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LifeEverySecond.Editor
{
    public static class WindowsBuildEditor
    {
        private const string OutputExePath = "Builds/Windows/LifeEverySecond.exe";

        [MenuItem("LIFE/Build Windows 64-bit Release")]
        public static void BuildWindowsReleaseMenu()
        {
            var report = RunBuild();
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("LIFE BUILD FAILED: " + report.summary.result);
            }
        }

        public static void BuildWindowsReleaseFromBatch()
        {
            try
            {
                var report = RunBuild();
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError(string.Format("LIFE BUILD FAILED: result={0}, errors={1}",
                        report.summary.result, report.summary.totalErrors));
                    EditorApplication.Exit(1);
                    return;
                }
                Debug.Log("LIFE BUILD PASSED.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static BuildReport RunBuild()
        {
            string outDir = Path.GetDirectoryName(OutputExePath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            string[] scenes = new string[]
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/NavjeevanCity.unity"
            };

            // Ensure Release player defaults tuned for Ryzen 5 / 8 GB RAM
            PlayerSettings.productName = "LIFE: EVERY SECOND";
            PlayerSettings.companyName = "Navjeevan Studios";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputExePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None // Release build (Development disabled)
            };

            Debug.Log("LIFE BUILD: Starting Windows x86_64 Release build -> " + OutputExePath);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(string.Format(
                "LIFE BUILD SUMMARY: result={0}, errors={1}, warnings={2}, totalSizeBytes={3}, durationSec={4:F2}",
                summary.result,
                summary.totalErrors,
                summary.totalWarnings,
                summary.totalSize,
                summary.totalTime.TotalSeconds));

            return report;
        }
    }
}
#endif
