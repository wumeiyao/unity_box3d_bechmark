using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Box3DUnity.Benchmarks;
using UnityEngine;

namespace Box3DUnity
{
    public sealed class PlayerBenchmarkRunner : MonoBehaviour
    {
        private const int Repeats = 3;
        private static readonly int[] Counts = { 500, 1000, 2000, 5000, 10000 };

        private IEnumerator Start()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;

            yield return null;

            try
            {
                string outputDirectory = ResolveOutputDirectory();
                Directory.CreateDirectory(outputDirectory);

                List<PhysicsBenchmarkRunResult> rawResults = new List<PhysicsBenchmarkRunResult>(Counts.Length * Repeats * 2);
                string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);

                for (int repeat = 1; repeat <= Repeats; repeat++)
                {
                    for (int i = 0; i < Counts.Length; i++)
                    {
                        PhysicsBenchmarkScenario scenario = CreateScenario(Counts[i], repeat);
                        Debug.Log($"Player benchmark running {scenario.name}");
                        PhysicsBenchmarkReport report = PhysicsBenchmarkRunner.RunScenario(scenario);

                        for (int runIndex = 0; runIndex < report.runs.Length; runIndex++)
                        {
                            rawResults.Add(report.runs[runIndex]);
                        }
                    }
                }

                string rawPath = Path.Combine(outputDirectory, $"PlayerBatchScaleRaw3x_{stamp}.csv");
                string aggregatePath = Path.Combine(outputDirectory, $"PlayerBatchScaleAggregate3x_{stamp}.csv");
                File.WriteAllText(rawPath, ToRawCsv(rawResults));
                File.WriteAllText(aggregatePath, ToAggregateCsv(rawResults));
                Debug.Log($"Player benchmark wrote raw results: {rawPath}");
                Debug.Log($"Player benchmark wrote aggregate results: {aggregatePath}");
                Application.Quit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Application.Quit(1);
            }
        }

        private static PhysicsBenchmarkScenario CreateScenario(int count, int repeat)
        {
            int columnsX = 10;
            int columnsZ = 10;
            int layers = 5;

            if (count == 1000)
            {
                layers = 10;
            }
            else if (count == 2000)
            {
                columnsX = 20;
                columnsZ = 20;
                layers = 5;
            }
            else if (count == 5000)
            {
                columnsX = 25;
                columnsZ = 20;
                layers = 10;
            }
            else if (count == 10000)
            {
                columnsX = 25;
                columnsZ = 20;
                layers = 20;
            }

            return new PhysicsBenchmarkScenario
            {
                name = $"PlayerBatchCubeSettle{count}_R{repeat}",
                columnsX = columnsX,
                columnsZ = columnsZ,
                layers = layers,
                warmupSteps = 0,
                measureSteps = 300,
                fixedStep = 1f / 60f,
                box3DSubSteps = 4,
                box3DWorkerCount = 1,
                gravity = new Vector3(0f, -10f, 0f),
                boxHalfExtents = new Vector3(0.5f, 0.5f, 0.5f),
                groundHalfExtents = new Vector3(500f, 1f, 500f),
                groundPosition = new Vector3(0f, -1f, 0f),
                spacing = 1.05f,
                initialHeightOffset = 4f,
                density = 1f,
                friction = 0.6f,
                restitution = 0f
            };
        }

        private static string ResolveOutputDirectory()
        {
            string[] args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--benchmark-output-dir")
                {
                    return args[i + 1];
                }
            }

            return Path.Combine(Application.persistentDataPath, "BenchmarkResults");
        }

        private static string ToRawCsv(List<PhysicsBenchmarkRunResult> results)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("count,backend,avgMs,p50Ms,p95Ms,p99Ms,awake,contacts");

            for (int i = 0; i < results.Count; i++)
            {
                PhysicsBenchmarkRunResult run = results[i];
                builder.Append(run.dynamicBodyCount).Append(',')
                    .Append(run.backend).Append(',')
                    .Append(run.averageStepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p50StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p95StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.p99StepMilliseconds.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                    .Append(run.awakeBodyCount).Append(',')
                    .Append(run.contactCount)
                    .AppendLine();
            }

            return builder.ToString();
        }

        private static string ToAggregateCsv(List<PhysicsBenchmarkRunResult> results)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("count,backend,avgMeanMs,avgMedianMs,p95MeanMs,p95MedianMs,samples");

            for (int countIndex = 0; countIndex < Counts.Length; countIndex++)
            {
                AppendAggregate(builder, results, Counts[countIndex], "Box3D");
                AppendAggregate(builder, results, Counts[countIndex], "Unity PhysX");
            }

            return builder.ToString();
        }

        private static void AppendAggregate(StringBuilder builder, List<PhysicsBenchmarkRunResult> results, int count, string backend)
        {
            List<double> averages = new List<double>(Repeats);
            List<double> p95s = new List<double>(Repeats);

            for (int i = 0; i < results.Count; i++)
            {
                PhysicsBenchmarkRunResult run = results[i];

                if (run.dynamicBodyCount == count && run.backend == backend)
                {
                    averages.Add(run.averageStepMilliseconds);
                    p95s.Add(run.p95StepMilliseconds);
                }
            }

            builder.Append(count).Append(',')
                .Append(backend).Append(',')
                .Append(Mean(averages).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Median(averages).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Mean(p95s).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Median(p95s).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(averages.Count)
                .AppendLine();
        }

        private static double Mean(List<double> values)
        {
            if (values.Count == 0)
            {
                return 0.0;
            }

            double total = 0.0;

            for (int i = 0; i < values.Count; i++)
            {
                total += values[i];
            }

            return total / values.Count;
        }

        private static double Median(List<double> values)
        {
            if (values.Count == 0)
            {
                return 0.0;
            }

            values.Sort();
            int mid = values.Count / 2;
            return values.Count % 2 == 0 ? (values[mid - 1] + values[mid]) * 0.5 : values[mid];
        }
    }
}
