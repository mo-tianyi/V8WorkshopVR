# D4 验证入口与 D01–D11 复测记录

- 分支：`feat/d-sequence`（工作区改动，尚未提交）
- 日期：2026-12-29
- 环境：Windows 11，Unity `2022.3.62f3c1`，Play 模式，Batchmode/`-nographics`，纯英文路径临时验证副本
- 代码：`Assets/Workshop/Flow/WorkshopFlow.cs`（D4 未改公开接口与运动逻辑）
- 测试场景：`Assets/Workshop/Tests/D/D_Flow.unity`

## 1. 验证入口

| 项目 | 内容 |
|---|---|
| 文件 | `Assets/Workshop/Tests/D/Editor/DFlowTestWindow.cs`（Editor 目录、`#if UNITY_EDITOR`） |
| 打开方式 | Unity 菜单 `Workshop D → D_Flow Test Window` |
| 生效条件 | 只在 Play 模式且当前活动场景名为 `D_Flow`，且活动场景中恰好有一个 `WorkshopFlow`；否则只显示提示，不查找/不调用/不绑定事件 |
| 调用按钮 | `Hood`、`Engine`、`Harness`、`Ignition1`、`Rail`、`Injector1`、`Reset`、`None（非法）` |
| 调用方式 | 每个按钮只调用公开的 `WorkshopFlow.TrySelect(TargetId)`，不访问私有进度、不跳关、不修改变换或 `Current` |
| 显示内容 | 最近一次输入与返回值；只读显示 `Step / Total`、`Id`、`Last`、`Busy`、`Done`，均读取公开 `Current` |
| 事件 | 绑定 `Changed` 仅触发 `Repaint()`；不逐帧写日志，不订阅 `Update` 或 `OnInspectorUpdate` |
| 解绑 | `OnDisable`、`OnDestroy`、退出 Play、切换场景或离开 D_Flow 时解绑 `Changed` |
| 关闭方式 | 直接关闭 `D_Flow 验证入口` 标签页，或退出 Play；关闭/退出后不保留事件订阅，最近一次调用显示重置为“尚未调用/—” |
| Android | 不挂到任何场景或 Prefab，不加入构建列表，不引用任何新包；Editor-only 脚本不会进入 Android Player |

说明：按钮的**真实鼠标点击和界面读屏**尚未由本轮自动化执行，窗口已在 Unity 2022.3.62f3c1 中随工程编译通过；下面的 D01–D11 结果是临时 Play 模式脚本直接调用同一组公开 `TrySelect` / `ResetAll` 并读取公开 `Current` 得到的。

## 2. 当前代码复测

D4 阶段在当前代码上重新运行：

- D2 串行动作回归：**220 项通过、0 项失败**（2026-12-29 13:30:20）
- D3 重置恢复回归：**201 项通过、0 项失败**（2026-12-29 13:30:47）
- Unity 编译无 errors/warnings；`DFlowTestWindow` 已包含在 `Assembly-CSharp-Editor` 编译中。

原始结果保存在临时验证副本：`D:\VR\logs\dflow_d2_results.txt`、`D:\VR\logs\dflow_d3_results.txt`（未提交）。

## 3. D01–D11 复测记录

| 编号 | 手册预期 | 本轮结果 | 实际证据 / 待测说明 |
|---|---|---|---|
| D01 | 新场景打开：1/3，Hood 唯一普通目标，Last=None | **通过** | Play 初始为 `Id=Hood / Step=1/3 / Total=3 / Last=None / Busy=false / Done=false`；仅 `Hit_Hood` 激活；Cue 为 `Cue_Hood`，Tint 指向 Hood |
| D02 | 初态直接点 Engine、None、Rail 全部 false，姿态、进度不变 | **通过** | 初态 `Rail`、`Engine`、`None`、未定义值均 `false`，无 `Changed` 事件，Current、姿态、命中区不变 |
| D03 | 同帧两次点 Hood：第一次 true，第二次 false，只转一次 | **通过** | 同帧第二次 Hood 返回 `false`，只产生一次 Busy、到位后共两次事件；只走一轮 0.8 s 纯旋转 |
| D04 | 按 Hood 后等完全打开：根位置不动，旋转到终点，下一步 Engine | **通过** | 0.8 s 单段纯旋转；期间位置保持 `(-0.68, 1.22, 2.08)`、采样角度在 0°–80° 之间增加；到位精确对齐 `End_Hood`，Current 变为 `Engine/2/3, Last=Hood` |
| D05 | 整机上升、横移、落座三阶段分别 Reset：均回初态，等原动作时长后无反弹 | **通过** | D3：Engine 约 0.25 s（抬升）、0.95 s（横移）、1.72 s（落座）分别 Reset；等待至 2.70/2.70/2.80 s（超过原 2.2 s）仍为 `Hood/1/3`，无迟到到位事件、无姿态反弹，仅 `Hit_Hood` 激活 |
| D06 | 整机到位后点 Harness：从台面抬起 → 托盘，当前名称一直正确 | **通过（占位场景）** | 2.2 s 整机到 `End_Engine` 后选 Harness；0.20 s 在抬升段、0.80 s 在去托盘段，期间 `Id=Harness/3/3`、`Last=Engine`、`Busy=true`、`Done=false`；1.1 s 后对齐 `End_Harness` 并发布完成。未验证真实模型观感 |
| D07 | 拆件到一半重置，再连重置两次：无残留，能再次开盖 | **部分通过；精确组合待测** | 已实际运行：Harness 去托盘途中 Reset 并等待超过 1.1 s 无残留/反弹；同帧连续 3 次 Reset（含 ResetAll 两次）无迟到事件；之后完整三轮均可再次开盖。**未作为单条序列**执行“Harness 中途 Reset 后立刻再连按两次 Reset”，精确组合留待测 |
| D08 | 完成后点旧件并再重置：普通输入拒绝，Reset 成功，第二轮不丢事件 | **通过** | D2：完成后 Harness、Engine、Rail、None 均拒绝且无事件；Reset 成功并发布一次事件。D3：Reset 后连续三轮完整重跑，每步均收到 Busy 与到位事件，无丢事件 |
| D09 | 改成六行全部完成：3/6 之后继续，6/6 才完成，Last=Injector1 | **通过** | 临时六行基础体夹具（同 `WorkshopFlow`）：前 5 行到位后 `Done=false`（依次到 Ignition1/4/6、Rail/5/6、Injector1/6/6），第 6 行 Injector1 到位才 `Id=None, Step=6/6, Last=Injector1, Done=true`；之后 Reset 回 `Hood/1/6` |
| D10 | 测试副本删 endPose 或重复 id：报具体错误，不越步、不崩溃 | **待测** | D4 本轮未在场景副本中注入坏配置；D1 阶段接口测试的旧结果不计入本轮复测。需要单独在测试副本运行 |
| D11 | 连跑三轮并比对变换：父级不变，局部姿态与初态相符，无累积漂移 | **通过** | D3：连续三轮完整 Hood → Engine → Harness，每轮 Reset 后父级、局部位置、局部旋转、局部缩放与初始一致；仅 `Hit_Hood` 激活，无累积漂移 |

## 4. 未测项 / 给 A 的说明

- **未覆盖的头显行为**：本入口和本轮脚本只验证流程状态、动作插值、事件与重置逻辑，不能代替 PICO 真机上的射线命中、手柄按键绑定、真实 XRI 回调重入、头显内可见性/可读性、空间位置和手部舒适度验证。这些需要 C 在共用 Neo3 上操作、E 检查引导，并由 A 在主场景接入后复测。
- **未接入的内容**：B 的真实 V8/线束模型与工位层级、C 的射线命中区、E 的引导界面、A 的主场景接线均未在 D_Flow 中接入；本入口不修改也不验证正式场景。
- **未实际执行**：D10 坏配置诊断；D07 的精确组合；手动窗口按钮的真实鼠标点击与界面读屏；D4 窗口在真实 XRI 回调中的表现；纯编辑模式 YAML 核对、帧时间性能与逐帧视觉观感。
- **建议本人提交范围**：`Assets/Workshop/Flow/WorkshopFlow.cs`、`Assets/Workshop/Tests/D/`（场景、生成器、验证窗口及 `.meta`）、`Docs/D/`。不提交临时验证脚本/结果、正式场景、B/C/E 目录或任何构建产物。
- 当前仅为工作区改动，未做 Git 提交、推送或 PR 操作。
