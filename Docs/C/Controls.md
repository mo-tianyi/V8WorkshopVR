# C 交互控制记录

本文件记录 C 负责的右手选择按键、测试用例、实际计数和异常。C1 阶段只做到「一个可点方块 + 一次侧握按下只让计数加一并切换颜色」，真机列目前是待办，不把编辑器结果填成头显通过。

## 1. 环境与执行记录

| 项目 | 记录 |
|---|---|
| 工程/分支 | `V8WorkshopVR`，`feat/c-ray`（基线 `main` `365b2a7`） |
| Unity | `2022.3.62f3c1`，3D Built-In |
| 包 | Input System `1.14.0`、XR Interaction Toolkit `2.6.4`、XR Plug-in Management `4.4.0` |
| 输入资源 | 仓库 `Assets/Samples/XR Interaction Toolkit/2.6.4/Starter Assets/XRI Default Input Actions.inputactions` |
| 测试场景 | `Assets/Workshop/Tests/C/C_Ray.unity` |
| 测试包号 | 无（C1 未构建 APK，待 A） |
| 设备 | 无（本机未连接 Neo3，未做头显测试） |
| 执行人 | C（本机 Agent 自动验证；真机由 C 本人戴机） |
| 最近实际结果 | 编辑器自检 110/110 通过；独立验证工程 PlayMode 6/6 通过；真机全部未执行 |

## 2. 按键表（待真机确认）

| 动作 | 输入动作资源中的绑定路径 | 预期手感 | 用途/状态 |
|---|---|---|---|
| Select | `<XRController>{RightHand}/{GripButton}`（另有 MetaAimHand 绑定） | 右手中指侧握键 | 开盖、移机、拆件、重置的唯一确认；资源引用已核对，真机按键值待测 |
| Select Value | `<XRController>{RightHand}/{Grip}`（另有 MetaAimHand 绑定） | 侧握模拟量 | 随 Select 配套；资源引用已核对，真机值待测 |
| Activate / UI Press | `<XRController>{RightHand}/{TriggerButton}` | 食指扳机 | 本阶段不用；未注册 UI Press 流程入口 |

说明：Starter Assets 的默认动作资源同时包含 MetaAimHand 绑定，那是裸手追踪路径；本项目首演用右手控制器，裸手和凝视选择都不启用。

## 3. C1 用例、期望计数与实际结果

每次用例都从 `C_Ray` 重新进入（Count=0，初始蓝色）。颜色：偶数（含 0）蓝 `(0.10,0.42,0.90,1)`，奇数橙 `(0.95,0.55,0.10,1)`。

| # | 用例 | 实际动作 | 期望 Count | 期望颜色 | 编辑器/PlayMode 实际结果 | Neo3 真机结果 |
|---|---|---|---|---|---|---|
| 1 | 初始/仅瞄准 | 进入场景，右手射线指向方块但不按侧握 | 0 | 蓝 | 通过：PlayMode 中右手 Ray 自动物理悬停命中 TestCube，仍为 0 且不变色 | 未执行 |
| 2 | 五次独立点击 | 对准方块，按下→松开，重复 5 次 | 1,2,3,4,5 | 蓝→橙→蓝→橙→蓝→橙 | 通过（`XRInteractionManager.SelectEnter/SelectExit` 事件，5 次后 Count=5） | 未执行 |
| 3 | 按住三秒 | 对准后按下并保持 3 秒以上，再松开 | 1（松开后仍 1） | 橙 | 通过：`WaitForSeconds(3)` 后仍为 Count=1，无重复 | 未执行 |
| 4 | 按住移入 | 在空处先按住，保持按住移到方块上，再松开 | 0；松开后重新瞄准再按才 +1 | 保持蓝 | 未用真实按键做输入时序；已核对 `Select Action Trigger = State Change`（资源层校验） | 未执行（真机重点） |
| 5 | 松开再按 | 对准按下→松开→再按下 | 1 → 1 → 2 | 橙 → 橙 → 蓝 | 通过（SelectEnter → SelectExit → SelectEnter） | 未执行 |
| 6 | 空处点击 | 指向没有 WorkshopHit Collider 的空间按下 | 不增加 | 不变 | 未用真实输入执行；射线 Raycast Mask=256、场景仅一个 WorkshopHit Collider | 未执行 |
| 7 | 错误目标/中间空隙 | 指向其它物体或非命中层 | 不增加 | 不变 | C1 只有一个可点方块；错误目标/双盒属于 C3 设计范围 | 未执行 |
| 8 | 禁用再启用 | 选择一次后禁用 Hit_Probe 再启用，再次选择 | 保留 1；下一次只加一 | 保留上次颜色 | 通过（`DisableEnable_DoesNotDuplicateListener`，无重复监听） | 未执行（C2 接入 D 的命中区启停后再测） |
| 9 | 长按防连发 | 按住 3 秒，不松开 | 1 | 橙 | 同用例 3，通过 | 未执行 |

连续执行用例 2→3→5 的累计计数：五次点击后 5；静止按住三秒仍 5；松开仍 5；松开再按后 6。

## 4. 真机上机步骤（待 A 发可安装测试包）

1. A 用 `C_Ray.unity` 构建独立测试包，记录 APK 文件名、提交号、包名、签名来源；确认 PICO Loader/启动和 PXR_Manager 需求。当前 `PF_Rig` 未加 `PXR_Manager`，`XROrigin` 追踪原点保持 Starter Assets 默认，由 A/C 真机确认是否改 Floor。
2. C 戴 Neo3 独立站立，确认画面里能认出地面、方块和 `Count: 0` 标签，右手转动能改变射线方向。
3. 依次执行上表 1–9，记录每步 Count、颜色、是否出现重复/丢事件，以及抬手、转动、靠近/远离后的表现。
4. 把包号、设备系统版本、执行人、日期和每条实际结果填回上表；有异常时记录第一条 Console/Logcat 错误和当时动作。

## 5. 异常与备注

- 本机编辑器/PlayMode：无未处理异常；自检和 6 项行为测试全通过。
- 独立验证工程最初一条自写 Hover 用例因为方块已被真实右手 Ray 自动悬停，测试脚本又手动发一次 `HoverEnter`，触发 XRI 的“重复悬停”断言；改成直接验证自动悬停后 10 帧无计数，随即通过。这不是交付场景问题；交付的 `SelectCounterProbe` 只监听 `selectEntered`，没有监听 Hover。
- 真机异常：暂无（尚未执行）。
- 尚未验证不等于通过；C1 可交付的结论仅为“资源、Inspector 配置与编辑器事件逻辑已通过，真机侧握键与 APK 待测”。

## 6. C2 / C3 补充结果

- C2（`WorkshopTarget`、`PF_Hit`、`C_Flow`）：真实仓库自检 67/67；独立验证工程 PlayMode 6/6 通过（普通 Hood 前进、错误 Guard 目标被拒绝、Busy 拒绝、Busy 中重置、禁用再启用三次无重复监听、完成→重置→第二轮）。**真机侧握键和多帧 Busy 时序待测**；D 的 `feat/d-sequence` PR #11 仍 Open，合入后按 [C2.md](C2.md) 第 6.4 节复测。
- C3（`C_Harness`、线束双盒）：真实仓库自检 53/53；独立验证工程 PlayMode 5/5 通过（近排/远排各自被物理射线命中、中缝 0 命中、完成后禁用命中根、重置后第二轮）。**真机“按住转向”、遮挡、丢失追踪待测**；`#192/#0/#57` 的完整版建议与 B 需拆分项见 [C3.md](C3.md) 第 6 节。
- 当前真机待测动作（待 A 用 C 的测试场景构建测试包）：C1 五次点击/长按/按住移入/松开再按；C2 选中 Hood、Reset 始终可点、忙碌拒绝；C3 近排、远排、中缝、按住转向、步骤结束再点、重置后第二轮。每条实际计数/结果填回上表或对应专项文档，未执行前保持“待测”。
