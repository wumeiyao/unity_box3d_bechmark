# Native Physics Shootout

Command-line benchmark comparing Box3D and NVIDIA PhysX without Unity, rendering,
P/Invoke, GameObjects, or Transform sync.

On macOS arm64, PhysX 4.1's official mac target is x86_64/SSE2. The build script
therefore builds and runs the whole shootout as x86_64 under Rosetta so both
engines use the same architecture.

## Build And Run

```bash
Native/PhysicsShootout/build_macos.sh
Native/Build/PhysicsShootout/macOS/physics_shootout
```

Outputs are written to:

```text
BenchmarkResults/NativePhysicsShootout/
```

