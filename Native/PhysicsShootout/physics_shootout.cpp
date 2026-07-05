#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iomanip>
#include <iostream>
#include <memory>
#include <numeric>
#include <sstream>
#include <string>
#include <vector>

#include <box3d/box3d.h>
#include <PxPhysicsAPI.h>

namespace
{
struct Scenario
{
    const char* name;
    int count;
    int columnsX;
    int columnsZ;
    int layers;
};

struct RunResult
{
    std::string backend;
    int count = 0;
    int repeat = 0;
    int awake = -1;
    int contacts = -1;
    double avgMs = 0.0;
    double p50Ms = 0.0;
    double p95Ms = 0.0;
    double p99Ms = 0.0;
};

struct AggregateResult
{
    std::string backend;
    int count = 0;
    double avgMeanMs = 0.0;
    double avgMedianMs = 0.0;
    double p95MeanMs = 0.0;
    double p95MedianMs = 0.0;
    int samples = 0;
};

constexpr int kRepeats = 3;
constexpr int kMeasureSteps = 300;
constexpr float kFixedStep = 1.0f / 60.0f;
constexpr int kBox3DSubSteps = 4;
constexpr float kSpacing = 1.05f;
constexpr float kInitialHeightOffset = 4.0f;
constexpr float kDensity = 1.0f;
constexpr float kFriction = 0.6f;
constexpr float kRestitution = 0.0f;

double Percentile(std::vector<double> values, double percentile)
{
    if (values.empty())
    {
        return 0.0;
    }

    std::sort(values.begin(), values.end());
    const double scaled = (percentile / 100.0) * static_cast<double>(values.size());
    int index = static_cast<int>(std::ceil(scaled)) - 1;
    index = std::max(0, std::min(index, static_cast<int>(values.size()) - 1));
    return values[static_cast<size_t>(index)];
}

double Mean(const std::vector<double>& values)
{
    if (values.empty())
    {
        return 0.0;
    }

    return std::accumulate(values.begin(), values.end(), 0.0) / static_cast<double>(values.size());
}

double Median(std::vector<double> values)
{
    if (values.empty())
    {
        return 0.0;
    }

    std::sort(values.begin(), values.end());
    const size_t mid = values.size() / 2;
    return values.size() % 2 == 0 ? (values[mid - 1] + values[mid]) * 0.5 : values[mid];
}

template <typename StepFunc>
std::vector<double> MeasureSteps(StepFunc&& stepFunc)
{
    std::vector<double> timings;
    timings.reserve(kMeasureSteps);

    for (int i = 0; i < kMeasureSteps; ++i)
    {
        const auto start = std::chrono::steady_clock::now();
        stepFunc();
        const auto end = std::chrono::steady_clock::now();
        timings.push_back(std::chrono::duration<double, std::milli>(end - start).count());
    }

    return timings;
}

void ForEachPosition(const Scenario& scenario, const std::function<void(float, float, float)>& callback)
{
    const float startX = -0.5f * static_cast<float>(scenario.columnsX - 1) * kSpacing;
    const float startZ = -0.5f * static_cast<float>(scenario.columnsZ - 1) * kSpacing;
    const float baseY = 0.5f + kInitialHeightOffset;
    const float layerHeight = 1.0f * kSpacing;

    for (int y = 0; y < scenario.layers; ++y)
    {
        for (int x = 0; x < scenario.columnsX; ++x)
        {
            for (int z = 0; z < scenario.columnsZ; ++z)
            {
                callback(startX + static_cast<float>(x) * kSpacing,
                         baseY + static_cast<float>(y) * layerHeight,
                         startZ + static_cast<float>(z) * kSpacing);
            }
        }
    }
}

b3Vec3 MakeB3Vec3(float x, float y, float z)
{
    b3Vec3 value = {x, y, z};
    return value;
}

b3Quat MakeB3Quat()
{
    b3Quat value = {{0.0f, 0.0f, 0.0f}, 1.0f};
    return value;
}

void CreateBox3DBody(b3WorldId worldId, b3BodyType type, float x, float y, float z, float hx, float hy, float hz)
{
    b3BodyDef bodyDef = b3DefaultBodyDef();
    bodyDef.type = type;
    bodyDef.position = MakeB3Vec3(x, y, z);
    bodyDef.rotation = MakeB3Quat();

    b3BodyId bodyId = b3CreateBody(worldId, &bodyDef);

    b3ShapeDef shapeDef = b3DefaultShapeDef();
    shapeDef.density = kDensity;
    shapeDef.baseMaterial.friction = kFriction;
    shapeDef.baseMaterial.restitution = kRestitution;

    b3BoxHull hull = b3MakeBoxHull(hx, hy, hz);
    b3CreateHullShape(bodyId, &shapeDef, &hull.base);
}

RunResult RunBox3D(const Scenario& scenario, int repeat)
{
    b3WorldDef worldDef = b3DefaultWorldDef();
    worldDef.gravity = MakeB3Vec3(0.0f, -10.0f, 0.0f);
    worldDef.workerCount = 1;

    b3WorldId worldId = b3CreateWorld(&worldDef);
    CreateBox3DBody(worldId, b3_staticBody, 0.0f, -1.0f, 0.0f, 500.0f, 1.0f, 500.0f);

    ForEachPosition(scenario, [&](float x, float y, float z) {
        CreateBox3DBody(worldId, b3_dynamicBody, x, y, z, 0.5f, 0.5f, 0.5f);
    });

    std::vector<double> timings = MeasureSteps([&]() {
        b3World_Step(worldId, kFixedStep, kBox3DSubSteps);
    });

    const b3Counters counters = b3World_GetCounters(worldId);

    RunResult result;
    result.backend = "Box3D";
    result.count = scenario.count;
    result.repeat = repeat;
    result.awake = b3World_GetAwakeBodyCount(worldId);
    result.contacts = counters.contactCount;
    result.avgMs = Mean(timings);
    result.p50Ms = Percentile(timings, 50.0);
    result.p95Ms = Percentile(timings, 95.0);
    result.p99Ms = Percentile(timings, 99.0);

    b3DestroyWorld(worldId);
    return result;
}

class PhysXAllocator final : public physx::PxAllocatorCallback
{
public:
    void* allocate(size_t size, const char*, const char*, int) override
    {
        void* ptr = nullptr;
        posix_memalign(&ptr, 16, size);
        return ptr;
    }

    void deallocate(void* ptr) override
    {
        free(ptr);
    }
};

class PhysXErrorCallback final : public physx::PxErrorCallback
{
public:
    void reportError(physx::PxErrorCode::Enum, const char* message, const char* file, int line) override
    {
        std::cerr << "PhysX: " << file << ":" << line << " " << message << "\n";
    }
};

RunResult RunPhysX(const Scenario& scenario, int repeat)
{
    using namespace physx;

    PhysXAllocator allocator;
    PhysXErrorCallback errorCallback;

    PxFoundation* foundation = PxCreateFoundation(PX_PHYSICS_VERSION, allocator, errorCallback);
    PxTolerancesScale scale;
    PxPhysics* physics = PxCreatePhysics(PX_PHYSICS_VERSION, *foundation, scale, false, nullptr);
    PxDefaultCpuDispatcher* dispatcher = PxDefaultCpuDispatcherCreate(1);

    PxSceneDesc sceneDesc(scale);
    sceneDesc.gravity = PxVec3(0.0f, -10.0f, 0.0f);
    sceneDesc.cpuDispatcher = dispatcher;
    sceneDesc.filterShader = PxDefaultSimulationFilterShader;

    PxScene* scene = physics->createScene(sceneDesc);
    PxMaterial* material = physics->createMaterial(kFriction, kFriction, kRestitution);

    PxRigidStatic* ground = physics->createRigidStatic(PxTransform(PxVec3(0.0f, -1.0f, 0.0f)));
    PxShape* groundShape = physics->createShape(PxBoxGeometry(500.0f, 1.0f, 500.0f), *material);
    ground->attachShape(*groundShape);
    scene->addActor(*ground);
    groundShape->release();

    std::vector<PxRigidDynamic*> bodies;
    bodies.reserve(static_cast<size_t>(scenario.count));

    ForEachPosition(scenario, [&](float x, float y, float z) {
        PxRigidDynamic* body = physics->createRigidDynamic(PxTransform(PxVec3(x, y, z)));
        PxShape* shape = physics->createShape(PxBoxGeometry(0.5f, 0.5f, 0.5f), *material);
        body->attachShape(*shape);
        PxRigidBodyExt::updateMassAndInertia(*body, kDensity);
        scene->addActor(*body);
        bodies.push_back(body);
        shape->release();
    });

    std::vector<double> timings = MeasureSteps([&]() {
        scene->simulate(kFixedStep);
        scene->fetchResults(true);
    });

    int awake = 0;
    for (PxRigidDynamic* body : bodies)
    {
        if (!body->isSleeping())
        {
            ++awake;
        }
    }

    RunResult result;
    result.backend = "PhysX4";
    result.count = scenario.count;
    result.repeat = repeat;
    result.awake = awake;
    result.contacts = -1;
    result.avgMs = Mean(timings);
    result.p50Ms = Percentile(timings, 50.0);
    result.p95Ms = Percentile(timings, 95.0);
    result.p99Ms = Percentile(timings, 99.0);

    scene->release();
    dispatcher->release();
    material->release();
    physics->release();
    foundation->release();
    return result;
}

std::string Stamp()
{
    const auto now = std::chrono::system_clock::now();
    const std::time_t time = std::chrono::system_clock::to_time_t(now);
    std::tm tm{};
    gmtime_r(&time, &tm);

    std::ostringstream stream;
    stream << std::put_time(&tm, "%Y%m%d_%H%M%S");
    return stream.str();
}

void WriteRawCsv(const std::filesystem::path& path, const std::vector<RunResult>& results)
{
    std::ofstream file(path);
    file << "repeat,count,backend,avgMs,p50Ms,p95Ms,p99Ms,awake,contacts\n";
    file << std::fixed << std::setprecision(6);

    for (const RunResult& result : results)
    {
        file << result.repeat << ','
             << result.count << ','
             << result.backend << ','
             << result.avgMs << ','
             << result.p50Ms << ','
             << result.p95Ms << ','
             << result.p99Ms << ','
             << result.awake << ','
             << result.contacts << '\n';
    }
}

void WriteAggregateCsv(const std::filesystem::path& path, const std::vector<AggregateResult>& results)
{
    std::ofstream file(path);
    file << "count,backend,avgMeanMs,avgMedianMs,p95MeanMs,p95MedianMs,samples\n";
    file << std::fixed << std::setprecision(6);

    for (const AggregateResult& result : results)
    {
        file << result.count << ','
             << result.backend << ','
             << result.avgMeanMs << ','
             << result.avgMedianMs << ','
             << result.p95MeanMs << ','
             << result.p95MedianMs << ','
             << result.samples << '\n';
    }
}

std::vector<AggregateResult> Aggregate(const std::vector<RunResult>& rawResults)
{
    std::vector<AggregateResult> aggregates;
    const std::vector<std::string> backends = {"Box3D", "PhysX4"};
    const std::vector<int> counts = {500, 1000, 2000, 5000, 10000};

    for (int count : counts)
    {
        for (const std::string& backend : backends)
        {
            std::vector<double> averages;
            std::vector<double> p95s;

            for (const RunResult& result : rawResults)
            {
                if (result.count == count && result.backend == backend)
                {
                    averages.push_back(result.avgMs);
                    p95s.push_back(result.p95Ms);
                }
            }

            AggregateResult aggregate;
            aggregate.count = count;
            aggregate.backend = backend;
            aggregate.avgMeanMs = Mean(averages);
            aggregate.avgMedianMs = Median(averages);
            aggregate.p95MeanMs = Mean(p95s);
            aggregate.p95MedianMs = Median(p95s);
            aggregate.samples = static_cast<int>(averages.size());
            aggregates.push_back(aggregate);
        }
    }

    return aggregates;
}
}

int main()
{
    const std::vector<Scenario> scenarios = {
        {"NativeCubeSettle500", 500, 10, 10, 5},
        {"NativeCubeSettle1000", 1000, 10, 10, 10},
        {"NativeCubeSettle2000", 2000, 20, 20, 5},
        {"NativeCubeSettle5000", 5000, 25, 20, 10},
        {"NativeCubeSettle10000", 10000, 25, 20, 20},
    };

    std::vector<RunResult> rawResults;

    for (int repeat = 1; repeat <= kRepeats; ++repeat)
    {
        for (const Scenario& scenario : scenarios)
        {
            std::cout << "Running repeat " << repeat << ", count " << scenario.count << " Box3D\n";
            rawResults.push_back(RunBox3D(scenario, repeat));

            std::cout << "Running repeat " << repeat << ", count " << scenario.count << " PhysX4\n";
            rawResults.push_back(RunPhysX(scenario, repeat));
        }
    }

    const std::filesystem::path outputDir = std::filesystem::current_path() / "BenchmarkResults" / "NativePhysicsShootout";
    std::filesystem::create_directories(outputDir);

    const std::string stamp = Stamp();
    const std::filesystem::path rawPath = outputDir / ("NativePhysicsShootoutRaw3x_" + stamp + ".csv");
    const std::filesystem::path aggregatePath = outputDir / ("NativePhysicsShootoutAggregate3x_" + stamp + ".csv");

    WriteRawCsv(rawPath, rawResults);
    WriteAggregateCsv(aggregatePath, Aggregate(rawResults));

    std::cout << "Wrote " << rawPath << "\n";
    std::cout << "Wrote " << aggregatePath << "\n";
    return 0;
}
