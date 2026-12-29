# D 流程状态轨迹（D2 串行运动版）

- 分支：`feat/d-sequence`（工作区改动，尚未提交）
- 日期：2026-12-28
- 逻辑：`Assets/Workshop/Flow/WorkshopFlow.cs`（公开接口与 D1 相同）
- 占位场景：`Assets/Workshop/Tests/D/D_Flow.unity`（三行 `Hood → Engine → Harness`）

## 1. 入口和发布规则

`TrySelect(id)` 的顺序固定为：

1. 先处理 `Reset`：立即执行 `ResetAll()` 并返回 `true`，不受 `Busy`、`Done` 影响。
2. 配置无效时返回 `false`。
3. `Busy` 或 `Done` 时返回 `false`。
4. `id` 为 `None` 或不是当前目标时返回 `false`。
5. 合法选择：立即锁住重复输入，设置 `Busy=true`，但 `Id`、`Step`、`Last`、`Cue`、`Tint` 仍保持当前件；只把普通命中根的切换排到本帧 `LateUpdate`，启动本步唯一协程，返回 `true`。

`Changed` 只在以下时点发布：初始化完成、合法选择开始（Busy）、到位并切换下一步或完成、Reset。运动过程中的每一帧不发布。每次发布都先写 `Current`，再通知订阅者。

## 2. 运动规则

- 每一行按 `movingRoot → via[0] → … → via[n-1] → endPose` 串行运行；`via` 为空时只有一个 `endPose` 段。
- 整步 `seconds` 按段数均分；当前实现为 `seconds / (via.Length + 1)`。
- 每段开始时读取 `movingRoot` 真实的世界 position 和世界 rotation，对目标的世界姿态使用 `SmoothStep` 缓动、`Vector3.Lerp` 和 `Quaternion.Slerp`。
- 每段末尾直接 `SetPositionAndRotation` 精确对齐；不依赖反复 Lerp 逼近。
- 只改世界位置和旋转，保留原父级和原缩放。零位移、只有旋转的段也会按分配时长完整执行。
- 运动、到位和发布前都会比对轮次与取消状态；被 `Reset`、`OnDisable` 作废的旧协程不会写回 Current 或姿态。
- 只控制 `hitRoot` 的激活，不直接禁用 `movingRoot`；不读取键盘、手柄，不调用 C/E 脚本，不依赖 XR 或第三方插件。

占位场景的实际分段：

| 步骤 | seconds | 目标链 | 每段时长 | 说明 |
|---|---:|---|---:|---|
| Hood | 0.8 | `End_Hood` | 0.800 s | 1 段；纯旋转 80°，位置不变 |
| Engine | 2.2 | `Lift_Engine → Above_Bench → End_Engine` | 约 0.733 s × 3 | 抬升 → 横移 → 落座；`Part_Harness` 作为子件一起移动 |
| Harness | 1.1 | `Lift_Harness → End_Harness` | 0.550 s × 2 | 从台面抬起 → 落入 1 号托盘 |

## 3. 三行场景状态轨迹

`Total` 始终等于有效 `steps.Length`。下表是实际运行验证过的轨迹。

| 触发 | Id / Step / Total | Last | Busy / Done | 唯一可操作的普通目标 | Cue / Tint |
|---|---|---|---|---|---|
| 场景 Awake 初始化 | Hood / 1 / 3 | None | false / false | Hit_Hood | Cue_Hood / Hood 的 Renderer |
| 初态点 Engine、Rail、None、未定义 | 不变 | None | false / false | Hit_Hood | 不变；返回 false，无事件 |
| 同帧第二次点 Hood、Busy 中点别的普通目标 | 不变 | None | true / false | 无；本帧 LateUpdate 关闭 Hit_Hood | 仍为 Hood；返回 false，无事件 |
| 选 Hood：立即发布 Busy | Hood / 1 / 3 | None | true / false | 无（命中根延迟关闭） | Cue_Hood / Hood 的 Renderer |
| Hood 转动中（0.25 s、0.55 s 采样） | Hood / 1 / 3 | None | true / false | 无 | 仍为 Hood；无逐帧事件 |
| Hood 到位（0.8 s） | Engine / 2 / 3 | Hood | false / false | Hit_Engine（LateUpdate 激活） | Cue_Engine / Engine 的 Renderer |
| 选 Engine：立即发布 Busy | Engine / 2 / 3 | Hood | true / false | 无 | Cue_Engine / Engine 的 Renderer |
| Engine 抬升中（约 0.20 s 采样） | Engine / 2 / 3 | Hood | true / false | 无 | 仍为 Engine |
| Engine 横移中（约 1.00 s 采样） | Engine / 2 / 3 | Hood | true / false | 无 | 仍为 Engine |
| Engine 落座中（约 1.80 s 采样） | Engine / 2 / 3 | Hood | true / false | 无 | 仍为 Engine |
| Engine 到位（2.2 s） | Harness / 3 / 3 | Engine | false / false | Hit_Harness（LateUpdate 激活） | Cue_Harness / 两条线束条的 Renderer |
| 选 Harness：立即发布 Busy | Harness / 3 / 3 | Engine | true / false | 无 | Cue_Harness / 两条线束条 |
| Harness 抬起中（约 0.20 s 采样） | Harness / 3 / 3 | Engine | true / false | 无 | 仍为 Harness；Done 仍为 false |
| Harness 去托盘中（约 0.80 s 采样） | Harness / 3 / 3 | Engine | true / false | 无 | 仍为 Harness；当前名称和 Tint 保持到落位 |
| Harness 到位（1.1 s） | None / 3 / 3 | Harness | false / true | 无；全部普通命中根关闭 | Cue=null / Tint=[] |
| 完成后点 Harness、Engine、Rail、None | None / 3 / 3 | Harness | false / true | 无 | 不变；返回 false，无事件 |
| 任意时刻 `TrySelect(Reset)` 或 `ResetAll()` | Hood / 1 / 3 | None | false / false | Hit_Hood（当帧 LateUpdate 激活） | Cue_Hood / Hood 的 Renderer |
| Reset 后等待超过原动作时长 | Hood / 1 / 3 | None | false / false | Hit_Hood | 旧协程不落位、不发迟到事件、不反弹 |

### Reset 的额外约束（D3 继续专项验证）

- `ResetAll()` 先递增轮次、停止当前协程并清掉 `_hitStateDirty`（丢弃已排队但尚未在 `LateUpdate` 执行的命中根切换），再恢复初态；不重新缓存初态。
- 初态恢复顺序为父根先于子件（按层级深度排序），同时恢复父级、局部位置、局部旋转、局部缩放。
- 重置后 `_index=0`、`Busy=false`、`Done=false`、`Last=None`、`Cue`/`Tint` 回到第一行。
- `OnDisable` 也递增轮次并停止旧协程；再次启用时 `OnEnable` 调用 `ResetAll()`。

## 4. 六行扩展轨迹

已在临时 Play 模式夹具中用**同一个 `WorkshopFlow`、同一个公开 `TrySelect`** 实际验证；六行顺序为

`Hood → Engine → Harness → Ignition1 → Rail → Injector1`，`Total=6`。

| 到位后 | Id / Step / Total | Last | Busy / Done | 其它 |
|---|---|---|---|---|
| 初始 | Hood / 1 / 6 | None | false / false | 仅 Hood 的 hitRoot 激活 |
| 第 1 行到位 | Engine / 2 / 6 | Hood | false / false | 仅 Engine 的 hitRoot 激活 |
| 第 2 行到位 | Harness / 3 / 6 | Engine | false / false | 仅 Harness 的 hitRoot 激活 |
| 第 3 行到位 | Ignition1 / 4 / 6 | Harness | false / false | **不提前完成** |
| 第 4 行到位 | Rail / 5 / 6 | Ignition1 | false / false | **不提前完成** |
| 第 5 行到位 | Injector1 / 6 / 6 | Rail | false / false | 仅 Injector1 的 hitRoot 激活，仍不完成 |
| 第 6 行到位 | None / 6 / 6 | Injector1 | false / true | Cue=null、Tint=[]、所有普通 hitRoot 关闭 |

六行夹具还确认：每一步 Busy 期间 Id/Step/Last 保持当前行，且跳跃到下一步会被拒绝；完成后 Reset 回到 `Hood / 1 / 6 / Last=None`。

## 5. 本文件对应的实测

- Unity `2022.3.62f3c1` 编译通过；Play 模式检查 **220 项通过、0 项失败**。
- D3 重置专项在当前代码上另行实测 **201 项通过、0 项失败**，详见 [ResetRecoveryTests.md](ResetRecoveryTests.md)。D2 的 220 项结果来自 D3 显式清理前、同一串行运动实现。
- 测试夹具与结果保存在临时验证副本，不进入仓库。
- 未实际覆盖的场景在 `Docs/D/FlowTests.md` 的“未测项/待测”中逐条标注。
