using System;

namespace Box3DUnity.Benchmarks
{
    [Serializable]
    public sealed class PhysicsBenchmarkReport
    {
        public string unityVersion;
        public string platform;
        public string createdAtUtc;
        public PhysicsBenchmarkScenario scenario;
        public PhysicsBenchmarkRunResult[] runs;
    }

    [Serializable]
    public sealed class PhysicsBenchmarkRunResult
    {
        public string backend;
        public int dynamicBodyCount;
        public int totalBodyCount;
        public int contactCount;
        public int awakeBodyCount;
        public int warmupSteps;
        public int measureSteps;
        public double totalMeasureMilliseconds;
        public double averageStepMilliseconds;
        public double minStepMilliseconds;
        public double maxStepMilliseconds;
        public double p50StepMilliseconds;
        public double p95StepMilliseconds;
        public double p99StepMilliseconds;
        public int managedMemoryBytesBefore;
        public int managedMemoryBytesAfter;
        public int gcCollectionCountBefore;
        public int gcCollectionCountAfter;
        public string notes;
    }
}
