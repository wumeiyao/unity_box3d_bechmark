# Box3D Unity Bridge

This folder contains the small C bridge used to expose Box3D to Unity through P/Invoke.

The bridge is intentionally narrow. Unity-facing code should call the `b3u_*` functions instead of binding directly to the full Box3D API.

## Build

```bash
Native/Box3DUnityBridge/build_macos.sh
```

The script compiles Box3D and the bridge into:

```text
Assets/Plugins/Box3D/macOS/libbox3d_unity_v2.dylib
```

It also builds and runs a command-line smoke test under:

```text
Native/Build/Box3DUnityBridge/macOS/box3d_unity_smoke
```

Set `ARCHS` to override the target architecture list:

```bash
ARCHS="arm64 x86_64" Native/Box3DUnityBridge/build_macos.sh
```
