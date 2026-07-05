# Unity Box3D Benchmark

Unity project for testing Erin Catto's experimental [Box3D](https://github.com/erincatto/box3d) physics engine inside Unity, then comparing it with Unity's built-in PhysX integration and a native PhysX shootout.

Repository: `wumeiyao/unity_box3d_bechmark`

## What This Contains

- Unity 2022.3.34f1 project.
- Native Box3D Unity plugin bridge for macOS.
- Runtime visual lab scene for spawning and observing cube piles.
- Editor/Player benchmark runners for Box3D vs Unity PhysX.
- Native command-line benchmark comparing Box3D with PhysX 4.1 outside Unity.
- Benchmark CSVs and a detailed Chinese test report.

## Key Results

The results depend heavily on what is being measured:

- **Native pure-engine shootout:** Box3D is faster than PhysX 4.1 across 500, 1000, 2000, 5000, and 10000 cube pile tests.
- **Unity Editor simulation-only:** Box3D wins small cases, but Unity PhysX can overtake at some larger scales.
- **Standalone Player / IL2CPP:** Both backends are faster than Editor. Box3D wins at 500 cubes and narrowly on average at 2000 cubes; Unity PhysX wins at 1000, 5000, and 10000 cubes.
- **Visual lab:** Box3D performance improved substantially after replacing per-body P/Invoke transform reads with a batched transform API.

Full report:

- [Docs/Box3D_Physics_Test_Report_20260704.md](Docs/Box3D_Physics_Test_Report_20260704.md)

## Clone

This repository uses submodules for large third-party source trees:

```bash
git clone --recurse-submodules https://github.com/wumeiyao/unity_box3d_bechmark.git
cd unity_box3d_bechmark
```

If you cloned without submodules:

```bash
git submodule update --init --recursive
```

Submodules:

- `External/box3d` -> `https://github.com/erincatto/box3d.git`
- `External/PhysX` -> `https://github.com/NVIDIA-Omniverse/PhysX.git`
- `External/PhysX4` -> `https://github.com/NVIDIAGameWorks/PhysX.git`

## Unity Setup

Required:

- Unity `2022.3.34f1`
- macOS Standalone Build Support
- IL2CPP module
- Apple Silicon macOS for the included Box3D native plugin

Open the project root in Unity:

```text
unity_box3d_bechmark/
```

Important scenes:

- `Assets/Scenes/VisualPhysicsLab.unity`
- `Assets/Scenes/PlayerBenchmark.unity`
- `Assets/Scenes/SampleScene.unity`

## Visual Lab

Open:

```text
Assets/Scenes/VisualPhysicsLab.unity
```

The scene lets you:

- Select Box3D or Unity PhysX at runtime.
- Spawn cube piles with configurable counts.
- Pause, step, clear, and reset the simulation.
- Observe per-step timing, body count, awake count, contacts, and rolling averages.

## Unity Benchmark Results

CSV outputs are stored under:

```text
BenchmarkResults/
BenchmarkResults/PlayerBuild/
```

Standalone Player / IL2CPP aggregate result:

| Count | Winner | Box3D avg ms | Unity PhysX avg ms |
| ---: | --- | ---: | ---: |
| 500 | Box3D | 0.191819 | 0.334479 |
| 1000 | Unity PhysX | 0.791784 | 0.623804 |
| 2000 | Box3D avg, PhysX p95 | 1.198755 | 1.225484 |
| 5000 | Unity PhysX | 4.106737 | 3.523012 |
| 10000 | Unity PhysX | 8.829562 | 7.552166 |

## Build The Box3D Unity Plugin

The current macOS plugin is committed at:

```text
Assets/Plugins/Box3D/macOS/libbox3d_unity_v2.dylib
```

To rebuild it:

```bash
Native/Box3DUnityBridge/build_macos.sh
```

Bridge source:

```text
Native/Box3DUnityBridge/
```

## Build Standalone Player Benchmark

The project includes an editor build entry point:

```text
Assets/Editor/PlayerBenchmarkBuild.cs
```

Example:

```bash
PLAYER_BENCHMARK_BUILD_PATH="$PWD/Builds/PlayerBenchmark/macOS/TestBox3D_PlayerBenchmark.app" \
/Applications/Unity/Hub/Editor/2022.3.34f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -nographics \
  -projectPath "$PWD" \
  -executeMethod Box3DUnity.Editor.PlayerBenchmarkBuild.BuildMacOS \
  -logFile "$PWD/player_build.log"
```

Run:

```bash
arch -arm64 "$PWD/Builds/PlayerBenchmark/macOS/TestBox3D_PlayerBenchmark.app/Contents/MacOS/TestBox3D" \
  -batchmode -nographics \
  --benchmark-output-dir "$PWD/BenchmarkResults/PlayerBuild"
```

## Native PhysX Shootout

The native benchmark is outside Unity:

```text
Native/PhysicsShootout/
```

PhysX 4.1's macOS target is x86_64/SSE2, so the native shootout is built and run as x86_64 under Rosetta for a same-architecture comparison.

Build and run:

```bash
Native/PhysicsShootout/build_macos.sh
arch -x86_64 Native/Build/PhysicsShootout/macOS/physics_shootout
```

If modern Clang treats PhysX 4.1 warnings as errors, apply:

```bash
cd External/PhysX4
git apply ../../Native/PhysicsShootout/physx4_macos_clang.patch
```

## Notes

- `Library/`, `Temp/`, `Builds/`, `Logs/`, `Native/Build/`, generated IDE files, and local agent settings are ignored.
- Build products are intentionally not tracked.
- `BenchmarkResults/` and `Docs/` are tracked because they are part of the experiment record.
- Large third-party sources are represented as git submodules, not copied into this repository.
