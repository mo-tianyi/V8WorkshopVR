# D3 重置中断恢复测试记录

- 分支：`feat/d-sequence`（工作区改动，未提交）
- 日期：2026-12-28
- 环境：Windows 11，Unity `2022.3.62f3c1`，Play 模式，Batchmode/`-nographics`，纯英文路径临时副本
- 场景：`Assets/Workshop/Tests/D/D_Flow.unity`（三行，仅基础体）
- 逻辑：`Assets/Workshop/Flow/WorkshopFlow.cs`（公开接口不变）
- 本轮实际结果：**201 项检查通过，0 项失败**

## 1. 本轮改动

`WorkshopFlow.ResetAll()` 在 `_round++`、`StopMoveRoutine()` 之后显式清掉 `_hitStateDirty`，丢弃上一轮排队但尚未在 `LateUpdate` 执行的命中根切换；随后才恢复初态并 `RequestHitRoots(0)`。

初态缓存仍然只在 `EnsureInitialized()` 中调用一次 `CacheInitialPoses()`：每个不同的 `movingRoot` 只保存一次原始父级、局部位置、局部旋转、局部缩放，并按层级深度排序，重置时父根先于子件恢复。`ResetAll()` 不重新缓存，`OnEnable()` 也只用旧缓存。

## 2. 实际运行结果

在真实 `D_Flow.unity` 的 Play 模式中，直接调用公开 `TrySelect` / `ResetAll` 并读取 `Current`，逐项运行以下用例：

| 用例 | 输入时机 | 实际结果 |
|---|---|---|
| Engine 抬升途中 Reset | 选 Hood 到位后选 Engine，约 0.25 s（第一段约 0.733 s 内）调用 `Reset` | 返回 `true`；立即恢复 `Hood / 1/3 / Last=None / Busy=false / Done=false`、Hood Cue/Tint、父级与局部姿态；事件为 Engine Busy + Reset；等到从 Engine 开始约 2.70 s（超过原 2.2 s）仍为初态，无迟到到位事件、无反弹，仅 `Hit_Hood` 激活 |
| Engine 横移途中 Reset | 同上，Engine 开始约 0.95 s（第二段内）调用 `Reset` | 重置前确认 Engine 位于 `Lift_Engine` 高度且横向位置在 `Lift_Engine` 与 `Above_Bench` 之间；Reset 后立即回初态；等到 2.70 s 无迟到事件、无反弹、姿态保持初始 |
| Engine 落座途中 Reset | 同上，Engine 开始约 1.72 s（第三段内）调用 `Reset` | 重置前确认 Engine 在下降、X/Z 已接近 `End_Engine`；Reset 后回初态；等到 2.80 s 无迟到事件、无反弹、姿态保持初始 |
| Harness 去托盘途中 Reset | 先让 Hood、Engine 都到位，再选 Harness；约 0.80 s（第二段内）调用 `Reset` | 重置前 `Busy=true`、`Id=Harness/3`、`Last=Engine`、`Done=false`，两排占位条已离开 `Lift_Harness` 正在进托盘；Reset 后立即回 `Hood/1/3`，HoodPivot、EngineRoot、Part_Harness 全部回到初始父级与局部姿态；等到 Harness 开始约 1.75 s（超过原 1.1 s）无迟到完成事件、无反弹，仅 `Hit_Hood` 激活 |
| arrival Changed 回调内 Reset | 给 `Changed` 临时挂处理器，在 Hood 到位发布 `Engine/2/3` 的回调中立即 `ResetAll()` | 发布顺序为 Hood Busy → Engine 到位 → Reset 初态；本帧末 `LateUpdate` 只激活 `Hit_Hood`，排队中的 `Hit_Engine` 激活被清除；等待到原动作之后状态保持初态且无额外事件 |
| Busy Changed 回调内 Reset | 在 Hood 的 `Busy=true` 通知回调中立即 `ResetAll()` | `TrySelect(Hood)` 仍返回 `true`，随后不启动 Hood 协程；事件为 Busy + Reset；等待超过 0.8 s 仍为初态，无迟到事件、无残留运动 |
| 同帧重复输入 | 同一帧依次 `TrySelect(Hood)`、`TrySelect(Hood)`、`TrySelect(Engine)`、`TrySelect(Rail)` | 只有第一次 Hood 返回 `true`，其余均 `false`；只发布一个 Busy 事件；状态保持 `Hood/1/3, Busy=true` |
| 连续重置 | Hood 旋转中（约 0.25 s），同一帧依次 `ResetAll()`、`ResetAll()`、`TrySelect(Reset)` | 三次重置都成功发布；事件为 1 次 Hood Busy + 3 次初态；状态回到 `Hood/1/3`，姿态、缩放恢复初始；等到超过 0.8 s 无迟到 Hood 到位事件、无反弹，仅 `Hit_Hood` 激活 |
| 运动中途禁用再启用 | Hood 旋转约 0.25 s 时 `flow.enabled=false` 再 `true` | `OnDisable` 取消协程，`OnEnable` 调用 `ResetAll` 发布初态；恢复的是最初缓存的姿态而非 0.25 s 时的中间姿态；等到超过 0.8 s 旧协程未到达，状态与姿态保持初始 |
| 完整三轮 | 重置后完整执行 Hood → Engine → Harness，每轮结束 `Reset`，连续三轮 | 每轮每次合法选择各发布 Busy + 到位两次事件；每轮依次到达 `Engine/2/3`、`Harness/3/3`、`Done=true/Step=3/3/Last=Harness`；各终点姿态精确匹配；每轮 Reset 后 `Hood/1/3`、Last=None、父级/局部位置/局部旋转/局部缩放与初始一致、无累积漂移，仅 `Hit_Hood` 激活 |

原始结果：`D:\VR\logs\dflow_d3_results.txt`（临时验证副本，未提交）。

## 3. 关于 A/B 主场景

本次只验证 `D_Flow.unity` 占位场景，没有访问或修改 A、B 的主场景、Prefab 或目录，也没有观察到来自 A/B 层级或引用的错误，因此没有需要上报的物体路径/字段。真实主场景接线后的同类问题留待 A 接入后复测。

## 4. 未测项（待测）

- 手动测试窗口按钮的真实鼠标点击；本次由脚本在 Play 模式调用同一公开入口。窗口已编译，但未人工点按。
- 真实 XRI 射线/手柄回调中的重入、`hitRoot` 关闭时机和 PICO 真机行为；本次仅用代码回调模拟 Changed 重入。
- B 的真实模型、E 的引导界面、A 的主场景接线引用。
- 重置或禁用时正在发生的动画视觉过渡细节、逐帧观感与性能。
- 手册 D07 的“Harness 拆到一半 Reset 后立刻再连按两次 Reset”这一精确组合没有作为单条序列执行；本次分别覆盖了 Harness 去托盘途中 Reset、同帧连续三次 Reset、以及之后完整的再次开盖/三轮。
- 测试场景在纯编辑模式的 YAML 逐项核对。
