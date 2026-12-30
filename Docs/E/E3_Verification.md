# E3 验证文档｜箭头定位与材质高亮

> E3 阶段：只在 `Assets/Workshop/Guide/` 和 `Assets/Workshop/Tests/E/` 工作。
> 不改他人资源；E3 代码/资源已随 `9b32397` 提交并通过 PR #13 合入 `main`（合并提交 `c4192cd`）。
>
> **当前状态（2026-12-30，Unity 2022.3.62f3c1，批处理 Editor Play）**：
> 已实际执行 `WorkshopVR.EditorTools.E3HighlightTest.Run` → **RESULT=PASS**。
> 用 D 的真实 WorkshopFlow（合成三步）与 PF_Guide，两个共用 `WorkshopB/V8 Alloy` 材质的方块，
> 验证了仅 Tint 目标高亮、切换/忙碌/Done/重置/OnDisable 还原、界面重新启用、三轮、移动中途重置、
> 空 Tint、Tint 中 null、Cue 缺失诊断。属性块（`_Emphasis=0.65`）逐项读取；**未验**头显渲染观感、未验真实 B 场景渲染器/材质槽。
> 详细断言与证据见 `Docs/E/E_TestEvidence.md`。

---

## 一、改动摘要

### GuideView.cs 新增内容

| 新增 | 位置 | 作用 |
|---|---|---|
| `emphasisProperty` (string, `"_Emphasis"`) | Inspector | 着色器属性名 |
| `emphasisValue` (float, 0.65) | Inspector | 高亮强度，0 等效关闭 |
| `_highlighted` (List\<Renderer\>) | 私有 | 追踪当前已高亮的 Renderer |
| `_savedBlocks` (Dictionary) | 私有 | 保存每个 Renderer 的原始 MaterialPropertyBlock |
| `_workBlock` (MaterialPropertyBlock) | 私有 | 复用工作块，避免每帧分配 |
| `ApplyHighlight(Renderer[])` | 私有方法 | 对 Tint 数组施加高亮 |
| `ClearHighlight()` | 私有方法 | 还原所有高亮 |
| `SupportsEmphasis(Renderer)` | 公开方法 | 外部测试用，检查材质是否支持 _Emphasis |

### SetMarker 改动

| 场景 | 旧行为 | 新行为 |
|---|---|---|
| `active=true, cue=null` | 隐藏 Marker | SetMarker 仅隐藏 Marker；由 ShowStep 写入诊断 HintText（含 Id，见 §4.2） |
| `active=true, cue!=null` | 移到 Cue 上方 | **同**（未改） |
| `active=false` | 隐藏 | **同** |

### 状态机高亮集成

| 状态 | 高亮行为 |
|---|---|
| `ApplyState` 入口 | 每次先 `ClearHighlight()`，再进入具体分支 |
| `ShowInitializing` | 无高亮 |
| `ShowStep` (Busy=true) | 无高亮（已清），**名称保留** |
| `ShowStep` (Busy=false) | `ApplyHighlight(s.Tint)` |
| `ShowDone` | 无高亮（已清） |
| `OnDisable` | `ClearHighlight()` |

---

## 二、容错矩阵（ApplyHighlight 内置）

| 情况 | 处理 |
|---|---|
| `tints == null` | 直接返回，无操作 |
| `tints.Length == 0` | 直接返回 |
| `emphasisValue <= 0` | 直接返回（视为关闭高亮） |
| 数组中有 `null` 元素 | `continue` 跳过该元素 |
| Renderer 已销毁 (`!r`) | `continue` 跳过 |
| `r.sharedMaterial == null` | `continue` 跳过 |
| sharedMaterial 无 `_Emphasis` 属性 | `continue` 跳过，不崩溃 |
| 同一 Renderer 重复高亮 | 第二次不重复保存原块，直接覆盖高亮值 |
| 多材质 Renderer (materials[]) | 仅操作 `sharedMaterial` 对应的属性槽；若需更精细控制，B 把目标 Renderer 分离到独立子物体 |

---

## 三、编辑器测试步骤（不依赖 D/B）

### 3.1 准备测试场景

在 `Assets/Workshop/Tests/E/` 中新建 `E3_Highlight.unity`：

| 步骤 | 操作 |
|---|---|
| 1 | File → New Scene → Save As `Assets/Workshop/Tests/E/E3_Highlight.unity` |
| 2 | 放入 Ground (Plane)、Directional Light |
| 3 | 创建两个 Cube：`CubeA` Position (-1, 1, 1.5)，`CubeB` Position (1, 1, 1.5) |
| 4 | 创建新 Material `M_Shared`，颜色白色，使用支持 `_Emphasis` 的 shader（见下方） |
| 5 | 两个 Cube 的 MeshRenderer → Material 都拖入 `M_Shared` |
| 6 | 拖入 `PF_Guide.prefab`，Position (0, 1.6, 2) |
| 7 | **关闭** GuideView 的 Preview Auto Play |

### 3.2 确认 _Emphasis 可用（关键前置步骤）

**若项目已从 B 导入 V8Alloy.shader**：
- `M_Shared` 的 Shader 选 `V8/Alloy`（含 `_Emphasis` 属性）
- 在 Inspector 中展开 Material → 应能看到 `_Emphasis` 滑块

**若 V8Alloy 尚未导入**，用 Unity 内置支持颜色属性的 Shader 做模拟验证：
- 新建 `Assets/Workshop/Tests/E/M_Shared.mat`，Shader 选 `Standard`
- ⚠️ Standard 没有 `_Emphasis`，所以高亮逻辑会跳过
- 作为替代验证方案：临时找一个支持自定义浮点属性的 shader，或等 B 导入 V8Alloy 后再测

> 本验证方案选择了 `_Emphasis` 因为 E 手册 §4.2 明确指向 V8Alloy._Emphasis。
> 如果 V8Alloy 未就绪，`ApplyHighlight` 会安全跳过（`mat.HasProperty` 返回 false），
> 面板和箭头不受影响——这是设计上的降级行为。

### 3.3 测试：两个共用材质只亮一个

**已自动执行（Editor Play）**：`E3HighlightTest.Run` 临时场景中的 `CubeA`、`CubeB` 共用 `Tests/E/Materials/M_E3Shared.mat`（Shader=`WorkshopB/V8 Alloy`）。
步骤 0 的 Tint 只含 CubeA → 断言 MaterialPropertyBlock `_Emphasis` CubeA=0.65、CubeB=0；sharedMaterial._Emphasis 保持 0；
进入步骤 1 后 CubeA=0、CubeB=0.65；Busy/Done/Reset 均清高亮。**结果全部通过**（属性块层；未见头显渲染颜色）。

以下为人工复查步骤：

| 步骤 | 操作 | 预期 |
|---|---|---|
| H01 | 直接运行 `Tools`/命令行 E3HighlightTest.Run | 日志出现 `RESULT=PASS`；检查日志 PASS 项 |
| H02 | 若手工看画面：用临时场景/测试步骤，在 Game 视图看 CubeA 与 CubeB 的观感差异 | 仅当前 Tint 方块视觉变化（此项尚未人工确认） |
| H03 | emphasisValue=0 时不清空现有高亮？ | **行为注意**：`ApplyHighlight` 在 `emphasisValue<=0` 直接返回，不主动清除旧高亮；若运行中途把值改为 0，当前高亮仍保留直到下一次状态切换清理。当前仅作关闭新增强度用，未做运行时调参测试。 |

### 3.4 测试：中途重置

**已自动执行**：Round1 完成三步并 Done 后 ResetAll；Round2 开盖 Busy 0.2s 后 ResetAll，
验证立即回 Hood/1、Busy/Done=false、文字/箭头/高亮恢复、再等 1.2s 无延迟推进；Round3 再次完整三步并 Reset，全部通过。
重置发生在移动中途（Hood 移动过程中），符合 E3 要求。

| 步骤 | 操作 | 预期 |
|---|---|---|
| H10 | 在完成一轮三步后（Harness 高亮中）→ 选 Reset | 高亮立即撤销，颜色恢复 |
| H11 | 再完成一轮 | 新的 Tint 正确高亮 |

### 3.5 无法在 Unity 中直接操作时的纯手工验证步骤

> 当你无法拖拽 Tint 数组或 D 的 WorkshopFlow 时，用以下步骤在 Inspector 中逐项确认。

> 当前项目已可在 Unity 中自动运行相关测试；下表仅作无 Unity 时的人工核对参考。M01–M05 未单独人工执行，
> 但结构校验日志已覆盖 Marker 无 Collider、E_Guide/PF_Guide 引用等情况。

| 步骤 | 操作 | 验证点 |
|---|---|---|
| M01 | 选中挂有 GuideView 的 GameObject | Inspector 中可见 `Emphasis Property = "_Emphasis"`，`Emphasis Value = 0.65` |
| M02 | 把 `emphasisValue` 拖到 0 | 确认 `ApplyHighlight` 会因 `<= 0` 直接返回（代码第 `if (emphasisValue <= 0f) return`） |
| M03 | 检查 `_highlighted`、`_savedBlocks`、`_workBlock` 字段 | 仅在运行时通过 Debug Inspector 可见；非运行时为 null/空 |
| M04 | OnDisable 后 | `ClearHighlight()` 被调用（可通过在 OnDisable 设断点或加 `Debug.Log` 确认） |
| M05 | 在 PF_Guide 的 Marker 子物体上检查 | **无一** Collider 组件（BoxCollider / SphereCollider / MeshCollider 全部移除） |

### 3.6 无法运行时验证的行为（需等 D/B）

> 以下原列“需等 D/B”；2026-12-30 已用合成流程实际运行部分项目，更新如下：

| 测试项 | 结果 | 说明 |
|---|---|---|
| 两个共用材质只亮一个 | **已过 Editor Play** | 属性块 `_Emphasis` 读取；非头显视觉 |
| 重复三轮无残留 | **已过 Editor Play** | 三轮（含中途重置、显示/隐藏、Done、Reset）后最后仅当前步高亮 |
| 空 Tint 不崩溃 | **已过 Editor Play** | Harness 步骤 Tint 为空数组，无高亮、无异常 |
| Tint 中 null 元素 | **已过 Editor Play** | Engine 步骤 Tint=[null, CubeB]，正常跳过 null |
| 界面重新启用 | **已过 Editor Play** | 初始等待时禁用→高亮清零；重新启用→立即恢复并回到当前状态 |
| Renderer 被销毁不崩溃 | **未运行测试** | 代码有 `if (!r) continue` 与 `if (r)` 判定；合成测试未销毁 Renderer |
| 材质无 _Emphasis 不崩溃 | **未运行测试** | 代码有 `mat.HasProperty` 跳过；合成测试用的 V8 Alloy 有该属性 |
| 原始属性块其他属性保留 | **未运行测试** | 代码用 GetPropertyBlock 保存/还原整块；未构造带其他属性（如 _Color）的对象实测 |

---

## 四、Marker 定位验证

### 4.1 Cue 正常

| 场景 | 行为 |
|---|---|
| Cue 指向 B 的有效 Transform | `marker.position = cue.position + Vector3.up * 0.05f`，Marker 显示 |
| #201 线束区域 | 使用 B 的 `Cue_Harness`（近侧锚点），不取双排包围盒中心 |

### 4.2 Cue 缺失

| 场景 | 行为 |
|---|---|
| Cue == null 且 active=true | Marker **隐藏**，HintText 显示 `定位标记缺失（<Id>），请检查场景配置`（实际测试 Harness：`定位标记缺失（Harness），请检查场景配置`） |
| Cue == null 且 active=false | Marker **隐藏**（无变化） |
| 不会发生的错误 | **绝不**设置 `marker.position = Vector3.zero`（世界原点） |

### 4.3 Marker 碰撞体检查

> `PF_Guide_Build_Steps.md` 已要求在 Marker 及其子物体上**移除所有 Collider**。
> E3 追加检查：在 Marker 上不应存在任何会进入物理射线检测的组件。
> Marker 不放在 `WorkshopHit` 层。

---

## 五、A 应绑定的对象

| 绑定项 | A 的操作 |
|---|---|
| `GuideView.flow` | 拖入主场景中的 `WorkshopFlow` 实例 |
| `GuideView.stepText` | 已在 PF_Guide Prefab 内绑定（InfoCanvas/StepText） |
| `GuideView.titleText` | 同上（InfoCanvas/TitleText） |
| `GuideView.hintText` | 同上（InfoCanvas/HintText） |
| `GuideView.marker` | 同上（PF_Guide/Marker） |
| `GuideView.resetSign` | 同上（PF_Guide/ResetSign） |
| `GuideView.previewCue` | 已绑定 PF_Guide/PreviewCue，只给 flow 为空的静态预览用；A 正式场景绑定 flow 后不参与 |
| `ResetSign` 上的命中 | A 在 ResetSign 根上挂 C 的 `Hit_Reset`（或 `WorkshopTarget(id=Reset)`） |
| `emphasisProperty` | 保持默认 `"_Emphasis"`（与 V8Alloy.shader 一致） |
| `emphasisValue` | 先保持 0.65，头显中调对比度后再定 |

---

## 六、B 需调整的锚点

| 锚点 | 当前状态 | B 需做的调整 |
|---|---|---|
| `Cue_Hood` | 已在 B 预制件/测试场景中存在（`Art/.../PF_Workbay.prefab` 等） | 核对是否位于车盖前沿上方 3–6 cm，是否被盖板遮挡；A 把它放进 `StepSpec.cue` |
| `Cue_Engine` | 已存在（PF_Workbay / PF_V8_Service） | 核对发动机上表面中心上方；A 绑定 |
| `Cue_Harness` | 已存在（PF_Workbay / PF_V8_Service） | **关键**：须是近侧线束上方、不是双排包围盒中心（#201 两排之间空白）；A 绑定到首演第 3 步 |
| `Cue_Ignition1` | 未在 pf 中找到 | B 交付 1 缸点火组件上方锚点 |
| `Cue_Rail` | 未找到 | B 交付燃油轨上方锚点 |
| `Cue_Injector1` | 未找到 | B 交付 1 缸喷油器上方锚点 |
| `Tint[i]` 数组 | 待 B/D 确认 | B 确认哪些 Renderer 使用 V8Alloy（含 _Emphasis），D 填入 `StepSpec.tint` |

---

## 七、未验证结果汇总

| 编号 | 测试项 | 结果 | 原因 |
|---|---|---|---|
| 两个共用材质只亮一个（属性块） | **已过 Editor Play** | `E3HighlightTest.Run`；实际像素观感未验 |
| 中途重置撤销高亮 | **已过 Editor Play** | 移动中途 Reset + 完成后 Reset |
| 重复三轮无残留 | **已过 Editor Play** | 合成三步流程 |
| 空 Tint / null 元素 | **已过 Editor Play** | Harness 空数组；Engine [null,CubeB] |
| 界面重新启用恢复 | **已过 Editor Play** | 禁用→清零；启用→恢复 |
| Marker 指向真实 Cue、偏移 5cm | **已过 Editor Play（合成 Cue）** | 仍需在 B 真实锚点/主场景复核 |
| Marker 无碰撞体、不在命中层 | **已过结构校验** | 生成器 Validate 检查所有 Marker 子物体 Collider 数和 layer=2 |
| Cue 缺失诊断与不落世界原点 | **已过 Editor Play** | Harness Cue=null；标题保留、诊断含 Id、箭头隐藏且未移动 |
| 头显渲染观感（箭头可见性/蓝牌对比/高亮颜色） | **待测** | 无 APK/Neo3 |
| 真实 B 的 Renderer/Tint 材质槽、多材质对象 | **待测** | 主场景未绑定 |

---

## 八、GuideView.cs E3 改动速查

```
改动点一览：
L1     + using System.Collections.Generic;
L52-55 + [Header("高亮")] emphasisProperty, emphasisValue
L75-79 + _highlighted, _savedBlocks, _workBlock
L108   + ClearHighlight() (OnDisable)
L155   + ClearHighlight() (ApplyState 入口)
L211   + ApplyHighlight(s.Tint) (ShowStep 非 Busy 分支)
L246-251  SetMarker 新增 cue==null 分支
L268-349  + ApplyHighlight(), ClearHighlight(), SupportsEmphasis()
```

未改动的部分：中文文案映射、预览模式、Last 反馈计时器、LateUpdate Marker 朝向。
