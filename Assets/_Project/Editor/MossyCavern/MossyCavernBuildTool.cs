using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MossyCavern.Editor
{
    public static class MossyCavernBuildTool
    {
        [MenuItem("MossyCavern/Build Windows x64 (.exe)")]
        public static void BuildWindows64()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[MossyCavernBuildTool] No hay escenas habilitadas en EditorBuildSettings.");
                EditorApplication.Exit(1);
                return;
            }

            string outputPath = "Build/MossyCavern.exe";
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[MossyCavernBuildTool] Build exitoso: {outputPath} ({summary.totalSize / (1024f * 1024f):0.0} MB) en {summary.totalTime.TotalSeconds:0.0} s");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[MossyCavernBuildTool] Build fallido: {summary.result} (errores: {summary.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
