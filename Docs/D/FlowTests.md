# D_Flow 占位测试记录（D2/D3/D4 版）

- 分支：`feat/d-sequence`（工作区改动，尚未提交）
- 日期：2026-12-28
- 验证环境：Windows 11，Unity `2022.3.62f3c1`，Play 模式，Batchmode/`-nographics`，纯英文路径临时副本
- 代码：`Assets/Workshop/Flow/WorkshopFlow.cs`（D1 公开接口保持不变）
- 场景：`Assets/Workshop/Tests/D/D_Flow.unity`，三行配置，仅使用 Unity 基础体，不接入 B 的真实模型、C 的射线、E 的界面或 PICO/XR
- 手动入口：`Assets/Workshop/Tests/D/Editor/DFlowTestWindow.cs`

D1 接口阶段曾完成 152 项接口级自测；D2 串行运动版在 D2 代码上实测 220 项通过；D3 重置专项在当前代码上再实测 201 项通过。以下区分 D2 与 D3 的实测范围，不把 D1 的瞬间到位结果当作当前实现的验证。

D4 验证入口（`DFlowTestWindow`）与最新 D01–D11 复测记录见 [D4_RetestRecord.md](D4_RetestRecord.md)。D4 阶段在当前代码上重新运行了 D2（220 项通过）和 D3（201 项通过）；窗口已随工程编译，真实鼠标点击仍待人工复测。

## 1. 实际运行结果（D2）

在真实 `D_Flow.unity` 中进入 Play 模式，按真实 `Time.deltaTime` 运行并用时间点采样，共 **220 项检查通过、0 项失败**。其中既有三行场景，也有一个临时六行基础体夹具（复用同一个 `WorkshopFlow` 与公开 `TrySelect`）。测试脚本和原始结果只在临时验证副本，不进入仓库。

| 验证项 | 实际结果 |
|---|---|
| 编译 | Unity `2022.3.62f3c1` 导入、编译成功，Play 模式正常结束 |
| 初态 | `Hood / Step=1 / Total=3 / Last=None / Busy=false / Done=false`；Cue 为 `Cue_Hood`，Tint 指向 Hood，只有 `Hit_Hood` 激活 |
| 越步与错误输入 | 初态 `Rail`、`Engine`、`None`、未定义值均返回 `false`；Busy 中 `Engine`、`Rail` 及同帧第二次 `Hood` 均拒绝；Hood 到位后 `Harness`（越步）、`Rail`、旧 `Hood`、`None` 均拒绝；完成后 `Harness`、`Engine`、`Rail`、`None` 均拒绝。拒绝均不产生事件，状态和姿态不变 |
| 同帧双击 Hood | 同一帧连续两次 `TrySelect(Hood)`：第一次 `true`，第二次 `false`；只发布一次 Busy，到位后共两次事件；只走了一轮 0.8 s，没有第二段运动 |
| Hood 纯旋转 | 0.80 s 单段；约 0.25 s、约 0.55 s 采样时均在 0°–80° 之间且角度持续增加，期间 `Busy=true`、`Id=Hood/1`、`Last=None`，无逐帧事件；0.8 s 后精确对齐 `End_Hood`（绕 X 轴 80°），前沿抬高，位置保持 `(-0.68, 1.22, 2.08)`，父级和缩放不变 |
| Engine 整机三段 | 2.20 s 分为 3 段、约 0.733 s/段；约 0.20 s 采样确实只在上升到 `Lift_Engine` 途中，约 1.00 s 采样在 `Lift_Engine` 高度横移，约 1.80 s 采样在从 `Above_Bench` 下降；三段中 `Busy=true`、`Id=Engine/2`、`Last=Hood`，无额外事件。到位后 `EngineRoot` 精确对齐 `End_Engine (0.70, 0.78, 1.48)`，`Part_Harness` 自动随整机到 `(0.70, 1.22, 1.48)` |
| Harness 两段 | 1.10 s 分为 2 段、0.55 s/段；约 0.20 s 采样确实在从台面抬起，约 0.80 s 采样已离开 `Lift_Harness`、正在进入 1 号托盘；运动期间 `Id/Step/Last` 保持 `Harness/3/3`、`Done=false`、名称和 Tint 不提前切换。1.1 s 后精确对齐 `End_Harness (1.95, 0.63, 1.20)`，发布 `Id=None, Last=Harness, Step=3/3, Busy=false, Done=true, Cue=null, Tint=[]` |
| 完成状态 | `Done=true` 后普通输入全部拒绝且无事件；只有 `Reset` 返回 `true`，发布一次事件并恢复 `Hood / 1/3 / Last=None / Busy=false / Done=false`、初始父级、局部姿态、缩放、Cue/Tint 和仅 `Hit_Hood` |
| Reset 打断（抽查） | 在 Hood 旋转中途 Reset、在 Engine 抬升中途 Reset：均立即回到 `Hood/1/3` 初态；等待超过原动作时长（Hood 0.8 s、Engine 2.2 s）后没有迟到到位事件、姿态不被旧协程拉走、仅 `Hit_Hood` 激活 |
| 六行夹具 | `Total=6`，顺序 `Hood → Engine → Harness → Ignition1 → Rail → Injector1`；每次跳跃到下一行均被拒绝；前 5 行到位后 `Done=false`，状态依次为 `Engine/2/6`、`Harness/3/6`、`Ignition1/4/6`、`Rail/5/6`、`Injector1/6/6`；第 6 行（Injector1）到位后才 `Id=None / Step=6/6 / Last=Injector1 / Done=true`，Cue=null、Tint=[]、普通命中根全部关闭；之后 Reset 回 `Hood/1/6` |
| 命中根切换 | 初始化后仅当前步 `hitRoot` 激活；合法选择开始后普通 `hitRoot` 在当帧 `LateUpdate` 关闭，运动期间全部普通命中根不可用；到位后只激活下一行命中根，完成后全关。未直接禁用 `movingRoot` |

六步夹具的每步 `seconds=0.12`，仅用于缩短验证时间；验证的是 `WorkshopFlow` 不硬编码三行、按 `steps.Length` 与 `via.Length` 运行。三行真实场景使用配置的 0.8 / 2.2 / 1.1 s。

## 1.1 D3 重置恢复实测（当前代码）

在 D2 基础上，D3 只补了 `ResetAll()` 清掉待执行命中切换的显式处理，公开接口与运动规则不变。当前代码在真实 `D_Flow.unity` 的 Play 模式实测 **201 项通过、0 项失败**，完整记录见 [ResetRecoveryTests.md](ResetRecoveryTests.md)。关键结果：

- Engine 抬升、横移、落座三个段中分别 Reset，等待超过原 2.2 s 后状态仍为 `Hood/1/3`、无迟到到位事件、无姿态反弹；Harness 去托盘途中 Reset 并等待超过 1.1 s 同样无反弹。
- 在 Hood 到位回调、Busy 回调中重入 Reset：状态回到初态；到位回调中 Reset 后本帧 `LateUpdate` 只激活 `Hit_Hood`，排队的 `Hit_Engine` 激活被清除；Busy 回调中 Reset 后 Hood 协程不启动。
- 同帧第二次 Hood、提前 Engine、Rail 均 `false`，只有一个 Busy 事件；同一帧连续 3 次 Reset 后等待原时长无迟到事件；Hood 旋转中途禁用再启用恢复的是最初缓存姿态，旧协程不再到达。
- 完整三轮：每轮三步均按配置时长到位，每步产生 Busy 与到位两次事件；每轮 Reset 后父级、局部位置/旋转/缩放与初态一致，仅 `Hit_Hood` 激活。
- 初态每个移动根只在有效装配初始化时缓存一次，ResetAll 不重新缓存。本次未发现 A/B 主场景层级或引用错误（只测占位场景，未修改他人目录）。

## 2. 手动测试入口

1. 用 Unity `2022.3.62f3c1` 打开工程，打开 [D_Flow.unity](<../../Assets/Workshop/Tests/D/D_Flow.unity>)，菜单 `Workshop D → D_Flow Test Window`。
2. 进入 Play 模式；优先确认活动场景名是 `D_Flow`，窗口只操作该场景的唯一 `WorkshopFlow`。
3. 可用按钮：`Hood`、`Engine`、`Harness`、`Rail（错误目标）`、`Reset`。
4. 窗口只读显示 `Id`、`Step / Total`、`Busy`、`Last`、`Done`、`Cue`、`Tint 数量`，并显示最近一次输入和 `TrySelect` 返回值。
5. 手动预期节奏：初态点 `Rail` 立即返回 `false`；点 `Hood` 后约 0.8 s 才变为 `Engine/2/3`；点 `Engine` 后约 2.2 s 才变为 `Harness/3/3`；点 `Harness` 后约 1.1 s 才 `Done`；运动期间点普通目标或快捷键不会越步，`Reset` 立即恢复初态。
6. 菜单 `Workshop D → Rebuild D_Flow Test Scene` 可按生成器重建占位场景（会覆盖该场景，先提示保存）。

D2 的 220 项与 D3 的 201 项结果均由临时 Play 模式脚本直接调用 `TrySelect` / `ResetAll` 获得；**没有实际用鼠标点击手动窗口按钮**。

## 3. 未测项（待测）

- **手动窗口按钮的真实鼠标点击**：窗口已参与编译，D2/D3 均通过同一公开入口调用验证，未人工点按。
- **真实 XRI/PICO 回调重入与射线行为**：只用代码挂接 `Changed` 模拟重入，没有头显或真实手柄回调。
- **B 的真实模型、C 的射线、E 的界面、A 的主场景接线**：按要求未接入；本轮没有访问 A/B 主场景，因此也没有发现或上报其层级/引用错误。
- **配置无效/六行错误配置诊断（D10）**：D2/D3 未在场景副本中注入坏配置；D1 阶段的结果不代表 D3 复测。
- **D07 的精确组合**：“Harness 拆到一半 Reset 后立刻再连按两次 Reset”没有作为一条序列执行；分别覆盖了 Harness 去托盘途中 Reset、同帧连续三次 Reset、以及之后完整再次开盖/三轮。
- **纯编辑模式 YAML、逐帧视觉观感、帧时间性能、真实箭头跟随**：未验证。

## 4. 手册 D01–D11 对照

| 编号 | 本次状态 | 说明 |
|---|---|---|
| D01 | 通过 | 新场景/Play 初态：`Hood/1/3`，仅 `Hit_Hood`，`Last=None` |
| D02 | 通过 | 初态 `Engine`、`None`、`Rail` 均 `false`，姿态与进度不变 |
| D03 | 通过 | 同帧两次点 Hood：第一次 `true`、第二次 `false`，只有一次 Busy，只走一轮 |
| D04 | 通过 | Hood 位置不动、绕 X 轴旋转到 80° 的 `End_Hood`，到位后才变 Engine；已有中间角度采样 |
| D05 | 通过 | D3：Engine 抬升、横移、落座三段分别 Reset，均立即回初态，等待超过原 2.2 s 无迟到事件、无反弹 |
| D06 | 通过（占位场景） | Engine 到位后点 Harness：从台面抬起 → 托盘，运动期间 Id 保持 Harness、Done=false，落位才完成 |
| D07 | 部分通过 | Hood、Engine 三段、Harness 去托盘途中 Reset，以及同帧连续重置均有实测；D07 字面的“Harness 中途 Reset 后立刻再连按两次 Reset”精确组合未作为单条序列执行 |
| D08 | 通过 | D2 完成后旧件/错误目标拒绝、Reset 成功发布一次事件；D3 Reset 后完整重跑三轮，每轮事件齐全 |
| D09 | 通过 | 临时六行夹具：前 5 行到位均不完成，第 6 行到位才 `Done=true`，`Last=Injector1` |
| D10 | 待测 | 本场景副本未注入缺失 endPose/重复 Id 等坏配置 |
| D11 | 通过 | D3 完整三轮：每轮三步均到达终点姿态，每轮 Reset 后父级/局部位置/旋转/缩放与初态一致，无累积漂移 |

状态轨迹的逐行表见 [FlowState.md](FlowState.md)；D3 重置恢复的完整实测见 [ResetRecoveryTests.md](ResetRecoveryTests.md)。
