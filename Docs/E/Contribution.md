# E 贡献记录

> GitHub 账号：【填写本人账号】　角色：E，负责中文提示与定位
>
> 项目：`V8WorkshopVR`，Unity 2022.3.62f3c1
>
> 阶段：E1（字库+面板）✅ → E2（对接 D 流程状态）✅ → E3（箭头+高亮）✅ → E4（验收材料）✅
> **提交状态（2026-12-30）**：已提交并推送 `feat/e-guide`（`15d1416`、`9b32397`），
> 已通过 PR #13 以合并提交 `c4192cd` 合入 `main`。本地工作区另有非 E 的未跟踪文件，未纳入本次提交。

---

## 核心改动

### E1：中文工位面板和重置牌
- `Assets/Workshop/Guide/GuideView.cs` — 引导界面控制器（订阅/中文映射/箭头定位/高亮）
- `Assets/Workshop/Guide/Fonts/GuideCharacters.txt` — 全部中文字符清单（当前 183 个必需唯一字符，含数字、符号、空格）
- `Assets/Workshop/Guide/Fonts/NotoSansCJKsc-Regular.otf` + `LICENSE.txt` — Noto Sans CJK SC Regular，SIL OFL 1.1，已保存并记录哈希
- `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset` — Static TMP SDF 字库，183/183 字符，Atlas 2048×2048
- `Assets/Workshop/Guide/PF_Guide.prefab` + `Materials/M_Marker.mat`、`M_ResetSign.mat` — 由 Unity API 生成
- `Assets/Workshop/Guide/PF_Guide_Build_Steps.md` — 预制件搭建步骤（§0 记录实际生成结构）
- `Assets/Workshop/Tests/E/E_Guide.unity` — 静态预览测试场景
- `Assets/Workshop/Tests/E/E_Guide_Build_Steps.md` — 场景步骤 + 头显读字 H01–H12
- `Docs/E/Fonts.md` — 字体许可、实际生成记录、Font Asset Creator 手动步骤、缺字检查

### E2：界面跟随流程状态
- `GuideView.cs`：严格对照 D 的 `GuideState` 轨迹，OnEnable 订阅 + 即时读 `flow.Current`，OnDisable 解绑并清计时/高亮
- Total=0 不显示 0/0；Busy 显示"正在…"；Last 仅用于 2.5 秒短反馈；Done 收起箭头提示重置牌；复位清所有旧计时
- 三步/六步状态到中文文案的完整映射，见 `Docs/E/E2_Verification.md`

### E3：箭头定位与材质高亮
- MaterialPropertyBlock 高亮系统（`ApplyHighlight` / `ClearHighlight`）+ 复用工作块，不修改 sharedMaterial
- 容错：null 数组、null 元素、已销毁 Renderer、材质无属性均安全跳过
- `ShowStep` 在 Cue=null 时保留中文标题并显示含 Id 的诊断提示；Marker 隐藏且不会移到世界原点
- Marker 三维向下箭头（Pole/WingL/WingR），无碰撞体、在 Ignore Raycast 层
- 验证文档见 `Docs/E/E3_Verification.md`

### E4：验收记录与演示材料
- `Docs/E/QA.md` — E01–E12 + H01–H10 测试表，按阻塞程度三级排序
- `Docs/E/Demo.md` — 90 秒三步/六步演示讲稿（注明目前仅 Editor 可演示），口播/操作者分离，隐私审核
- `Docs/E/E_TestEvidence.md` — 2026-12-30 实际执行证据与边界

## 本人 commit

- [查看本人首次面板/字库提交 15d1416](https://github.com/mo-tianyi/V8WorkshopVR/commit/15d141632cd9ed56c4e59d4c0efcd1f9632aafe4)
- [查看本人核心改动 9b32397](https://github.com/mo-tianyi/V8WorkshopVR/commit/9b3239701815270b2864fe508080f7f895b2fe68)
- [查看本人合并请求 PR #13](https://github.com/mo-tianyi/V8WorkshopVR/pull/13)
- [查看合并提交 c4192cd](https://github.com/mo-tianyi/V8WorkshopVR/commit/c4192cdb3ac01888d64430750a987b08fc0758ea)

## 复现步骤

### 重新生成资源
```
Unity.exe -batchmode -quit -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.EGuideBuilder.BuildAll -logFile <日志>
```
或在 Unity 菜单 `Tools → E Guide → Rebuild All Assets`。
生成器读取 GuideFonts + GuideCharacters.txt，生成静态 SDF 字库、PF_Guide.prefab、E_Guide.unity，并自动校验结构。

### 静态预览（不依赖 D）
1. 打开 `Assets/Workshop/Tests/E/E_Guide.unity`（已生成）
2. 进入 Play Mode，观察自动轮播；或右键 GuideView → `E/预览` 菜单切换
3. 验证六步→完成→复位→初始化共 9 个状态及文案
4. 自动复跑（由探针在 Play 内退出）：
```
Unity.exe -batchmode -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.EGuidePreviewPlayTest.Run -logFile <日志>
```

### 联调测试（合成三步已自动执行；主场景仍待 A）
1. A 在主场景 `Workshop.unity` 中把 `WorkshopFlow` 实例拖入 `GuideView.flow`
2. 关闭 Preview Auto Play，配置真实 steps
3. Play → 执行 `TrySelect` 逐步骤验证文字切换和高亮
4. 已执行（临时场景，不保存）：
```
Unity.exe -batchmode -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.E3HighlightTest.Run -logFile <日志>
```
→ `RESULT=PASS`

## 已验证（截至 2026-12-30，全部是 Editor 层）

| 项目 | 环境 | 结果 |
|---|---|---|
| D 类型兼容性 | 静态比对 | GuideView 引用的 TargetId/GuideState/WorkshopFlow 与 D 实际声明一致 |
| V8Alloy._Emphasis 可用 | 文件检查 | `V8Alloy.shader` 声明 `_Emphasis("Guide emphasis",Range(0,1))=0` |
| TMP Essentials 已导入 | 文件检查 | LiberationSans SDF 等存在于 `Assets/TextMesh Pro/Resources/` |
| 字体与许可 | 下载/哈希 | Noto Sans CJK SC Regular 16,437,364B；LICENSE.txt 为 SIL OFL 1.1；哈希见 Fonts.md |
| 静态 SDF 字库 | 编辑器批处理 | 183/183 字符，missing=0，Atlas 2048×2048，Static，重载通过 |
| PF_Guide / E_Guide | Unity API + 结构校验 | Canvas 900×270 scale 0.0008；三文本指向字库且无 Raycast；Marker 无 Collider/layer2；ResetSign 仅 Plate 碰撞且无脚本 |
| 预览九状态 | Editor Play（批处理） | RESULT=PASS，逐状态文本核对；见 E_TestEvidence.md |
| D 合成三步联调 | Editor Play（批处理） | RESULT=PASS：Busy/Last/Done/Reset、移动中途 Reset、三轮、空 Tint、null、界面禁用/再启用 |
| 高亮属性块 | Editor Play（批处理） | 两个共用材质方块仅 Tint 目标 `_Emphasis=0.65`，sharedMaterial 保持 0；见 E3_Verification.md |

## 尚未验证（不能标通过）

| 项目 | 阻塞条件 |
|---|---|
| A 主场景真实绑定（flow、真实 Cue/Tint、Reset 命中） | 主场景尚未接 GuideView |
| B 后三件 Cue（Ignition1/Rail/Injector1） | B 现有预制件只见 Cue_Hood/Cue_Engine/Cue_Harness |
| D 的 Total=0 无效配置显示 | 合成流程未构造空 steps |
| 真实 B Renderer/材质槽/多材质对象 | 需 A/B 绑定后验证 |
| Renderer 被销毁、材质无 `_Emphasis`、原始属性块含其他属性 | 代码已处理，未运行测试 |
| 最长行在 UI 框内的截断 | 需人工在 Game 视图 + 头显 |
| 头显渲染观感（箭头、蓝牌、高亮颜色） | 需人工 Game 视图 + 头显 |
| APK 构建/安装/真机启动 | A 尚未产出 APK |
| PICO Neo3 双眼读字 H01–H10、全部 HMD 条目 | 需 APK + 共用 Neo3 |

> 说明：Unity 批量导入时自动生成了若干非 E 文件（例如 `Assets/Samples*.meta`、`Assets/Resources/PXR_SDKSettingAsset.asset` 等未跟踪文件），它们不是 E 的成果；E 提交时只 add `Assets/Workshop/Guide/`、`Assets/Workshop/Tests/E/`、`Docs/E/` 及相应 `.meta`。

## 文件清单

```
Assets/Workshop/Guide/
  GuideView.cs
  PF_Guide.prefab
  PF_Guide_Build_Steps.md
  Materials/M_Marker.mat, M_ResetSign.mat
  Fonts/
    GuideCharacters.txt
    NotoSansCJKsc-Regular.otf
    LICENSE.txt
    WorkshopCN SDF.asset

Assets/Workshop/Tests/E/
  E_Guide.unity
  E_Guide_Build_Steps.md
  Editor/EGuideBuilder.cs
  Editor/EGuidePreviewPlayTest.cs
  Editor/E3HighlightTest.cs
  EGuidePreviewProbe.cs
  E3HighlightProbe.cs
  Materials/M_Ground.mat, M_E3Shared.mat

Docs/E/
  Contribution.md
  Fonts.md
  E2_Verification.md
  E3_Verification.md
  QA.md
  Demo.md
  E_TestEvidence.md
```

## 待人工/他组完成

### E
1. 在 Unity 中打开 E_Guide / PF_Guide 做人工画面复查（最长行截断、箭头是否被挡）；
2. 等 A 出 APK 后做头显读字 H01–H10；
3. 提交时只 add 自己的目录和 `.meta`，不要混入 Samples/PXR 文件；
4. 已完成首轮提交、PR #13 与合并；后续改动另开分支并引用新的 PR。

### A
- 主场景放 PF_Guide 实例，把同一个 `WorkshopFlow` 拖入 `flow`，关闭 Preview Auto Play；
- 在 ResetSign 上接入 C 的命中（如 WorkshopTarget id=Reset），不改源 Prefab 的公共绑定。

### B
- 核对 `Cue_Hood/Cue_Engine/Cue_Harness`（近侧锚点）；交付/确认后三件 Cue；
- 确认 `StepSpec.tint` 指向的 Renderer 使用带 `_Emphasis` 的材质槽。

### 首演前
- A 构建 APK 并安装到共用 Neo3；
- E 执行 H01–H10、录制真机全过程、填写 QA.md 与隐私审核。
