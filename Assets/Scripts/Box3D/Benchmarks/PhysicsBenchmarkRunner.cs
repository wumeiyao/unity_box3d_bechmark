using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Box3DUnity.Benchmarks
{
    public static class PhysicsBenchmarkRunner
    {
        public static PhysicsBenchmarkReport RunQuickComparison()
        {
            return RunScenario(PhysicsBenchmarkScenario.QuickCubeStack());
        }

        public static PhysicsBenchmarkReport[] RunDefaultMatrix()
        {
            PhysicsBenchmarkScenario[] scenarios = PhysicsBenchmarkScenario.DefaultMatrix();
            PhysicsBenchmarkReport[] reports = new PhysicsBenchmarkReport[scenarios.Length];

            for (int i = 0; i < scenarios.Length; i++)
            {
                reports[i] = RunScenario(scenarios[i]);
            }

            return reports;
        }

        public static PhysicsBenchmarkReport RunScenario(PhysicsBenchmarkScenario scenario)
        {
            IPhysicsBenchmarkBackend[] backends =
            {
                new Box3DBenchmarkBackend(),
                new PhysXBenchmarkBackend()
            };

            PhysicsBenchmarkRunResult[] results = new PhysicsBenchmarkRunResult[backends.Length];

            for (int i = 0; i < backends.Length; i++)
            {
                results[i] = RunBackend(backends[i], scenario);
            }

            return new PhysicsBenchmarkReport
            {
                unityVersion = Application.unityVersion,
                platform = Application.platform.ToString(),
                createdAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                scenario = scenario,
                runs = results
            };
        }

        public static string WriteReport(PhysicsBenchmarkReport report)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            string outputDirectory = Path.Combine(projectRoot, "BenchmarkResults");
            Directory.CreateDirectory(outputDirectory);

            string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string basePath = Path.Combine(outputDirectory, $"{report.scenario.name}_{stamp}");
            File.WriteAllText(basePath + ".json", JsonUtility.ToJson(report, true));
            File.WriteAllText(basePath + ".csv", ToCsv(report));
            return basePath;
        }

        private static PhysicsBenchmarkRunResult RunBackend(IPhysicsBenchmarkBackend backend, PhysicsBenchmarkScenario scenario)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            try
            {
                backend.Setup(scenario);

                for (int i = 0; i < scenario.warmupSteps; i++)
                {
                    backend.Step(scenario.fixedStep);
                }

                int managedBefore = (int)Math.Min(int.MaxValue, GC.GetTotalMemory(false));
                int gcBefore = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
                StepTimingStats stats = new StepTimingStats(scenario.measureSteps);

                for (int i = 0; i < scenario.measureSteps; i++)
                {
                    stats.Measure(() => backend.Step(scenario.fixedStep));
                }

                int managedAfter = (int)Math.Min(int.MaxValue, GC.GetTotalMemory(false));
                int gcAfter = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);

                return backend.CaptureResult(
                    scenario,
                    stats,
                    new BenchmarkMemoryStats(managedBefore, managedAfter, gcBefore, gcAfter));
            }
            finally
            {
                backend.Cleanup();
            }
        }

        private static string ToCsv(PhysicsBenchmarkReport report)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("backend,dynamicBodyCount,totalBodyCount,contactCount,awakeBodyCount,warmupSteps,measureSteps,totalMs,avgMs,minMs,maxMs,p50Ms,p95Ms,p99Ms,managedBefore,managedAfter,gcBefore,gcAfter,notes");

            foreach (PhysicsBenchmarkRunResult run in report.runs)
            {
                builder.Append(run.backend).Append(',')
                    .Append(run.dynamicBodyCount).Append(',')
                    .Append(run.totalBodyCount).Append(',')
                    .Append(run.contactCount).Append(',')
                    .Append(run.awakeBodyCount).Append(',')
                    .Append(run.warmupSteps).Append(',')
                    .Append(run.measureSteps).Append(',')
                    .Append(run.totalMeasureMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.averageStepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.minStepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.maxStepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p50StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p95StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p99StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.managedMemoryBytesBefore).Append(',')
                    .Append(run.managedMemoryBytesAfter).Append(',')
                    .Append(run.gcCollectionCountBefore).Append(',')
                    .Append(run.gcCollectionCountAfter).Append(',')
                    .Append('"').Append(run.notes.Replace("\"", "\"\"")).Append('"')
                    .AppendLine();
            }

            return builder.ToString();
        }
    }
}
