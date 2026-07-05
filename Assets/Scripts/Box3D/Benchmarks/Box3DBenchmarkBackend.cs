using UnityEngine;

namespace Box3DUnity.Benchmarks
{
    internal sealed class Box3DBenchmarkBackend : IPhysicsBenchmarkBackend
    {
        private uint _worldHandle;
        private int _subStepCount;

        public string Name => "Box3D";

        public void Setup(PhysicsBenchmarkScenario scenario)
        {
            _worldHandle = Box3DNative.CreateWorld(scenario.gravity.x, scenario.gravity.y, scenario.gravity.z, scenario.box3DWorkerCount);
            _subStepCount = scenario.box3DSubSteps;
            CreateBox(scenario, Box3DBodyType.Static, scenario.groundPosition, scenario.groundHalfExtents);

            ForEachDynamicPosition(scenario, position =>
            {
                CreateBox(scenario, Box3DBodyType.Dynamic, position, scenario.boxHalfExtents);
            });
        }

        public void Step(float fixedStep)
        {
            Box3DNative.StepWorld(_worldHandle, fixedStep, _subStepCount);
        }

        public PhysicsBenchmarkRunResult CaptureResult(PhysicsBenchmarkScenario scenario, StepTimingStats stats, BenchmarkMemoryStats memoryStats)
        {
            return new PhysicsBenchmarkRunResult
            {
                backend = Name,
                dynamicBodyCount = scenario.DynamicBodyCount,
                totalBodyCount = Box3DNative.GetBodyCount(_worldHandle),
                contactCount = Box3DNative.GetContactCount(_worldHandle),
                awakeBodyCount = Box3DNative.GetAwakeBodyCount(_worldHandle),
                warmupSteps = scenario.warmupSteps,
                measureSteps = stats.Count,
                totalMeasureMilliseconds = stats.TotalMilliseconds(),
                averageStepMilliseconds = stats.AverageMilliseconds(),
                minStepMilliseconds = stats.MinMilliseconds(),
                maxStepMilliseconds = stats.MaxMilliseconds(),
                p50StepMilliseconds = stats.PercentileMilliseconds(50.0),
                p95StepMilliseconds = stats.PercentileMilliseconds(95.0),
                p99StepMilliseconds = stats.PercentileMilliseconds(99.0),
                managedMemoryBytesBefore = memoryStats.ManagedBytesBefore,
                managedMemoryBytesAfter = memoryStats.ManagedBytesAfter,
                gcCollectionCountBefore = memoryStats.GcCountBefore,
                gcCollectionCountAfter = memoryStats.GcCountAfter,
                notes = $"subSteps={scenario.box3DSubSteps}, workerCount={scenario.box3DWorkerCount}, nativeBytes={Box3DNative.GetByteCount()}"
            };
        }

        public void Cleanup()
        {
            if (_worldHandle != 0u)
            {
                Box3DNative.DestroyWorld(_worldHandle);
                _worldHandle = 0u;
            }
        }

        private ulong CreateBox(PhysicsBenchmarkScenario scenario, Box3DBodyType bodyType, Vector3 position, Vector3 halfExtents)
        {
            return Box3DNative.CreateBoxBody(
                _worldHandle,
                (int)bodyType,
                position.x,
                position.y,
                position.z,
                0f,
                0f,
                0f,
                1f,
                halfExtents.x,
                halfExtents.y,
                halfExtents.z,
                scenario.density,
                scenario.friction,
                scenario.restitution);
        }

        private static void ForEachDynamicPosition(PhysicsBenchmarkScenario scenario, System.Action<Vector3> action)
        {
            float startX = -0.5f * (scenario.columnsX - 1) * scenario.spacing;
            float startZ = -0.5f * (scenario.columnsZ - 1) * scenario.spacing;
            float baseY = scenario.groundPosition.y + scenario.groundHalfExtents.y + scenario.boxHalfExtents.y + scenario.initialHeightOffset;
            float layerHeight = scenario.boxHalfExtents.y * 2f * scenario.spacing;

            for (int y = 0; y < scenario.layers; y++)
            {
                for (int x = 0; x < scenario.columnsX; x++)
                {
                    for (int z = 0; z < scenario.columnsZ; z++)
                    {
                        action(new Vector3(startX + x * scenario.spacing, baseY + y * layerHeight, startZ + z * scenario.spacing));
                    }
                }
            }
        }
    }
}
