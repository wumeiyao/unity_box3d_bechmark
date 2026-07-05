using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Box3DUnity.Benchmarks
{
    internal sealed class PhysXBenchmarkBackend : IPhysicsBenchmarkBackend
    {
        private readonly List<Rigidbody> _rigidbodies = new List<Rigidbody>();
        private Scene _scene;
        private PhysicsScene _physicsScene;

        public string Name => "Unity PhysX";

        public void Setup(PhysicsBenchmarkScenario scenario)
        {
            _rigidbodies.Clear();
            _scene = SceneManager.CreateScene($"PhysXBenchmarkScene_{Guid.NewGuid():N}", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            _physicsScene = _scene.GetPhysicsScene();
            Physics.gravity = scenario.gravity;

            CreateBoxColliderOnly("PhysX Ground", scenario.groundPosition, scenario.groundHalfExtents * 2f, false);

            ForEachDynamicPosition(scenario, position =>
            {
                CreateBoxColliderOnly("PhysX Dynamic Box", position, scenario.boxHalfExtents * 2f, true);
            });
        }

        public void Step(float fixedStep)
        {
            _physicsScene.Simulate(fixedStep);
        }

        public PhysicsBenchmarkRunResult CaptureResult(PhysicsBenchmarkScenario scenario, StepTimingStats stats, BenchmarkMemoryStats memoryStats)
        {
            int awakeCount = 0;

            for (int i = 0; i < _rigidbodies.Count; i++)
            {
                if (!_rigidbodies[i].IsSleeping())
                {
                    awakeCount++;
                }
            }

            return new PhysicsBenchmarkRunResult
            {
                backend = Name,
                dynamicBodyCount = scenario.DynamicBodyCount,
                totalBodyCount = scenario.DynamicBodyCount + 1,
                contactCount = -1,
                awakeBodyCount = awakeCount,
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
                notes = "local PhysicsScene, collider-only GameObjects"
            };
        }

        public void Cleanup()
        {
            _rigidbodies.Clear();

            if (_scene.IsValid())
            {
                SceneManager.UnloadSceneAsync(_scene);
            }
        }

        private void CreateBoxColliderOnly(string objectName, Vector3 position, Vector3 scale, bool dynamicBody)
        {
            GameObject gameObject = new GameObject(objectName);
            SceneManager.MoveGameObjectToScene(gameObject, _scene);
            gameObject.transform.position = position;
            gameObject.transform.localScale = scale;

            BoxCollider collider = gameObject.AddComponent<BoxCollider>();
            collider.size = Vector3.one;

            if (!dynamicBody)
            {
                return;
            }

            Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
            rigidbody.mass = 1f;
            rigidbody.useGravity = true;
            rigidbody.interpolation = RigidbodyInterpolation.None;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _rigidbodies.Add(rigidbody);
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
