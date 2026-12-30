# E3 验证文档｜箭头定位与材质高亮

> E3 阶段：只在 `Assets/Workshop/Guide/` 和 `Assets/Workshop/Tests/E/` 工作。
> 不改他人资源，不提交，不推送。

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
| `active=true, cue=null` | 隐藏 Marker | 隐藏 Marker，HintText 显示 "定位标记缺失，请检查场景配置" |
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

| 步骤 | 操作 | 预期 |
|---|---|---|
| H01 | 选中 PF_Guide → GuideView → 把 `CubeA` 的 MeshRenderer 拖入一个临时 `Tint[]` 测试 | — |
| H02 | 实际：由于 GuideView.Tint 由 D 的 GuideState 提供，编辑器不便手动填入 → 见 §三(3.5) 手工验证步骤 |
| H03 | 修改 emphasisValue 为 0.0 → Play | 两个 Cube 颜色不变 |
| H04 | emphasisValue 改为 0.65 | 仅 CubeA 变色（若 shader 支持），CubeB 不变 |

### 3.4 测试：中途重置

| 步骤 | 操作 | 预期 |
|---|---|---|
| H10 | 在完成一轮三步后（Harness 高亮中）→ 选 Reset | 高亮立即撤销，颜色恢复 |
| H11 | 再完成一轮 | 新的 Tint 正确高亮 |

### 3.5 无法在 Unity 中直接操作时的纯手工验证步骤

> 当你无法拖拽 Tint 数组或 D 的 WorkshopFlow 时，用以下步骤在 Inspector 中逐项确认。

| 步骤 | 操作 | 验证点 |
|---|---|---|
| M01 | 选中挂有 GuideView 的 GameObject | Inspector 中可见 `Emphasis Property = "_Emphasis"`，`Emphasis Value = 0.65` |
| M02 | 把 `emphasisValue` 拖到 0 | 确认 `ApplyHighlight` 会因 `<= 0` 直接返回（代码第 `if (emphasisValue <= 0f) return`） |
| M03 | 检查 `_highlighted`、`_savedBlocks`、`_workBlock` 字段 | 仅在运行时通过 Debug Inspector 可见；非运行时为 null/空 |
| M04 | OnDisable 后 | `ClearHighlight()` 被调用（可通过在 OnDisable 设断点或加 `Debug.Log` 确认） |
| M05 | 在 PF_Guide 的 Marker 子物体上检查 | **无一** Collider 组件（BoxCollider / SphereCollider / MeshCollider 全部移除） |

### 3.6 无法运行时验证的行为（需等 D/B）

| 测试项 | 阻塞 | 手工确认方式 |
|---|---|---|
| 两个共用材质只亮一个 | 需 D 的 Tint 数组 + V8Alloy | 检查 `ApplyHighlight` 代码逻辑，每个 Renderer 独立操作 MaterialPropertyBlock |
| 重复三轮无残留 | 需 D 流程 | 检查 `ClearHighlight` 代码：`_highlighted` 和 `_savedBlocks` 在每次调用后清空 |
| 空 Tint 不崩溃 | 需 D 传空数组 | 检查 `ApplyHighlight` 入口：`if (tints == null || tints.Length == 0) return` |
| 界面重新启用 | 需完整场景 | 检查 `OnEnable` → `ApplyState(flow.Current)` → 若 Current.Tint 有效则重新高亮 |
| Renderer 被销毁不崩溃 | 需运行时销毁 | 检查 `TryApplyEmphasis` 等效逻辑：`if (!r) continue`（Unity null 传播检测已销毁对象） |
| 材质无 _Emphasis 不崩溃 | 需实测 | 检查 `if (mat == null || !mat.HasProperty(emphasisProperty)) continue` |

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
| Cue == null 且 active=true | Marker **隐藏**，HintText 显示 "定位标记缺失，请检查场景配置" |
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
| `ResetSign` 上的命中 | A 在 ResetSign 根上挂 C 的 `Hit_Reset`（或 `WorkshopTarget(id=Reset)`） |
| `emphasisProperty` | 保持默认 `"_Emphasis"`（与 V8Alloy.shader 一致） |
| `emphasisValue` | 先保持 0.65，头显中调对比度后再定 |

---

## 六、B 需调整的锚点

| 锚点 | 当前状态 | B 需做的调整 |
|---|---|---|
| `Cue_Hood` | 待 B 创建 | 放在车盖前沿上方 3–6 cm，不穿入盖板 |
| `Cue_Engine` | 待 B 创建 | 放在发动机顶面中心上方 3–6 cm |
| `Cue_Harness` | 待 B 创建 | **关键**：放在近侧线束的上方，不是双排包围盒中心（#201 两排之间是空白） |
| `Cue_Ignition1` | 待 B 创建 | 1 缸点火组件上方 |
| `Cue_Rail` | 待 B 创建 | 燃油轨上方 |
| `Cue_Injector1` | 待 B 创建 | 1 缸喷油器上方 |
| `Tint[i]` 数组 | 待 B/D 确认 | B 确认哪些 Renderer 使用 V8Alloy（含 _Emphasis），D 填入 `StepSpec.tint` |

---

## 七、未验证结果汇总

| 编号 | 测试项 | 结果 | 原因 |
|---|---|---|---|
| H01–H04 | 两个共用材质只亮一个 | **待测** | 需 V8Alloy shader 或替代 shader |
| H10–H11 | 中途重置撤销高亮 | **待测** | 需 D 的 WorkshopFlow |
| M01–M05 | Inspector 手工检查 | **待测** | 需打开 Unity 项目 |
| 3.6 表格 | 空 Tint / 重启用 / 销毁 Renderer | **待测** | 需运行时环境 |
| 4.1 | Marker 指向真实 Cue | **待测** | 需 B 交付 Cue 锚点 |
| 4.3 | Marker 无碰撞体 | **待测** | 需检查 PF_Guide 实例 |
| 重复三轮无残留绿发动机 | **待测** | 需完整流程 |
| 托盘中无残留旧箭头 | **待测** | 需完整流程 + B 模型 |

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