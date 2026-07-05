#if UNITY_EDITOR
using Box3DUnity.Benchmarks;
using UnityEditor;
using UnityEngine;

namespace Box3DUnity.Editor
{
    [InitializeOnLoad]
    public static class Box3DBenchmarkMenu
    {
        private const string AutoRunSessionKey = "Box3DUnity.Benchmarks.AutoRunQuickSimulationBenchmark";

        static Box3DBenchmarkMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Box3D/Benchmarks/Run Quick Simulation Benchmark")]
        public static void RunQuickSimulationBenchmark()
        {
            RequestBenchmarkRun("quick");
        }

        [MenuItem("Box3D/Benchmarks/Run Default Benchmark Matrix")]
        public static void RunDefaultBenchmarkMatrix()
        {
            RequestBenchmarkRun("matrix");
        }

        private static void RequestBenchmarkRun(string runMode)
        {
            if (!EditorApplication.isPlaying)
            {
                SessionState.SetBool(AutoRunSessionKey, true);
                SessionState.SetString(AutoRunSessionKey + ".Mode", runMode);
                Debug.Log("Entering Play mode to run the Box3D vs PhysX benchmark.");
                EditorApplication.EnterPlaymode();
                return;
            }

            RunBenchmark(runMode, exitPlayModeWhenDone: false);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(AutoRunSessionKey, false))
            {
                return;
            }

            SessionState.SetBool(AutoRunSessionKey, false);
            string runMode = SessionState.GetString(AutoRunSessionKey + ".Mode", "quick");
            SessionState.EraseString(AutoRunSessionKey + ".Mode");
            EditorApplication.delayCall += () => RunBenchmark(runMode, exitPlayModeWhenDone: true);
        }

        private static void RunBenchmark(string runMode, bool exitPlayModeWhenDone)
        {
            PhysicsBenchmarkReport[] reports = runMode == "matrix"
                ? PhysicsBenchmarkRunner.RunDefaultMatrix()
                : new[] { PhysicsBenchmarkRunner.RunQuickComparison() };

            foreach (PhysicsBenchmarkReport report in reports)
            {
                string outputBasePath = PhysicsBenchmarkRunner.WriteReport(report);

                foreach (PhysicsBenchmarkRunResult run in report.runs)
                {
                    Debug.Log(
                        $"{report.scenario.name} / {run.backend}: bodies={run.dynamicBodyCount}, avg={run.averageStepMilliseconds:F4} ms, " +
                        $"p95={run.p95StepMilliseconds:F4} ms, awake={run.awakeBodyCount}, contacts={run.contactCount}");
                }

                Debug.Log($"Benchmark report written to {outputBasePath}.json and .csv");
            }

            AssetDatabase.Refresh();

            if (exitPlayModeWhenDone)
            {
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
