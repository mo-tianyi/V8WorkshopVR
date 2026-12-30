# E2 状态到文案可复核对照表

> **当前验证状态（2026-12-30，Unity 2022.3.62f3c1，批处理 Editor Play）**：
> - 预览九状态实际运行通过：`EGuidePreviewPlayTest.Run` → `RESULT=PASS`（见 `Docs/E/E_TestEvidence.md`）；
> - 真实 `WorkshopFlow`（合成三步）实际运行通过：`E3HighlightTest.Run` → `RESULT=PASS`，含 Busy、Last 短反馈、Done、Reset、禁用/再启用；
> - **尚未验证**：A 主场景真实绑定、D 的 Total=0 无效配置、APK 构建/安装、PICO Neo3 头显读字与佩戴。下表与 §六为设计与实现对照，未标「已过」的仍视为待测。

> 对照 D 手册 §2.1 状态轨迹。三步版 Total=3，六步版 Total=6。
> 每个 GuideState 组合对应唯一的 StepText / TitleText / HintText / Marker / ResetSign 外观。
> 「Last 反馈」列标注了 HintText 短暂覆盖后 2.5 秒自动恢复的值。

---

## 一、三步版（Total = 3）

| # | 触发事件 | GuideState | StepText | TitleText | HintText | Marker | 说明 |
|---|---|---|---|---|---|---|---|
| 0 | 场景启动，steps 尚未配置 | `Total=0` | (空) | 正在准备 | 请等待流程就绪 | 隐藏 | 不显示 0/0 |
| 1 | 场景准备好 | `Id=Hood, Step=1, Total=3, Last=None, Busy=false, Done=false` | 1/3 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 | 显示在 Cue_Hood 上方 | 等待选择 |
| 2 | 选中 Hood，盖子正在转动 | `Id=Hood, Step=1, Total=3, Last=None, Busy=true, Done=false` | 1/3 | 正在打开引擎盖 | 请等待零件放稳 | 隐藏 | Busy |
| 3 | 车盖完全打开 | `Id=Engine, Step=2, Total=3, Last=Hood, Busy=false, Done=false` | 2/3 | 取出 V8 发动机总成 | **引擎盖已打开**（2.5s）→ 瞄准发动机，按右手侧握键 | 显示在 Cue_Engine 上方 | Last 反馈 |
| 4 | 选中 Engine，整机移动中 | `Id=Engine, Step=2, Total=3, Last=Hood, Busy=true, Done=false` | 2/3 | 发动机正移向工作台 | 请等待零件放稳 | 隐藏 | Busy |
| 5 | 整机落稳 | `Id=Harness, Step=3, Total=3, Last=Engine, Busy=false, Done=false` | 3/3 | 拆下点火线束总成 | **发动机已落在工作台**（2.5s）→ 看向工作台，瞄准靠近你的线束 | 显示在 Cue_Harness 上方 | Last 反馈 |
| 6 | 选中 Harness，线束移动中 | `Id=Harness, Step=3, Total=3, Last=Engine, Busy=true, Done=false` | 3/3 | 正在拆下点火线束总成 | 请等待零件放稳 | 隐藏 | Busy |
| 7 | 线束到 1 号格 | `Id=None, Step=3, Total=3, Last=Harness, Busy=false, Done=true` | 3/3 | 本轮拆卸完成 | 点火线束总成已放入 1 号格\n瞄准蓝色重置牌，再按一次侧握键 | 隐藏 | Done |
| R | 任意时刻选 Reset | `Id=Hood, Step=1, Total=3, Last=None, Busy=false, Done=false` | 1/3 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 | 显示在 Cue_Hood 上方 | 回到第 1 步，清理所有旧计时 |

---

## 二、六步版（Total = 6）

| # | 触发事件 | GuideState | StepText | TitleText | HintText | Marker | 说明 |
|---|---|---|---|---|---|---|---|
| 0 | 初始化 | `Total=0` | (空) | 正在准备 | 请等待流程就绪 | 隐藏 | |
| 1 | 1/6 等待 | `Id=Hood, Step=1, Last=None, Busy=false` | 1/6 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 | Cue_Hood | |
| 2 | 1/6 忙碌 | `Id=Hood, Step=1, Last=None, Busy=true` | 1/6 | 正在打开引擎盖 | 请等待零件放稳 | 隐藏 | |
| 3 | 2/6 等待 | `Id=Engine, Step=2, Last=Hood, Busy=false` | 2/6 | 取出 V8 发动机总成 | 引擎盖已打开（2.5s）→ 瞄准发动机… | Cue_Engine | |
| 4 | 2/6 忙碌 | `Id=Engine, Step=2, Last=Hood, Busy=true` | 2/6 | 发动机正移向工作台 | 请等待零件放稳 | 隐藏 | |
| 5 | 3/6 等待 | `Id=Harness, Step=3, Last=Engine, Busy=false` | 3/6 | 拆下点火线束总成 | 发动机已落在工作台（2.5s）→ 看向工作台… | Cue_Harness | |
| 6 | 3/6 忙碌 | `Id=Harness, Step=3, Last=Engine, Busy=true` | 3/6 | 正在拆下点火线束总成 | 请等待零件放稳 | 隐藏 | |
| 7 | 4/6 等待 | `Id=Ignition1, Step=4, Last=Harness, Busy=false` | 4/6 | 拆下 1 缸点火组件 | 点火线束总成已放入 1 号格（2.5s）→ 瞄准 1 缸… | Cue_Ignition1 | |
| 8 | 4/6 忙碌 | `Id=Ignition1, Step=4, Last=Harness, Busy=true` | 4/6 | 正在拆下 1 缸点火组件 | 请等待零件放稳 | 隐藏 | |
| 9 | 5/6 等待 | `Id=Rail, Step=5, Last=Ignition1, Busy=false` | 5/6 | 拆下燃油轨及油管总成 | 1 缸点火组件已放入 2 号格（2.5s）→ 瞄准燃油轨… | Cue_Rail | |
| 10 | 5/6 忙碌 | `Id=Rail, Step=5, Last=Ignition1, Busy=true` | 5/6 | 正在拆下燃油轨及油管总成 | 请等待零件放稳 | 隐藏 | |
| 11 | 6/6 等待 | `Id=Injector1, Step=6, Last=Rail, Busy=false` | 6/6 | 拆下 1 缸喷油器 | 燃油轨及油管总成已放入 3 号格（2.5s）→ 瞄准喷油器… | Cue_Injector1 | |
| 12 | 6/6 忙碌 | `Id=Injector1, Step=6, Last=Rail, Busy=true` | 6/6 | 正在拆下 1 缸喷油器 | 请等待零件放稳 | 隐藏 | |
| 13 | 六步完成 | `Id=None, Step=6, Last=Injector1, Busy=false, Done=true` | 6/6 | 本轮拆卸完成 | 1 缸喷油器已放入 4 号格\n瞄准蓝色重置牌，再按一次侧握键 | 隐藏 | Done |
| R | 任意时刻 Reset | `Id=Hood, Step=1, Last=None, Busy=false, Done=false` | 1/6 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 | Cue_Hood | 旧计时和高亮全清 |

---

## 三、GuideView Inspector 组件字段一览

| 字段 | 类型 | 谁填 | 说明 |
|---|---|---|---|
| `flow` | `WorkshopFlow` | **A** | 从主场景拖入；E_Guide 测试时留空以启用预览 |
| `stepText` | `TMP_Text` | **E** | PF_Guide/InfoCanvas/StepText |
| `titleText` | `TMP_Text` | **E** | PF_Guide/InfoCanvas/TitleText |
| `hintText` | `TMP_Text` | **E** | PF_Guide/InfoCanvas/HintText |
| `marker` | `Transform` | **E** | PF_Guide/Marker |
| `resetSign` | `GameObject` | **E** | PF_Guide/ResetSign |
| `markerFacePlayer` | `bool` | **E** | 勾选 = 箭头 LateUpdate 水平朝向相机 |
| `feedbackDuration` | `float` | **E** | Last 反馈在 HintText 中持续秒数，默认 2.5 |
| `previewStateIndex` | `int [0,8]` | **E** | flow 为空时的预览步骤 |
| `previewAutoPlay` | `bool` | **E** | 自动轮播预览 |
| `previewInterval` | `float` | **E** | 轮播间隔秒，默认 2.5 |
| `previewCue` | `Transform` | **E** | 仅静态预览用的虚拟锚点（PF_Guide/PreviewCue）；正式场景用 D 的 Cue。缺失 Cue 时隐藏箭头并给出含 Id 的诊断提示。 |

### A 的绑定步骤（在主场景 Workshop.unity 中）

1. 选中主场景中 PF_Guide 实例
2. 在 GuideView 组件中：把场景内的 `WorkshopFlow` 对象拖入 `Flow` 字段
3. 关闭 `Preview Auto Play`
4. 确认 `StepText` / `TitleText` / `HintText` / `Marker` / `ResetSign` 已指向 PF_Guide 内部子物体

---

## 四、测试步骤

### 4.1 编辑器静态预览（不需要 D）

**自动执行结果（已过）**：`EGuidePreviewPlayTest.Run` 在 Editor Play 中加速轮播，探针记录并核对了状态 0..8 的全部 StepText/TitleText/HintText（含 Last 短反馈、Done、复位、初始化），见 `Docs/E/E_TestEvidence.md`。下面的右键菜单/手改 Inspector 项目为人工复查，未单独执行。

| 步骤 | 操作 | 验证点 |
|---|---|---|
| T01 | 打开 E_Guide.unity，Play | InfoCanvas 显示 "1/6 打开引擎盖" |
| T02 | 等待自动轮播 | 每 2.5 秒切换一步，第 6 步后进入完成态，再进入复位 |
| T03 | 右键 GuideView → E/预览：初始化 | 显示 "正在准备 / 请等待流程就绪"，StepText 为空 |
| T04 | 右键 → E/预览：完成 | 显示 "本轮拆卸完成"，HintText 含 "重置牌" |
| T05 | 右键 → E/预览：复位后 | 显示 "1/6 打开引擎盖"，确认无残留 "完成" 字样 |
| T06 | 依次右键 1/6→6/6 | 每步 Id 对应标题为 E 手册 §2 表格中的正确中文 |
| T07 | 在 Inspector 改 Preview State Index=8 | StepText 为空，标题 "正在准备" |

### 4.2 编辑器联调（D 的 WorkshopFlow 已就绪）

**已实际执行**：`E3HighlightTest.Run` 用 D 的真实 `WorkshopFlow`（临时场景三步，Total=3）驱动 PF_Guide，
验证了 Total=3 初始、Busy、Last 短反馈 0.4s（测试加速）后恢复、Done、ResetAll、三轮（含一次移动中途 Reset）等。
未覆盖：Total=0 无效配置、A 主场景的实际 steps/Cue/Tint。以下步骤中 T12/T13/T20 之后仍需人工/真机。

| 步骤 | 操作 | 验证点 |
|---|---|---|
| T10 | 在 E_Guide 场景放一个临时 WorkshopFlow（D 的测试实例） | 编译通过 |
| T11 | 拖入 GuideView.flow | Play 后立即读取 Current，不显示 0/0 |
| T12 | WorkspaceFlow 初始 Total=0 | 显示 "正在准备" |
| T13 | 配置 steps[0]=(Hood)，Total=1 | 显示 "1/1 打开引擎盖" |
| T14 | 配三步，调用 TrySelect(Hood) | StepText 不变、Busy branch 生效："正在打开引擎盖" |
| T15 | D 发布 Engine/2（Last=Hood） | 标题切换为 "取出 V8 发动机总成"，HintText 短暂显示 "引擎盖已打开" |
| T16 | 2.5 秒后 | HintText 恢复 "瞄准发动机，按右手侧握键" |
| T17 | D 发布 Done=true (Harness 三步) | 显示 "本轮拆卸完成" + 重置牌提示，Marker 隐藏 |
| T18 | 调用 ResetAll() | 回到 1/3，所有文字刷新，无残留 Last 反馈 |

### 4.3 真机验收（APK + Neo3）

| 步骤 | 操作 | 验证点 |
|---|---|---|
| T20 | 安装 APK，戴机启动 | 面板可见、不遮挡射线和操作区 |
| T21 | 读 "1/3 打开引擎盖" | 无方框 |
| T22 | 按侧握键开盖 | Busy 显示 "正在打开引擎盖"，动作结束后跳到 2/3 |
| T23 | 读完 "发动机已落在工作台" 短暂反馈 | 后恢复为 "瞄准发动机，按右手侧握键" |
| T24 | 三步完成后读 "本轮拆卸完成" | 重置提示清晰 |
| T25 | 选重置牌 | 回到 1/3，旧文字和颜色不留痕迹 |
| T26 | 第二轮全流程 | 文字无叠加、无截断 |

---

## 五、未执行项目

| 项目 | 阻塞原因 | 需要谁 |
|---|---|---|
| T20–T26 真机验收 | 无 APK、无 Neo3 在手 | A 构建 + C 操作 |
| T10 无效配置（Total=0）显示 "正在准备" | 合成测试未构造空 steps；仅预览分支验证 | E/D |
| A 主场景真实绑定与真实 Cue/Tint | 主场景未接 GuideView/WorkshopFlow | A |
| Marker 在 B 的 6 个真实 Cue 上的位置 | B 现有 Cue_Hood/Cue_Engine/Cue_Harness；其余待确认 | B |
| 材质高亮逻辑 | **已过 Editor Play（属性块）**；实际渲染颜色观感未验 | E/B |
| 头显读字检查（H01–H12） | 需 APK | A |
| 面板在复杂背景中的对比度 | 需真机车间场景 | A/B |

---

## 六、关键行为清单（E2 逐条对照）

| E2 要求 | GuideView.cs 对应 |
|---|---|
| 命名空间 WorkshopVR | ✓ `namespace WorkshopVR` |
| 暴露 flow，A 绑定 | ✓ `public WorkshopFlow flow` |
| 不另建流程类 | ✓ 只有 GuideView 一个类 |
| 不轮询手柄 | ✓ 仅在 OnFlowChanged 被动响应 |
| 不改其他目录 | ✓ 文件仅 Assets/Workshop/Guide/ 和 Tests/E/ |
| 不直接推进进度 | ✓ 只读 Current，不调用 TrySelect |
| OnEnable 订阅 + 读 Current | ✓ OnEnable 中 `flow.Changed += OnFlowChanged` 并读 `flow.Current` |
| OnDisable 解绑 | ✓ OnDisable 中 `flow.Changed -= OnFlowChanged` |
| 初始化前不显示 0/0 | ✓ `Total==0` 时显示 "正在准备"，StepText 为空 |
| 等待时按 Id 给中文 | ✓ `TitleFor(Id)` + `ActionFor(Id)` |
| Busy 时显示正在操作的本件 | ✓ `BusyTitleFor(Id)` + "请等待零件放稳" |
| Last 只用于完成后短反馈 | ✓ 仅在 `!Busy && Last!=None` 时触发 2.5 秒定时器 |
| Done 时收起普通目标 | ✓ 隐藏 Marker，标题改为 "本轮拆卸完成" |
| Done 时提示蓝牌重置 | ✓ HintText 含 "瞄准蓝色重置牌，再按一次侧握键" |
| 复位清理所有旧提示/计时/高亮 | ✓ ClearHintTimer() 在每次 ApplyState 入口调用 |
| 三步/六步来自 Total | ✓ 进度字符串 `$"{Step}/{Total}"` |
| 面板不遮挡射线 | ✓ Canvas 移除 GraphicRaycaster，文本 RaycastTarget 关（在 PF_Guide_Build_Steps 实现） |
