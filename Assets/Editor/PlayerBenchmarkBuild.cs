using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Box3DUnity.Editor
{
    public static class PlayerBenchmarkBuild
    {
        public static void BuildMacOS()
        {
            const string scenePath = "Assets/Scenes/PlayerBenchmark.unity";
            string outputPath = Environment.GetEnvironmentVariable("PLAYER_BENCHMARK_BUILD_PATH");

            if (string.IsNullOrEmpty(outputPath))
            {
                outputPath = "Builds/PlayerBenchmark/macOS/TestBox3D_PlayerBenchmark.app";
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            PlayerSettings.companyName = "Box3DUnity";
            PlayerSettings.productName = "TestBox3D";
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);
            TrySetMacArchitectureArm64();

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.CleanBuildCache
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Player benchmark build failed: {summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
            }

            UnityEngine.Debug.Log($"Player benchmark build succeeded: {outputPath}, size={summary.totalSize}");
        }

        private static void TrySetMacArchitectureArm64()
        {
            Type settingsType = Type.GetType("UnityEditor.OSXStandalone.UserBuildSettings, UnityEditor");

            if (settingsType == null)
            {
                return;
            }

            PropertyInfo architectureProperty = settingsType.GetProperty("architecture", BindingFlags.Public | BindingFlags.Static);

            if (architectureProperty == null || !architectureProperty.CanWrite)
            {
                return;
            }

            Type enumType = architectureProperty.PropertyType;
            object value = null;

            foreach (string name in new[] { "ARM64", "Arm64", "arm64", "x64ARM64" })
            {
                if (Enum.IsDefined(enumType, name))
                {
                    value = Enum.Parse(enumType, name);
                    break;
                }
            }

            if (value != null)
            {
                architectureProperty.SetValue(null, value, null);
            }
        }
    }
}
