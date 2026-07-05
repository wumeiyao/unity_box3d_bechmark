using System;
using UnityEngine;

namespace Box3DUnity.Benchmarks
{
    [Serializable]
    public sealed class PhysicsBenchmarkScenario
    {
        public string name = "QuickCubeSettle";
        public int columnsX = 5;
        public int columnsZ = 5;
        public int layers = 4;
        public int warmupSteps = 0;
        public int measureSteps = 240;
        public float fixedStep = 1f / 60f;
        public int box3DSubSteps = 4;
        public int box3DWorkerCount = 1;
        public Vector3 gravity = new Vector3(0f, -10f, 0f);
        public Vector3 boxHalfExtents = new Vector3(0.5f, 0.5f, 0.5f);
        public Vector3 groundHalfExtents = new Vector3(20f, 1f, 20f);
        public Vector3 groundPosition = new Vector3(0f, -1f, 0f);
        public float spacing = 1.05f;
        public float initialHeightOffset = 0f;
        public float density = 1f;
        public float friction = 0.6f;
        public float restitution = 0f;

        public int DynamicBodyCount => Mathf.Max(0, columnsX) * Mathf.Max(0, columnsZ) * Mathf.Max(0, layers);

        public static PhysicsBenchmarkScenario QuickCubeStack()
        {
            return new PhysicsBenchmarkScenario();
        }

        public static PhysicsBenchmarkScenario DenseCubeSettle500()
        {
            return new PhysicsBenchmarkScenario
            {
                name = "DenseCubeSettle500",
                columnsX = 10,
                columnsZ = 10,
                layers = 5,
                warmupSteps = 0,
                measureSteps = 300,
                initialHeightOffset = 4f
            };
        }

        public static PhysicsBenchmarkScenario[] DefaultMatrix()
        {
            return new[]
            {
                QuickCubeStack(),
                DenseCubeSettle500()
            };
        }
    }
}
