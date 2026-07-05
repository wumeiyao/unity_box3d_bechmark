namespace Box3DUnity.Benchmarks
{
    internal interface IPhysicsBenchmarkBackend
    {
        string Name { get; }
        void Setup(PhysicsBenchmarkScenario scenario);
        void Step(float fixedStep);
        PhysicsBenchmarkRunResult CaptureResult(PhysicsBenchmarkScenario scenario, StepTimingStats stats, BenchmarkMemoryStats memoryStats);
        void Cleanup();
    }
}
