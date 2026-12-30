# E_Guide 测试场景搭建与预览步骤

> 场景路径：`Assets/Workshop/Tests/E/E_Guide.unity`
> 用途：不依赖 D 的接口即可独立预览六步中文、完成态和重置外观。
> 画布尺寸、头显读字检查步骤见本文末尾两节。

---

## 1. 创建场景

| 步骤 | 操作 |
|---|---|
| 1 | File → New Scene → 选 Built-In 空场景 |
| 2 | File → Save As → 路径 `Assets/Workshop/Tests/E/E_Guide.unity` |
| 3 | 确认场景已在 Build Settings 中（A 后续统一管理） |

---

## 2. 放入基础环境

### 2.1 地面和灯光

| 步骤 | 操作 |
|---|---|
| 1 | GameObject → 3D Object → Plane，命名为 `Ground`。Position (0, 0, 0), Scale (3, 1, 3) |
| 2 | Material：新建 `M_Ground`，颜色中灰 (128, 128, 128) |
| 3 | GameObject → Light → Directional Light。Rotation (50, -30, 0) |

### 2.2 模拟玩家视角相机（非 VR）

| 步骤 | 操作 |
|---|---|
| 1 | 保留场景默认 Main Camera，Position (0, 1.6, 0)（站姿眼高） |
| 2 | 或：若 C 的 PF_Rig 已可用，拖入 XR Interaction Setup（但 E_Guide 独立预览不需要） |

---

## 3. 放入 PF_Guide

| 步骤 | 操作 |
|---|---|
| 1 | 从 `Assets/Workshop/Guide/PF_Guide.prefab` 拖入 Hierarchy |
| 2 | Position：放在相机前方，例如 (0, 1.55, 1.2) |
| 3 | 选中 PF_Guide 实例 |

---

## 4. 配置 GuideView 静态预览

| 步骤 | 操作 |
|---|---|
| 1 | 选中 PF_Guide → 在 GuideView 组件中确认：<br> Preview Mode 区域的 `Preview Auto Play` **勾选**<br> `Preview Interval` 设为 **2.5**（每 2.5 秒切换一步）<br> `Preview State Index` 任意（会被自动轮播覆盖）<br> **flow 字段必须为空**（预览模式条件） |
| 2 | 进入 **Play Mode** |

---

## 5. 预览验证项目

### 5.1 自动轮播六步

进入 Play 后，观察 Game 视图，InfoCanvas 应每 2.5 秒自动切换：

| 秒数 | StepText | TitleText | HintText |
|---|---|---|---|
| 0–2.5 | 1/6 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 |
| 2.5–5 | 2/6 | 取出 V8 发动机总成 | 瞄准发动机，按右手侧握键 |
| 5–7.5 | 3/6 | 拆下点火线束总成 | 看向工作台，瞄准靠近你的线束 |
| 7.5–10 | 4/6 | 拆下 1 缸点火组件 | 瞄准 1 缸点火组件，按右手侧握键 |
| 10–12.5 | 5/6 | 拆下燃油轨及油管总成 | 瞄准燃油轨及油管总成，按右手侧握键 |
| 12.5–15 | 6/6 | 拆下 1 缸喷油器 | 瞄准 1 缸喷油器，按右手侧握键 |
| 15–17.5 | 6/6 | **本轮拆卸完成** | 1 缸喷油器已放入 4 号格（或重置提示） |
| 17.5–20 | （空） | （空） | （空，模拟重置后） |
| 20+ | 回到 1/6 | 打开引擎盖 | …循环 |

### 5.2 右键菜单手动切换

在 Play Mode 中：
1. 选中 PF_Guide → Inspector 中 GuideView 组件
2. 右键点击组件标题 → 下拉菜单的 **"E/" 前缀项**：
   - `E/预览：1/6 引擎盖`
   - `E/预览：2/6 发动机`
   - `E/预览：3/6 线束`
   - `E/预览：6/6 喷油器`
   - `E/预览：完成`
   - `E/预览：重置后`
3. 每项点击后立即查看 Game 视图是否对应正确文字

### 5.3 最长中文验证

| 验证项 | 方法 |
|---|---|
| 最长标题 "正在拆下燃油轨及油管总成" | 在预览 5/6 时，手动把代码中的 BusyTitleFor 切换出来观察；或直接在 PF_Guide_Build_Steps.md §2.7 中做静态验证 |
| 最长提示 "瞄准蓝色重置牌，再按一次侧握键" | 在完成态检查 HintText 是否截断 |

---

## 6. 画布尺寸与头显可读性检查

### 6.1 画布参数

| 参数 | 当前值 | 说明 |
|---|---|---|
| Canvas Width (px) | 900 | 虚拟像素宽 |
| Canvas Height (px) | 270 | 虚拟像素高 |
| Transform Scale | 0.0008 | World Space 下 ≈ 72 cm 宽 × 21.6 cm 高 |
| 距玩家距离 | 约 1.4–1.8 m | 面板位置 Z ≈ 1.2–1.5 |
| TitleText Font Size | 56 | 该距离下可读的起点 |
| HintText Font Size | 36 | 副文字 |

### 6.2 头显读字检查步骤

> ⚠️ 必须在 APK 构建后、在 PICO Neo3 双眼佩戴下执行，编辑器 Game 视图不代替头显。

| 编号 | 动作 | 检查项 | 预期 |
|---|---|---|---|
| H01 | 戴上 Neo3，启动应用 | 面板是否可见、不遮挡车盖和工台 | 可见，不挡 |
| H02 | 不移动头部，读 StepText "1/6" | 数字和斜线清晰无锯齿 | 清晰 |
| H03 | 读 TitleText "打开引擎盖" | 五字全部可辨，无方框 | 无方框 |
| H04 | 读 HintText "瞄准前沿箭头，按右手侧握键" | 小字可读，无需凑近 | 可读 |
| H05 | 用预览切换到完成态，读 "本轮拆卸完成" | 四字醒目 | 清晰 |
| H06 | 读完成提示 "瞄准蓝色重置牌，再按一次侧握键" | 14 字一行不截断 | 不截断 |
| H07 | 切换到 6/6，读 "拆下 1 缸喷油器" | "缸""喷"无方框 | 无方框 |
| H08 | 读最长标题（若轮播到） | 11 中文字不截断 | 不截断 |
| H09 | 左眼单独闭，右眼看 | 面板位置一致，无重影 | 一致 |
| H10 | 右眼单独闭，左眼看 | 同上 | 一致 |
| H11 | 左右转头约 ±20° | 文字仍可读，透视不变形 | 可读 |
| H12 | 后退半步（约 0.3 m） | 文字不缩到不可辨 | 可辨 |

### 6.3 尺寸调整规则

| 现象 | 调整 |
|---|---|
| 字体太小看不清 | 增大 TitleText Font Size → 56→64；HintText → 36→42 |
| 字体太大一行放不下 | 减小 Font Size 或增大 Canvas Width |
| 面板太远 | 把 PF_Guide Z 移近至 1.0–1.2 |
| 面板挡住操作区 | 提高 Y 或偏移 X，确保不遮挡车盖和工台 |
| 双眼重影 | 减小 Canvas Scale（World Space 画布过大导致视差） |

---

## 7. 完整测试轮次

在 Editor Play Mode 中完成以下三轮：

### 第一轮：顺序遍历
- [ ] 自动轮播完整经过 1/6 → 6/6 → 完成 → 重置 → 1/6
- [ ] 记录是否有缺字（方框）或文字闪变

### 第二轮：右键手动跳转
- [ ] "E/预览：初始化（正在准备）" → 确认 StepText 为空，标题 "正在准备"
- [ ] "E/预览：完成" → 确认标题 "本轮拆卸完成"，HintText 含 "重置牌"
- [ ] "E/预览：复位后（Hood/1）" → 确认 StepText "1/6"，标题 "打开引擎盖"
- [ ] "E/预览：1/6 引擎盖" → 确认恢复为 1/6
- [ ] "E/预览：4/6 点火组件" → 确认 TitleText "拆下 1 缸点火组件"
- [ ] "E/预览：6/6 喷油器" → 确认 6/6 和 "1 缸喷油器"

### 第三轮：inspector 直接改 Preview State Index
- [ ] 在 Inspector 中把 Preview State Index 改为 0 → Play → 看到 1/6
- [ ] 改为 3 → Play → 看到 4/6 点火组件
- [ ] 改为 6 → Play → 看到完成态
- [ ] 改为 7 → Play → 看到复位后 Hood/1（非空）
- [ ] 改为 8 → Play → 看到 "正在准备"

---

## 7a. D 接口联调测试（WorkshopFlow 就绪后）

> E2 阶段：GuideView.flow 不再为空，关闭 Preview Auto Play。

在 E_Guide 场景中放入一个来自 D 的 WorkshopFlow 测试实例（或 A 主场景的实例），将 flow 字段指向它。

| 步骤 | D 的操作 | 预期 GuideView 表现 | 核对结果 |
|---|---|---|---|
| T10 | WorkshopFlow 初始化 Total=0 | StepText 空，标题 "正在准备" | 待测 |
| T11 | 配 steps[0]=Hood，Total=3 | 显示 "1/3 打开引擎盖" + 操作提示 | 待测 |
| T12 | TrySelect(Hood)，Busy=true | "1/3 正在打开引擎盖" + "请等待零件放稳"，Marker 隐藏 | 待测 |
| T13 | 发布 Engine/2, Last=Hood | "2/3 取出 V8 发动机总成"，HintText 短暂显示 "引擎盖已打开" | 待测 |
| T14 | 等 2.5 秒 | HintText 恢复 "瞄准发动机，按右手侧握键" | 待测 |
| T15 | TrySelect(Engine)，Busy=true | "2/3 发动机正移向工作台" | 待测 |
| T16 | 发布 Harness/3, Last=Engine | "3/3 拆下点火线束总成"，HintText 短暂 "发动机已落在工作台" | 待测 |
| T17 | TrySelect(Harness)，Done=true | "3/3 本轮拆卸完成" + 重置牌提示 | 待测 |
| T18 | ResetAll() | 回到 "1/3 打开引擎盖"，无残留文字 | 待测 |
| T19 | 第二轮 T11→T18 | 文字不叠加、不截断 | 待测 |

---

## 需人工完成的动作

1. 在 Unity Editor 中创建 E_Guide 场景（本文 §1）
2. 放入地面、灯光、PF_Guide（§2–3）
3. 配置 Preview Auto Play 并进入 Play Mode（§4）
4. 逐项核对 §5.1 的时序和文字
5. D 接口就绪后执行 §7a 联调测试
6. 头显读字检查（§6.2 的 H01–H12）——**编辑器和模拟器都不代劳**
7. 根据头显结果调整字体、画布、面板位置（§6.3）

## 未测项（记录到 QA.md）

| 未测项 | 原因 | 何时测 |
|---|---|---|
| 真实 GuideState 驱动与联调 T10–T19 | D 接口未到 | D 合入 main 后 |
| Busy 状态的 "正在…" 文字 | D 合入后可测 | E2 联调 |
| Marker 跟随 Cue 位置 | 需 B 的 Cue_Harness 等锚点 | E3 阶段 |
| 材质高亮（MaterialPropertyBlock） | 需 B 的 Renderer + V8Alloy._Emphasis | E3 阶段 |
| 头显 APK 实测 | 需 A 的完整构建链 | 首演日前 |
| 双眼读字 H01–H12 | 需 APK + Neo3 真机 | 首演日前 |