using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    public static class BuildPipelineMenu
    {
        [MenuItem("Aetherforge/Build/macOS Release")]
        public static void Release() => Build("Builds/macOS/Aetherforge.app", BuildOptions.None);

        [MenuItem("Aetherforge/Build/macOS Development")]
        public static void Development() => Build("Builds/macOS-Dev/Aetherforge.app", BuildOptions.Development);

        private static void Build(string path, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Paths.Title, Paths.Scene }, target = BuildTarget.StandaloneOSX, locationPathName = path, options = options
            });
            BuildSummary summary = report.summary;
            string text = "AETHERFORGE build " + summary.result + " " + summary.totalSize / 1048576 + " MB, " + summary.totalErrors + " errors, " + summary.totalWarnings + " warnings, " + summary.totalTime;
            if (summary.result != BuildResult.Succeeded) throw new BuildFailedException(text);
            Debug.Log(text);
        }

        private sealed class BuildFailedException : System.Exception
        {
            public BuildFailedException(string message) : base(message) { }
        }
    }
}
