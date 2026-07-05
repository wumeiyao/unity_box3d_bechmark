# Box3D / PhysX 测试报告

日期：2026-07-04  
Unity：`2022.3.34f1`  
Box3D：`External/box3d`，commit `1bec63c9ee9b8a5bb54900f201c872585ee23260`

## 结论摘要

这次测试要拆成两类结论看：

1. Unity 集成测试：回答“放进 Unity 之后，实际使用成本如何”。
2. Native 纯引擎测试：回答“完全排除 Unity 后，物理引擎本体谁更快”。

当前结果：

- Unity simulation-only 里，小规模 Box3D 明显快；到 `1000` 和 `10000` 时 Unity PhysX 有反超点。
- Unity Visual Lab 里，Box3D 一开始的瓶颈主要不是模拟本体，而是每个 body 一次 P/Invoke 和每帧大量 `Transform` 写入。
- 加入批量 transform 读取后，Box3D Visual Lab 在 `1000` cube 压力下重新领先 Unity PhysX。
- Native 纯引擎 shootout 里，Box3D 在 `500 / 1000 / 2000 / 5000 / 10000` 全档位领先 PhysX 4.1。
- 重装匹配的 macOS Standalone Support 后，Standalone Player / IL2CPP 已成功跑完；Player 下整体比 Editor 更快，但 PhysX 在 `1000 / 5000 / 10000` 仍反超 Box3D。

## 已落地内容

### Box3D Unity 原生插件

原生插件位置：

- `Assets/Plugins/Box3D/macOS/libbox3d_unity_v2.dylib`

构建脚本：

```bash
Native/Box3DUnityBridge/build_macos.sh
```

桥接层：

- `Native/Box3DUnityBridge/box3d_unity_bridge.h`
- `Native/Box3DUnityBridge/box3d_unity_bridge.c`

Unity C# 绑定：

- `Assets/Scripts/Box3D/Runtime/Box3DNative.cs`

当前插件已经支持：

- 创建 / 销毁 Box3D world
- 创建 box body
- step simulation
- 查询 body/contact/awake 计数
- 单体读取 transform：`b3u_get_body_transform`
- 批量读取 transform：`b3u_get_body_transforms`

### Unity 场景

烟测场景：

- `Assets/Scenes/SampleScene.unity`

可视化测试场景：

- `Assets/Scenes/VisualPhysicsLab.unity`

Standalone 数据测试场景：

- `Assets/Scenes/PlayerBenchmark.unity`
- `Assets/Scripts/Box3D/Runtime/PlayerBenchmarkRunner.cs`
- `Assets/Editor/PlayerBenchmarkBuild.cs`

Visual Lab 支持：

- 启动时选择 `Box3D` 或 `Unity PhysX`
- 控制生成数量、列数、高度、间距、Box3D substeps
- `Spawn` / `+100` / `+500` / `+1000`
- `Pause` / `Step` / `Clear` / `Reset Engine`
- 屏幕显示 engine、cube count、awake count、contacts、step、last ms、rolling avg ms
- ground 已扩大到 `1000 x 2 x 1000`

PlayerBenchmark 支持：

- 启动后自动跑 `500 / 1000 / 2000 / 5000 / 10000`
- 每档 `3` 次重复
- 每次 `300` measured steps
- 自动写出 raw / aggregate CSV
- 支持命令行参数：`--benchmark-output-dir <dir>`

## Unity 内 Simulation-only 测试

这组测试不渲染，不做 Visual Lab UI，不做 mesh/renderer 可视化同步。PhysX 后端使用独立 `PhysicsScene`，创建 collider-only GameObject；Box3D 后端直接走 native bridge。

### 第一批基准

结果文件：

- `BenchmarkResults/QuickCubeSettle_20260704_081246.csv`
- `BenchmarkResults/DenseCubeSettle500_20260704_081246.csv`

| Scenario | Backend | Dynamic bodies | Steps | Avg ms/step | P95 ms/step | End awake |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| QuickCubeSettle | Box3D | 100 | 240 | 0.014268 | 0.059800 | 0 |
| QuickCubeSettle | Unity PhysX | 100 | 240 | 0.086838 | 0.115200 | 0 |
| DenseCubeSettle500 | Box3D | 500 | 300 | 0.202978 | 0.536000 | 0 |
| DenseCubeSettle500 | Unity PhysX | 500 | 300 | 0.411589 | 0.564700 | 498 |

观察：

- `100` 和 `500` 规模下，Box3D 平均 step time 更低。
- `QuickCubeSettle` 后期 body 已睡眠，不能代表持续活跃压力。
- `DenseCubeSettle500` 更接近碰撞压力场景，Box3D 仍领先。

### 批量规模测试：500 / 1000 / 2000 / 5000 / 10000

条件：

- Unity Editor on macOS
- 纯数据模拟
- `300` measured steps
- 重复 `3` 次
- 固定 timestep：`1/60`
- Box3D substeps：`4`
- Box3D worker count：`1`

结果文件：

- `BenchmarkResults/BatchScaleAggregate3x_20260704_100845.csv`
- `BenchmarkResults/BatchScale10000Aggregate3x_20260704_101637.csv`

| Dynamic cubes | Faster backend | Box3D avg mean ms | Unity PhysX avg mean ms | Box3D p95 mean ms | Unity PhysX p95 mean ms |
| ---: | --- | ---: | ---: | ---: | ---: |
| 500 | Box3D | 0.257518 | 0.416094 | 0.638500 | 0.569133 |
| 1000 | Unity PhysX | 0.995482 | 0.786180 | 1.332833 | 1.089233 |
| 2000 | Box3D avg 小胜 / PhysX p95 小胜 | 1.461498 | 1.555211 | 2.419300 | 2.265400 |
| 5000 | 基本打平 / Box3D p95 更好 | 5.013057 | 4.999456 | 6.838367 | 8.047700 |
| 10000 | Unity PhysX | 9.504995 | 8.253853 | 13.431167 | 12.338233 |

观察：

- 在 Unity simulation-only 口径下，Box3D 并不是全档位碾压。
- `500` 时 Box3D 明显快。
- `1000` 和 `10000` 时 Unity PhysX 反超。
- `2000` 和 `5000` 接近，二者胜负取决于看 avg 还是 p95。
- 这组结果仍包含 Unity PhysX 的 GameObject/collider/Rigidbody 数据结构成本，但不包含渲染和 UI。

## Unity Visual Lab 测试

Visual Lab 是实际观察和交互测试用的场景。它测到的不只是物理引擎 step，还包括：

- Box3D body transform 读回
- C# 数组处理
- Unity `Transform.SetPositionAndRotation`
- MeshRenderer 可视化对象存在成本
- UI 更新
- PhysX Rigidbody/Collider 与 Unity Transform 的内部同步

因此 Visual Lab 结果更接近“集成进 Unity 之后的真实使用体验”，但不适合单独代表物理引擎本体性能。

### 早期 Visual Lab 问题

早期 Box3D visual sync 是每个 cube 每帧调用一次 native：

```text
for each body:
    b3u_get_body_transform(body)
    Transform.SetPositionAndRotation(...)
```

这会导致：

- `N` 个 cube 每帧产生 `N` 次 P/Invoke
- 大量跨 native / managed 边界调用
- 大量 Unity Transform 写入

当 GameObject 数量变多时，用户观察到 macOS 上 PhysX 会反超 Box3D。这个现象的主要嫌疑不是 Box3D solver 本体，而是 Unity 集成层的读写和同步成本。

### 批量 Transform 读取优化

新增 native API：

```c
b3u_get_body_transforms(uint64_t* bodyHandles, int bodyCount, float* transforms, int floatStride)
```

返回格式：

```text
px, py, pz, rx, ry, rz, rw
```

C# 侧改动：

- `Box3DNative.LibraryName` 切到 `box3d_unity_v2`
- 新增 `Box3DNative.GetBodyTransforms`
- `PhysicsVisualLabController.SyncBox3DVisuals` 从每 body 一次 P/Invoke 改为每帧一次批量读取
- 保留每个 visual 的 `Transform.SetPositionAndRotation`，因为 Unity 可视化仍然需要写 Transform

相关文件：

- `Native/Box3DUnityBridge/box3d_unity_bridge.h`
- `Native/Box3DUnityBridge/box3d_unity_bridge.c`
- `Assets/Scripts/Box3D/Runtime/Box3DNative.cs`
- `Assets/Scripts/Box3D/Runtime/PhysicsVisualLabController.cs`

### 批量读取优化后的 Visual Lab 对比

条件：

- Unity Editor on macOS
- Visual Lab
- `1000` cube
- columns：`20`
- Box3D substeps：`4`
- ground：`1000 x 2 x 1000`

| Backend | Dynamic cubes | Sample point | Last step ms | Rolling step ms | Awake | Notes |
| --- | ---: | --- | ---: | ---: | ---: | --- |
| Box3D | 1000 | 3s after spawn | 0.529 | 0.400 | n/a | simulation + batched transform read + Transform write |
| Unity PhysX | 1000 | 3s after spawn | 7.522 | 7.138 | n/a | `Physics.Simulate` in Script mode |
| Unity PhysX | 1000 | 8s after spawn | 7.918 | 7.484 | 3 | most bodies sleeping |
| Box3D | 1000 | 8s after spawn | 0.556 | 0.467 | 0 | 3419 contacts reported |

观察：

- 批量 transform 读取后，Box3D 在 Visual Lab 的 `1000` cube 测试里重新明显领先。
- 这说明早期 Visual Lab 中 Box3D 的主要热区之一确实是 per-body P/Invoke。
- 但优化没有消除 Unity `Transform` 写入成本；如果继续拉高可视化数量，下一步应该做 visual object pooling 和更低频/分批写 Transform。

## Native 纯引擎 Shootout

这组测试完全不经过 Unity：

- 无 Unity runtime
- 无 GameObject
- 无 Rigidbody/Collider
- 无 Renderer
- 无 UI
- 无 P/Invoke
- 无 Transform sync

目的：只比较物理引擎本体。

### PhysX 版本说明

拉取了两份 PhysX：

- `External/PhysX`：NVIDIA Omniverse PhysX 5，当前 public preset 主要面向 Linux/Windows，macOS 需要后续单独适配。
- `External/PhysX4`：NVIDIA GameWorks PhysX 4.1，有官方 `mac64` preset。

本次 native shootout 使用 PhysX 4.1。由于 PhysX 4.1 官方 mac target 是 `x86_64/SSE2`，因此整个 shootout 都编译并运行成 `x86_64`，通过 Rosetta 执行，保证 Box3D 和 PhysX4 是同架构对比。

构建与运行：

```bash
Native/PhysicsShootout/build_macos.sh
arch -x86_64 Native/Build/PhysicsShootout/macOS/physics_shootout
```

结果文件：

- `BenchmarkResults/NativePhysicsShootout/NativePhysicsShootoutRaw3x_20260704_103808.csv`
- `BenchmarkResults/NativePhysicsShootout/NativePhysicsShootoutAggregate3x_20260704_103808.csv`

### Native aggregate result

条件：

- native command-line
- `300` measured steps
- 重复 `3` 次
- dense cube settle
- Box3D direct C API
- PhysX 4.1 static lib

| Dynamic cubes | Faster backend | Box3D avg mean ms | PhysX4 avg mean ms | Box3D p95 mean ms | PhysX4 p95 mean ms |
| ---: | --- | ---: | ---: | ---: | ---: |
| 500 | Box3D | 0.278907 | 0.471887 | 0.672722 | 0.820806 |
| 1000 | Box3D | 1.085694 | 1.206716 | 1.465458 | 1.660416 |
| 2000 | Box3D | 1.672518 | 2.129540 | 2.802069 | 3.729639 |
| 5000 | Box3D | 5.844403 | 10.306237 | 8.007888 | 15.127472 |
| 10000 | Box3D | 12.680199 | 18.130017 | 18.053097 | 30.579653 |

观察：

- 在 native 纯引擎口径下，Box3D 全档位领先 PhysX4。
- `5000` 和 `10000` 时 Box3D 优势更明显。
- 这和 Unity 内的结果不同，说明 Unity 集成层、PhysX 版本、架构、调度方式都会显著改变最终表现。

## 总体解释

### 为什么 Unity 里 PhysX 有时会反超？

Unity 里的 PhysX 不是“裸 PhysX benchmark”。它包含 Unity 对 PhysX 的深度集成：

- Rigidbody / Collider 生命周期和内部数据结构
- Transform 同步
- local PhysicsScene
- Unity 调度和睡眠策略
- Editor runtime overhead

而 Box3D 作为外部插件进入 Unity 时，需要自己处理：

- native bridge
- P/Invoke
- body handle 管理
- Transform 数据读回
- visual GameObject 写入

早期 per-body P/Invoke 会让 Box3D 在 GameObject 数量变多时吃亏。批量 transform 读取后，这块成本明显下降。

### 为什么 native 里 Box3D 全档位赢？

native shootout 排除了 Unity 集成成本，Box3D 直接以 C API 运行，PhysX4 以静态库运行。这个口径下测到的是更纯的 solver/broadphase/contact pipeline 成本。

但要注意：

- native 用的是 PhysX 4.1，不是 PhysX 5。
- 运行架构是 x86_64/Rosetta，不是 arm64 原生。
- 当前 scenario 是 dense cube settle，不覆盖 joints、CCD、mesh、raycast、vehicle、articulation 等 PhysX 强项。

## Standalone Player / IL2CPP 测试

目的：回答“打包后 C# / Editor 开销是否能被抹平，从而改变 Box3D vs Unity PhysX 的表现”。

已完成：

- 创建专用场景：`Assets/Scenes/PlayerBenchmark.unity`
- 创建自动运行脚本：`Assets/Scripts/Box3D/Runtime/PlayerBenchmarkRunner.cs`
- 创建命令行构建入口：`Assets/Editor/PlayerBenchmarkBuild.cs`
- 构建目标：macOS Standalone / IL2CPP / Release
- Box3D 插件：`libbox3d_unity_v2.dylib`，arm64

构建方式：

```bash
PLAYER_BENCHMARK_BUILD_PATH=/Users/wumeiyao/TestBox3D_PlayerBuildWork_20260704_2/Builds/PlayerBenchmark/macOS/TestBox3D_PlayerBenchmark.app \
/Applications/Unity/Hub/Editor/2022.3.34f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -nographics \
  -projectPath /Users/wumeiyao/TestBox3D_PlayerBuildWork_20260704_2 \
  -executeMethod Box3DUnity.Editor.PlayerBenchmarkBuild.BuildMacOS \
  -logFile /Users/wumeiyao/TestBox3D_PlayerBuildWork_20260704_2/player_build.log
```

Player 启动命令：

```bash
arch -arm64 /Users/wumeiyao/TestBox3D_PlayerBuildWork_20260704_2/Builds/PlayerBenchmark/macOS/TestBox3D_PlayerBenchmark.app/Contents/MacOS/TestBox3D \
  -batchmode -nographics \
  --benchmark-output-dir /Users/wumeiyao/TestBox3D/BenchmarkResults/PlayerBuild
```

结果文件：

- `BenchmarkResults/PlayerBuild/PlayerBatchScaleRaw3x_20260704_151737.csv`
- `BenchmarkResults/PlayerBuild/PlayerBatchScaleAggregate3x_20260704_151737.csv`

### Player aggregate result

条件：

- macOS Standalone Player
- IL2CPP
- `-batchmode -nographics`
- `arch -arm64`
- `300` measured steps
- 重复 `3` 次
- Box3D substeps：`4`
- Box3D worker count：`1`

| Dynamic cubes | Faster backend | Box3D avg mean ms | Unity PhysX avg mean ms | Box3D p95 mean ms | Unity PhysX p95 mean ms |
| ---: | --- | ---: | ---: | ---: | ---: |
| 500 | Box3D | 0.191819 | 0.334479 | 0.463267 | 0.456900 |
| 1000 | Unity PhysX | 0.791784 | 0.623804 | 1.074467 | 0.866000 |
| 2000 | Box3D avg 小胜 / PhysX p95 小胜 | 1.198755 | 1.225484 | 2.037800 | 1.731333 |
| 5000 | Unity PhysX | 4.106737 | 3.523012 | 5.631900 | 5.239067 |
| 10000 | Unity PhysX | 8.829562 | 7.552166 | 12.233633 | 11.095467 |

观察：

- Player / IL2CPP 下两边都比 Editor 更快。
- 打包后 C# / Editor 开销确实降低，但没有完全抹平 Unity 集成层差异。
- Box3D 在 `500` 明显领先，`2000` 平均值小胜。
- Unity PhysX 在 `1000 / 5000 / 10000` 仍然更快，且 p95 也更低。
- 这说明大规模 Unity 集成口径下，Unity 内建 PhysX 的调度、睡眠、数据结构和 transform/physics scene 集成仍有优势。

### Player 阻塞修复记录

之前失败原因：

```text
Invalid serialized file version.
Expected version: 2022.3.34f1c1.
Actual version: 2022.3.34f1.
Failed to initialize engine
```

修复：

- 重装 Unity `2022.3.34f1` / macOS Standalone Support。
- 重装后 Editor 与 `MacStandaloneSupport` 都为 `2022.3.34f1 (4886f5360533)`。
- Player 启动成功并产出 CSV。

## 当前最可靠结论

1. 如果目标是“在 Unity 里做可视化/交互压力测试”，必须把物理 step 和 Unity 集成成本分开看。
2. Box3D 的 Unity 集成层经过批量 transform 读取优化后，Visual Lab 的 `1000` cube 表现明显改善。
3. Unity simulation-only 的规模测试显示：Box3D 小规模强，Unity PhysX 在部分中大规模上会反超或打平。
4. Native 纯引擎测试显示：在当前 dense cube settle 场景、PhysX4、x86_64/Rosetta 条件下，Box3D 全档位领先。
5. Standalone Player / IL2CPP 显示：打包后整体耗时下降，但 Unity PhysX 在 `1000 / 5000 / 10000` 仍领先。
6. 最终工程决策不能只看单一表格，应至少区分：
   - Unity 集成性能
   - native 纯引擎性能
   - 可视化同步成本
   - 持续活跃 vs 睡眠后场景
   - Editor vs standalone release build

## 建议下一步

1. 在 Unity 里加入 visual object pooling，避免高数量测试混入 `Instantiate/Destroy` 成本。
2. 加 sustained-awake 场景：周期性扰动 body，避免全部睡眠后数据失真。
3. 增加 Transform 写入关闭/分批写入模式，把 solver 成本与可视化同步成本进一步拆开。
4. 在 Linux 上跑 PhysX 5 native shootout，获得 PhysX5 vs Box3D 的纯 native 对比。
5. 增加 raycast/query batch、joints、CCD、mesh/heightfield 场景，让 benchmark 不只覆盖 cube pile。
