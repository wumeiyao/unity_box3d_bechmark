# Box3D Unity Benchmark Plan

## Goal

This project is a focused test bed for running Erin Catto's Box3D inside Unity and comparing it with Unity's built-in PhysX integration.

The first milestone is not a full physics replacement layer. The first milestone is a reliable native plugin that can create a Box3D world, add bodies, step simulation, and return transforms to Unity.

## Current Baseline

- Unity: 2022.3.34f1
- Project state: fresh project with `Assets/Scenes/SampleScene.unity`
- Existing packages: Unity MCP, Unity Skills, TextMeshPro, Timeline, UGUI, Visual Scripting, Unity physics modules
- Code organization: no existing runtime scripts or asmdefs
- Native tooling found locally: Apple clang is available; CMake is not currently installed
- Box3D source snapshot: `External/box3d` at commit `1bec63c9ee9b8a5bb54900f201c872585ee23260`

## Architecture

### `External/box3d`

Vendored upstream Box3D source. Keep this close to upstream and avoid local edits unless absolutely necessary.

### `Native/Box3DUnityBridge`

Small C bridge compiled together with Box3D into a single Unity native plugin.

Responsibilities:

- Hide Box3D struct ABI details from C#
- Convert Box3D world/body ids to integer handles
- Provide bulk-friendly API surfaces for visual sync and future benchmarks
- Export only Unity-facing bridge functions

### `Assets/Plugins/Box3D`

Unity native plugin output location.

Current first target:

- `Assets/Plugins/Box3D/macOS/libbox3d_unity_v2.dylib`

Future targets:

- Windows: `.dll`
- Linux: `.so`

### Future C# Layers

`Box3D.Unity`:

- P/Invoke declarations
- Safe handle wrappers
- Transform conversion
- Editor smoke test menu

`PhysicsBenchmarks.Core`:

- `IPhysicsBackend`
- scenario definitions
- result collection
- CSV/JSON export

`PhysicsBenchmarks.Box3D`:

- Box3D backend using bridge calls

`PhysicsBenchmarks.PhysX`:

- PhysX backend using `Physics.autoSimulation = false` and `Physics.Simulate`

## Milestones

### 1. Native Plugin

- Pull upstream Box3D source into `External/box3d`
- Compile Box3D and the Unity bridge into one native library
- Run a command-line smoke test against the bridge
- Place the library under `Assets/Plugins/Box3D/macOS`

Current status: complete on local macOS arm64.

Definition of done:

- `Native/Box3DUnityBridge/build_macos.sh` succeeds
- smoke test creates a world, creates a falling box, steps simulation, and reads a final transform
- Unity can discover the plugin file under `Assets/Plugins`
- current v2 plugin exports `b3u_get_body_transforms` for batched visual transform reads

Build command:

```bash
Native/Box3DUnityBridge/build_macos.sh
```

Optional universal build attempt:

```bash
ARCHS="arm64 x86_64" Native/Box3DUnityBridge/build_macos.sh
```

### 2. Unity P/Invoke Smoke Test

- Add C# declarations for bridge functions
- Add a tiny Editor menu or PlayMode scene runner
- Create one static floor and one dynamic box through Box3D
- Step at fixed `1/60` with 4 substeps
- Sync one visual cube transform

Current status: complete in `Assets/Scenes/SampleScene.unity`.

Definition of done:

- Press Play and see the Box3D cube fall onto a floor
- No Unity Rigidbody or Collider is used for the Box3D bodies

Verification notes:

- Unity log: `Box3D 0.1.0 smoke runner started. Double precision: False`
- Runtime dynamic box transform after simulation: approximately `(0.004, 0.500, -0.003)`
- Runtime visual objects contain `Transform`, `MeshFilter`, and `MeshRenderer`; no Unity physics components are used for Box3D bodies.

### 3. Benchmark Harness

- Define scenarios as data
- Run both backends from the same scenario
- Capture warmup and measured frames separately
- Export raw result files

Current status: first simulation-only harness complete.

Implemented:

- `PhysicsBenchmarkScenario`
- `PhysicsBenchmarkRunner`
- `Box3DBenchmarkBackend`
- `PhysXBenchmarkBackend`
- Editor menu: `Box3D/Benchmarks/Run Quick Simulation Benchmark`
- Editor menu: `Box3D/Benchmarks/Run Default Benchmark Matrix`
- JSON/CSV output under `BenchmarkResults/`
- Benchmark PlayMode suppresses the sample smoke runner so the benchmark scene is not contaminated by visual smoke-test objects.

Metrics:

- total simulation time
- ms/step
- p50/p95/p99 frame step cost
- body/shape/contact counts
- awake body count
- managed allocations and GC count
- Box3D profile/counter data
- Unity ProfilerRecorder data for PhysX

Current first-pass result files:

- `BenchmarkResults/QuickCubeSettle_20260704_080620.json`
- `BenchmarkResults/QuickCubeSettle_20260704_080620.csv`
- `BenchmarkResults/QuickCubeSettle_20260704_081246.json`
- `BenchmarkResults/QuickCubeSettle_20260704_081246.csv`
- `BenchmarkResults/DenseCubeSettle500_20260704_081246.json`
- `BenchmarkResults/DenseCubeSettle500_20260704_081246.csv`

QuickCubeSettle summary, Unity Editor on macOS:

| Backend | Dynamic bodies | Warmup | Measured steps | Avg ms/step | P95 ms/step | Notes |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Box3D | 100 | 0 | 240 | 0.012778 | 0.062200 | subSteps=4, workerCount=1 |
| Unity PhysX | 100 | 0 | 240 | 0.097861 | 0.170900 | local PhysicsScene |

Important caveat: both backends were sleeping by the end of the 240-step quick run. Add sustained-awake/continuous-input scenarios before drawing performance conclusions.

Default matrix summary from `20260704_081246`, Unity Editor on macOS:

| Scenario | Backend | Dynamic bodies | Warmup | Measured steps | Avg ms/step | P95 ms/step | End awake | Notes |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| QuickCubeSettle | Box3D | 100 | 0 | 240 | 0.014268 | 0.059800 | 0 | subSteps=4, workerCount=1 |
| QuickCubeSettle | Unity PhysX | 100 | 0 | 240 | 0.086838 | 0.115200 | 0 | local PhysicsScene |
| DenseCubeSettle500 | Box3D | 500 | 0 | 300 | 0.202978 | 0.536000 | 0 | subSteps=4, workerCount=1 |
| DenseCubeSettle500 | Unity PhysX | 500 | 0 | 300 | 0.411589 | 0.564700 | 498 | local PhysicsScene |

The dense case starts the stack 4 meters above the ground. This keeps the measurement window more active than the small quick case, but Box3D still reports all bodies asleep by the end. A future no-sleep bridge option or periodic disturbance scenario is still needed for sustained-awake measurements.

### 4. Scenario Matrix

First pass:

- single falling cube
- 100 cube pile
- 1000 cube pile
- tower stack
- many sleeping bodies
- raycast/query batch

Second pass:

- sphere and capsule shapes
- joints
- CCD/bullet cases
- mesh or heightfield collision
- multithreaded Box3D runs

## Benchmark Fairness Rules

- Compare simulation-only and Unity-integration modes separately.
- Disable Unity automatic simulation during PhysX benchmark runs.
- Use a fixed timestep, initially `1/60`.
- Keep Box3D substeps explicit, initially `4`.
- Avoid per-body P/Invoke in measured hot paths; prefer bulk APIs.
- Run final measurements in standalone release builds, not only in the Editor.
- Treat results as engineering performance comparisons under matched scenarios, not as proof that solver settings are physically identical.

## Immediate Next Steps

1. Add a native sleep-control bridge function after an Editor restart window.
2. Add a sustained-awake benchmark scenario.
3. Add standalone release build benchmark runs.
4. Add pooled visual spawning so high-count visual tests do not measure `Instantiate` spikes.

## Visual Physics Lab

Current status: first interactive visual lab complete.

Scene:

- `Assets/Scenes/VisualPhysicsLab.unity`

Setup menu:

- `Box3D/Visual Lab/Create Or Open Visual Test Scene`

Runtime flow:

1. Open `VisualPhysicsLab.unity`.
2. Press Play.
3. Choose `Box3D` or `Unity PhysX`.
4. Adjust `Count`, `Columns`, `Height`, `Spacing`, and Box3D `Substeps`.
5. Press `Spawn`, or use `+100`, `+500`, `+1000`.
6. Use `Pause`, `Step`, `Clear`, and `Reset Engine` while watching the scene.

Displayed stats:

- selected engine
- cube count
- awake count
- Box3D contact count when available
- simulation step count
- last step time
- rolling average step time

Validation:

- Runtime UI and scene controller compile with no console errors.
- Box3D visual lab smoke test generated 500 Box3D cubes and one Box3D ground object successfully.
- Box3D visual cubes use `Transform`, `MeshFilter`, and `MeshRenderer` only; Unity physics components are not used for Box3D bodies.
- Ground is `1000 x 2 x 1000`, large enough for current pile tests.
- Box3D visual sync now uses one native `b3u_get_body_transforms` call per frame instead of one P/Invoke call per body.

Visual retest after batched Box3D transform sync, Unity Editor on macOS:

| Backend | Dynamic cubes | Columns | Sample point | Last step ms | Rolling step ms | Awake | Notes |
| --- | ---: | ---: | --- | ---: | ---: | ---: | --- |
| Box3D | 1000 | 20 | 3s after spawn | 0.529 | 0.400 | n/a | simulation plus batched Transform sync |
| Unity PhysX | 1000 | 20 | 3s after spawn | 7.522 | 7.138 | n/a | `Physics.Simulate` in Script mode |
| Unity PhysX | 1000 | 20 | 8s after spawn | 7.918 | 7.484 | 3 | most bodies sleeping, simulate cost still high in this run |
| Box3D | 1000 | 20 | 8s after spawn | 0.556 | 0.467 | 0 | 3419 contacts reported |

Interpretation:

- The previous visual-lab risk was not Box3D simulation alone; it was Unity-side integration overhead: per-body P/Invoke and per-body `Transform` writes.
- The batch API removes the per-body native call cost. It does not remove the unavoidable cost of writing 1000 Unity `Transform`s every physics step.
- Current Editor retest favors Box3D strongly for this 1000-cube pile, but final conclusions still need sustained-awake scenarios and standalone release builds.

## Native Physics Shootout

Current status: first Unity-free native shootout complete.

Scope:

- No Unity runtime, no GameObjects, no rendering, no P/Invoke, no Transform sync.
- Box3D uses `External/box3d` directly.
- PhysX uses NVIDIA GameWorks PhysX 4.1 from `External/PhysX4`.
- PhysX 5 source is present at `External/PhysX`, but its current public presets are Linux/Windows oriented; macOS native work remains a separate follow-up.
- On Apple Silicon macOS, PhysX 4.1's official mac target is x86_64/SSE2, so the whole shootout is built and run as x86_64 under Rosetta for a same-architecture comparison.

Build and run:

```bash
Native/PhysicsShootout/build_macos.sh
arch -x86_64 Native/Build/PhysicsShootout/macOS/physics_shootout
```

Output:

- `BenchmarkResults/NativePhysicsShootout/NativePhysicsShootoutRaw3x_20260704_103808.csv`
- `BenchmarkResults/NativePhysicsShootout/NativePhysicsShootoutAggregate3x_20260704_103808.csv`

Native aggregate result, 300 measured steps, 3 repeats, dense cube settle:

| Dynamic cubes | Faster backend | Box3D avg mean ms | PhysX4 avg mean ms | Box3D p95 mean ms | PhysX4 p95 mean ms |
| ---: | --- | ---: | ---: | ---: | ---: |
| 500 | Box3D | 0.278907 | 0.471887 | 0.672722 | 0.820806 |
| 1000 | Box3D | 1.085694 | 1.206716 | 1.465458 | 1.660416 |
| 2000 | Box3D | 1.672518 | 2.129540 | 2.802069 | 3.729639 |
| 5000 | Box3D | 5.844403 | 10.306237 | 8.007888 | 15.127472 |
| 10000 | Box3D | 12.680199 | 18.130017 | 18.053097 | 30.579653 |

Interpretation:

- In this native CPU-only x86_64/Rosetta shootout, Box3D is faster at every tested scale.
- This contrasts with Unity-integrated visual/data runs where PhysX can catch up or overtake at larger body counts, reinforcing that Unity integration cost and PhysX version/configuration materially affect the conclusion.
- Next native follow-up should run PhysX 5 on a supported Linux build target and add sustained-awake disturbance scenarios.
