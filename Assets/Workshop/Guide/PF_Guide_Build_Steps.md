# PF_Guide 预制件搭建步骤

> 按 E 手册第 3.2 节。搭建者：E。最终交付 `Assets/Workshop/Guide/PF_Guide.prefab`。
> 蓝牌不写点击回调——命中由 C 做，A 在 ResetSign 上接 C 的 Hit_Reset。
>
> **当前状态（2026-12-30）**：Prefab 已用 `Tools → E Guide → Rebuild All Assets`
> （`Assets/Workshop/Tests/E/Editor/EGuideBuilder.cs`，Unity 2022.3.62f3c1 批处理）实际生成并通过结构校验。
> 下面保留从零手工搭建的步骤供复查；**实际生成的取值**以 §0 为准（与手工稿的少量差异：HintText 高 100、
> 预览锚点 PreviewCue、Marker 子物体比例与位置、ResetText 与 Plate 同级等）。

## 0. 实际生成结果（请以这里为准）

文件：

| 产物 | 路径 |
|---|---|
| Prefab | `Assets/Workshop/Guide/PF_Guide.prefab` |
| 字库 | `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset`（Static，2048×2048，183 字） |
| 箭头材质 | `Assets/Workshop/Guide/Materials/M_Marker.mat`（Unlit/Color，橙 (1, 0.55, 0.08)） |
| 蓝牌材质 | `Assets/Workshop/Guide/Materials/M_ResetSign.mat`（Unlit/Color，蓝 (0.10, 0.32, 0.85)） |

层级：

```text
PF_Guide                                 Editor 根，Transform(0,0,0) scale(1,1,1)，挂 GuideView
  InfoCanvas                             Canvas WorldSpace；Rect 900×270；localScale 0.0008；
                                         localPosition (0, 1.55, 1.4)；CanvasScaler ConstantPixelSize；无 GraphicRaycaster
    Panel                                Image 深色 (0.04,0.06,0.10,0.82)，Stretch，raycastTarget=false
    StepText                             TextMeshProUGUI，48 Bold，亮黄(1,0.86,0.35)，左上 (20,-12)，160×60，raycastTarget=false
    TitleText                            TextMeshProUGUI，56 Bold，白，左上 (20,-74)，860×64，raycastTarget=false
    HintText                             TextMeshProUGUI，36 Normal，浅灰蓝(0.86,0.89,0.93)，左上 (20,-150)，860×100，raycastTarget=false
  Marker                                 layer=Ignore Raycast；默认 localPosition (0,1.6,1.4)；**无 Collider**
    Pole                                 Cylinder；localPos (0,0.22,0)；scale (0.012,0.14,0.012)；无 Collider；不投/收阴影
    WingL                                Cube；localPos (-0.025,0.05,0)；scale (0.012,0.11,0.012)；rotZ=30°；无 Collider
    WingR                                Cube；localPos (0.025,0.05,0)；scale (0.012,0.11,0.012)；rotZ=-30°；无 Collider
  PreviewCue                             仅静态预览用的虚拟锚点，layer=Ignore Raycast，localPos (0,1.20,1.4)
  ResetSign                              局部坐标 (0.95,0.95,1.45)，scale(1,1,1)；**无任何脚本/交互组件**
    Plate                                Cube；scale (0.24,0.12,0.016)；M_ResetSign；**保留 BoxCollider** 给 C 命中
    ResetText                            TextMeshPro(3D)；与 Plate 同级；localPos(0,0,-0.012)；localScale 0.001；
                                         Rect 200×80；fontSize 72 Bold；Text="重置"；白色居中；raycastTarget=false
```

GuideView 实际绑定：`stepText/titleText/hintText` 指向三个文本，`marker` → Marker，`resetSign` → ResetSign，
`previewCue` → PreviewCue，`flow` 留空；`markerFacePlayer=true`、`feedbackDuration=2.5`、
`emphasisProperty="_Emphasis"`、`emphasisValue=0.65`、`previewAutoPlay=false`（Prefab 默认；E_Guide 场景实例打开自动播放）。
三维箭头尖端在 Marker 原点上方约 2–3 cm，GuideView 把 Marker 放在 `cue.position + up*0.05`，即尖端约在 Cue 上方 5 cm。

自动生成时的结构校验（批处理日志，已通过）：Canvas 900×270 且 scale 0.0008、无 GraphicRaycaster；
三文本 Font Asset 全部指向 `WorkshopCN SDF` 且 raycastTarget=false；Marker 子物体无 Collider 且都在 Ignore Raycast 层；
ResetSign 有 Plate 碰撞体、子物体除 TMP 文字外没有任何 MonoBehaviour；四段 TMP 引用同一字库，ResetText 文本为“重置”。

## 前置条件

- [ ] A 已导入 TMP Essentials（Window → TextMeshPro → Import TMP Essential Resources）
- [ ] `Assets/Workshop/Guide/Fonts/GuideCharacters.txt` 已存在
- [ ] Font Asset Creator 已生成 `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset`
- [ ] `Assets/Workshop/Guide/GuideView.cs` 已编译通过

---

## 第一层：建根对象

| 步骤 | 操作 |
|---|---|
| 1 | 在 Hierarchy 右键 → Create Empty，命名为 `PF_Guide` |
| 2 | 确认 Transform：Position (0, 0, 0), Rotation (0, 0, 0), Scale (1, 1, 1) |
| 3 | Add Component → 搜索 `GuideView`，挂上脚本（先不填字段） |

---

## 第二层：世界空间信息画布 InfoCanvas

### 2.1 创建 Canvas

| 步骤 | 操作 |
|---|---|
| 1 | 右键 PF_Guide → UI → Canvas，命名为 `InfoCanvas` |
| 2 | Inspector → Canvas 组件：Render Mode 设为 **World Space** |
| 3 | Canvas Scaler：<br> UI Scale Mode = **Constant Pixel Size**<br> Scale Factor = **1**（不缩放；由 Transform 控制尺寸） |
| 4 | 在 Canvas 上找到 Graphic Raycaster，**移除**它（面板不用 Button，不参与点击） |

### 2.2 设置 Canvas 物理尺寸

| 步骤 | 操作 |
|---|---|
| 1 | 选中 InfoCanvas 的 RectTransform：<br> Width = **900**<br> Height = **270**<br> Scale X/Y/Z = **0.0008**（≈ 72 cm × 21.6 cm 在世界空间）<br> ——也可先设 Scale = 0.001，最后在头显中调—— |
| 2 | Position：放在玩家前方（实际生成 (0, 1.55, 1.4)）。Y 高度确保不挡车盖和工台。戴头显后再精调。 |

### 2.3 背景面板（可选但推荐）

| 步骤 | 操作 |
|---|---|
| 1 | 右键 InfoCanvas → UI → Image，命名为 `Panel` |
| 2 | RectTransform：Stretch 全屏（锚点 0,0 到 1,1，Left/Right/Top/Bottom 归零） |
| 3 | Image 组件：Color 设为深色半透明，例如 RGBA (0, 0, 0, 180)<br> ——提高对比度，让浅色文字在复杂背景中可读—— |
| 4 | Raycast Target：**关** |

### 2.4 步骤数字 StepText

| 步骤 | 操作 |
|---|---|
| 1 | 右键 InfoCanvas → UI → Text - TextMeshPro，命名为 `StepText` |
| 2 | RectTransform：左上角对齐。Width=160, Height=60, Pos X=20, Pos Y=-10 |
| 3 | TextMeshPro - Text (UI) 组件：<br> Text = `1/6`（占位）<br> Font Asset = `WorkshopCN SDF`<br> Font Size = **48**<br> Vertex Color = 亮色，例如 (255, 220, 100)<br> Alignment = Left, Middle<br> Raycast Target = **关** |
| 4 | Extra Settings → Margins：全置 0 |

### 2.5 标题 TitleText

| 步骤 | 操作 |
|---|---|
| 1 | 右键 InfoCanvas → UI → Text - TextMeshPro，命名为 `TitleText` |
| 2 | RectTransform：靠上居中。Width=860, Height=64, Pos X=20, Pos Y=-74 |
| 3 | TextMeshPro - Text (UI)：<br> Text = `打开引擎盖`（占位）<br> Font Asset = `WorkshopCN SDF`<br> Font Size = **56**<br> Font Style = **Bold**<br> Vertex Color = 白色 (255, 255, 255)<br> Alignment = Left, Middle<br> Raycast Target = **关** |

### 2.6 提示 HintText

| 步骤 | 操作 |
|---|---|
| 1 | 右键 InfoCanvas → UI → Text - TextMeshPro，命名为 `HintText` |
| 2 | RectTransform：下方。Width=860, Height=100（两行足够），Pos X=20, Pos Y=-150 |
| 3 | TextMeshPro - Text (UI)：<br> Text = `瞄准前沿箭头，按右手侧握键`（占位）<br> Font Asset = `WorkshopCN SDF`<br> Font Size = **36**<br> Vertex Color = 浅灰 (200, 200, 200)<br> Alignment = Left, Middle<br> Raycast Target = **关** |

### 2.7 最长行验证

| 步骤 | 操作 |
|---|---|
| 1 | 把 TitleText 临时改为 `正在拆下燃油轨及油管总成`（最长标题，11 中文字） |
| 2 | 检查 56 号字宽是否溢出 860px 宽度框 |
| 3 | 若截断：增大 Width 到 900，或减小 Font Size 到 48 |
| 4 | 把 HintText 临时改为 `瞄准蓝色重置牌，再按一次侧握键`（最长提示，14 字） |
| 5 | 检查 36 号字是否超出 |
| 6 | 验证完毕后恢复默认占位文字 |

---

## 第三层：三维定位箭头 Marker

目标：做一个清晰的 3D 向下箭头 / 定位环，不用外部模型。

### 方案 A：圆柱 + 两个方块做箭头（推荐）

| 步骤 | 操作 |
|---|---|
| 1 | 右键 PF_Guide → Create Empty，命名为 `Marker` |
| 2 | Transform：Position (0, 0, 0), Rotation (0, 0, 0), Scale (1, 1, 1) |
| 3 | 右键 Marker → 3D Object → Cylinder，命名为 `Pole` |
| 4 | Pole Transform：Scale (0.02, 0.3, 0.02)，这是一个细长杆 |
| 5 | 右键 Marker → 3D Object → Cube，命名为 `WingL` |
| 6 | WingL Transform：Position (-0.06, -0.28, 0)，Scale (0.04, 0.12, 0.01)，Rotation (0, 0, 30) |
| 7 | 右键 Marker → 3D Object → Cube，命名为 `WingR` |
| 8 | WingR Transform：Position (0.06, -0.28, 0)，Scale (0.04, 0.12, 0.01)，Rotation (0, 0, -30) |
| 9 | 三件统一材质：新建 Material `M_Marker`，颜色选亮橙色 (255, 140, 0) 或亮黄色 (255, 220, 0)，与车身蓝/灰色区分 |
| 10 | 全选 Pole、WingL、WingR → 每个的 Mesh Collider / Box Collider → **移除**（禁用碰撞，避免抢射线） |
| 11 | 全选三个子物体 → Inspector 去掉 Cast Shadows 和 Receive Shadows |

### 方案 B：Torus 定位环（备选）

| 步骤 | 操作 |
|---|---|
| 1 | 右键 Marker → 3D Object → **Torus**，命名为 `Ring` |
| 2 | 若 Unity 无 Torus 菜单项，用 ProBuilder 或导入简单圆环 fbx |
| 3 | Ring Transform：Scale (0.1, 0.01, 0.1) |
| 4 | 材质同方案 A 亮色 |
| 5 | 移除 Collider 及阴影 |

> 最终选哪个取决于头显中能否一眼区分。首演建议**方案 A（杆+箭头）**，形状 + 颜色双通道识别。

---

## 第四层：蓝色重置牌 ResetSign

### 4.1 创建牌体

| 步骤 | 操作 |
|---|---|
| 1 | 右键 PF_Guide → Create Empty，命名为 `ResetSign` |
| 2 | Transform：Scale (1, 1, 1)。位置暂定在工台右侧、玩家看得见且射线能打到的地方，例如 (1.2, 0.9, 1.5)。戴头显后精调。 |
| 3 | 右键 ResetSign → 3D Object → Cube，命名为 `Plate` |
| 4 | Plate Transform：Scale (0.25, 0.15, 0.015)（约 25 cm × 15 cm × 1.5 cm） |
| 5 | Plate Mesh Renderer：新建 Material `M_ResetSign`，颜色选**蓝色** (30, 80, 200) |
| 6 | Plate 的 Box Collider：**保留**，但确保 Is Trigger 或由 C 处理命中逻辑 |

### 4.2 牌面文字 ResetText

| 步骤 | 操作 |
|---|---|
| 1 | 右键 ResetSign → 3D Object → Text - TextMeshPro，命名为 `ResetText` |
| 2 | RectTransform（TMP 3D 对象有自己的 RectTransform）：<br> Width=200, Height=80<br> Local Position：稍微在 Plate 前方 (0, 0, -0.016) |
| 3 | TextMeshPro 组件：<br> Text = `重置`<br> Font Asset = `WorkshopCN SDF`<br> Font Size = **72**<br> Font Style = **Bold**<br> Vertex Color = 白色 (255, 255, 255)<br> Alignment = Center, Middle<br> Raycast Target = **关**（文字不参与射线） |
| 4 | 可再加一个半透明白色圆环箭头符号（↺）或在 Plate 右上角放小号 TMP 写 "↺" |

### 4.3 确认无回调绑定

| 步骤 | 操作 |
|---|---|
| 1 | 确认 ResetSign 根及其子物体上**没有** XR Simple Interactable、WorkshopTarget、Button 或任何点击回调脚本 |
| 2 | 命中由 C 的 `PF_Hit` 和 `WorkshopTarget`（绑定 id=Reset）处理 |
| 3 | A 在最终场景中把 C 的 `Hit_Reset` 挂到 ResetSign 上 |

---

## 第五层：组装并保存 Prefab

| 步骤 | 操作 |
|---|---|
| 1 | 选中 PF_Guide 根 |
| 2 | 在 GuideView 组件中绑定字段：<br> StepText   → 拖 InfoCanvas/StepText<br> TitleText  → 拖 InfoCanvas/TitleText<br> HintText   → 拖 InfoCanvas/HintText<br> Marker     → 拖 Marker<br> ResetSign  → 拖 ResetSign<br> ——flow 留空（静态预览模式）—— |
| 3 | 在 Project 面板定位到 `Assets/Workshop/Guide/` |
| 4 | 将 Hierarchy 中的 PF_Guide 拖入 Project 面板 → 生成 `PF_Guide.prefab` |
| 5 | 在 Project 中双击 PF_Guide 打开 Prefab 编辑模式，确认层级和字段完整 |
| 6 | 关闭 Prefab 编辑，从 Hierarchy 删除场景中的 PF_Guide 实例（避免重复引用） |

---

## 第六层：最终检查清单

- [ ] InfoCanvas → Render Mode = World Space，Graphic Raycaster 已移除
- [ ] StepText、TitleText、HintText 的 Font Asset 全部指向 `WorkshopCN SDF`
- [ ] 三文本的 Raycast Target 已关闭
- [ ] Marker 子物体无 Collider，无阴影
- [ ] ResetSign/Plate 的 Box Collider 保留（给 C 做命中），ResetSign 根无点击回调脚本
- [ ] ResetSign/ResetText 的 Raycast Target 已关闭
- [ ] GuideView 字段：StepText、TitleText、HintText、Marker、ResetSign 均已拖入
- [ ] flow 字段留空（等 A 在最终场景绑定）
- [ ] Prefab 保存在 `Assets/Workshop/Guide/PF_Guide.prefab`
- [ ] 标题 `正在拆下燃油轨及油管总成` 在 56 号字 860px 宽下不截断

---

## 需人工完成的动作（E 在 Unity 中操作）

1. 在 Unity 中双击打开 `PF_Guide.prefab`，按 §0 / §第六层检查层级、参数和外观（自动结构校验已过）；
2. 做最长行截断的人工目视验证（见 §2.7）——自动测试只验证了字符覆盖和文本赋值；
3. 由 A 在主场景实例上绑定 `flow`、关闭 Preview Auto Play、接入 C 的命中；
4. 头显中确认箭头位置、不挡视线、蓝色重置牌可见。

**已实际生成的文件**：
- `Assets/Workshop/Guide/Fonts/GuideCharacters.txt`（UTF-8，183 个必需字符）
- `Assets/Workshop/Guide/Fonts/NotoSansCJKsc-Regular.otf` + `LICENSE.txt`（Noto，SIL OFL 1.1）
- `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset`
- `Assets/Workshop/Guide/GuideView.cs`
- `Assets/Workshop/Guide/PF_Guide.prefab` 与 `Materials/M_Marker.mat`、`M_ResetSign.mat`
- `Assets/Workshop/Tests/E/E_Guide.unity` 与测试/生成器脚本
- `Docs/E/*.md`
