# E 中文字体与字库记录

> 按项目总纲第 6 节：TextMeshPro 3.0.7（项目 manifest 与已导入包一致），A 已导入 TMP Essentials，E 自备可用中文字库并实机检查（实机读字仍待测）。
>
> **当前状态（2026-12-30，Unity 2022.3.62f3c1，编辑器批处理实际执行）**：字体已下载、许可已保存；静态 SDF 字库已生成并校验；PF_Guide 与 E_Guide 已由 Unity API 生成。

## 1. 字体与许可

| 项目 | 内容 |
|---|---|
| **字体名** | Noto Sans CJK SC Regular（思源黑体 简体中文 Regular） |
| **官方来源** | [Noto CJK Sans/OTF/SimplifiedChinese](https://github.com/notofonts/noto-cjk/tree/main/Sans/OTF/SimplifiedChinese) |
| **本次下载地址** | `https://gcore.jsdelivr.net/gh/notofonts/noto-cjk@main/Sans/OTF/SimplifiedChinese/NotoSansCJKsc-Regular.otf`（同一仓库的 jsDelivr 镜像；本次 GitHub raw 连接不稳定） |
| **已保存文件** | `Assets/Workshop/Guide/Fonts/NotoSansCJKsc-Regular.otf`，16,437,364 字节 |
| **字体 SHA-256** | `2C76254F6FC379FDDFCE0A7E84FB5385BB135D3E399294F6EEB6680D0365B74B` |
| **许可** | [SIL Open Font License 1.1](https://github.com/notofonts/noto-cjk/blob/main/Sans/LICENSE)，已保存为 `Assets/Workshop/Guide/Fonts/LICENSE.txt`（4,301 字节，SHA-256 `6A73F9541C2DE74158C0E7CF6B0A58EF774F5A780BF191F2D7EC9CC53EFE2BF2`） |
| **可否公开分发** | 是。SIL OFL 1.1 允许使用、修改、再分发，须保留版权声明与许可文本，不得单独销售字体文件本身。仓库公开时把 `LICENSE.txt` 一并提交，不要只交字体文件。 |
| **可否嵌入 APK** | 是。OFL 1.1 允许嵌入应用；本项目用的是 TMP SDF 字图子集（静态字库）。 |
| **处理记录** | 下载 OTF 与 LICENSE → 放入 `Assets/Workshop/Guide/Fonts/` → Unity 导入 → 用 `EGuideBuilder` 调用 TMP 同一套字库生成 API 生成 `WorkshopCN SDF.asset` → 保存并校验。 |

⚠️ **禁止从 `C:\Windows\Fonts` 复制任何字体**：SimSun（宋体）、SimHei（黑体）、Microsoft YaHei 等均为商业许可，不可随项目公开分发。项目现有 `LiberationSans` 不含中文，不能用来显示面板文字。

## 2. 字库的生成方式

### 2.1 已实际执行的方式（可复现）

实际生成器：`Assets/Workshop/Tests/E/Editor/EGuideBuilder.cs`（仅编辑器工具，位于 E 的测试目录）。命令：

```
Unity.exe -batchmode -quit -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.EGuideBuilder.BuildAll -logFile <日志>
```

或在 Unity 菜单：`Tools → E Guide → Rebuild All Assets`。

生成器对 TMP Font Asset 执行的操作与 Font Asset Creator 等价：

1. 从 `Assets/Workshop/Guide/Fonts/NotoSansCJKsc-Regular.otf` 载入源字体；
2. 用 `TMP_FontAsset.CreateFontAsset(font, 48, 5, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true)` 建立字库；
3. 读取 UTF-8 的 `GuideCharacters.txt`，并追加 `GuideView` 运行时全部文案（标题、忙碌、操作提示、完成反馈、诊断）及全部 `TargetId` 名称，去重去控制符后共 **183 个字符**（含空格、`_`、`-` 等 TMP 特殊字符，用于消除 Underline/Strikethrough 警告）；
4. `TryAddCharacters` 生成字图：成功，`missing=0`；
5. 设置 `AtlasPopulationMode.Static` 后保存资产与子资源（Atlas 纹理与材质）：`Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset`（约 8.5 MB，内容含 2048×2048 字图）；
6. 重新加载校验：`characterTable` 183 个，183/183 个必需字符 `HasCharacter=true`，atlasPopulationMode=Static。

> 说明：本次未手工点 Font Asset Creator 窗口，而是用 Unity 编辑器批处理调用同等的 TMP API 生成；结果就是本项目运行时使用的同一 `.asset`。人工复做时按下面 2.2 的窗口步骤也能得到等价结果。

### 2.2 人工在 Font Asset Creator 中的操作（复查/重做）

前置：A 已完成 Window → TextMeshPro → Import TMP Essential Resources；源字体已拖入 `Assets/Workshop/Guide/Fonts/`。

| 步骤 | 操作位置 | 具体动作 |
|---|---|---|
| 1 | Unity 菜单 Window → TextMeshPro → Font Asset Creator | 打开字库生成窗口 |
| 2 | Source Font File | 选择 `NotoSansCJKsc-Regular` |
| 3 | Sampling Point Size | **48** |
| 4 | Padding | **5** |
| 5 | Packing Method | **Fast**（字符不多，够用；不足再换 Optimum） |
| 6 | Atlas Resolution | **2048 × 2048** |
| 7 | Character Set | **Characters from File** |
| 8 | Character File | `Assets/Workshop/Guide/Fonts/GuideCharacters.txt` |
| 9 | Font Style / Font Weight | **Normal / Regular** |
| 10 | Render Mode | **SDFAA** |
| 11 | 点 **Generate Font Atlas** | 等生成完，看字符计数 |
| 12 | 检查结果 | "Characters in Atlas" 应与文件中的唯一字符数一致（当前 183） |
| 13 | 点 **Save** / Save As | 保存为 `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset` |

> 手工窗口只会读取 `GuideCharacters.txt` 中的字符；如果手工生成，需确保字符文件已包含后来加入的“正在准备/请等待流程就绪”、诊断文案（定位标记缺失…)所需汉字，以及 `_`、`-`。这些字当前已在文件中，且生成器还会自动补齐运行期字符串。

### 2.3 缺字检查

| 检查项 | 方法 | 结果 |
|---|---|---|
| 字符数 183/183，missing=0 | 生成器 `TryAddCharacters` 日志 | **已过** |
| 静态字库可重新加载 | `AssetDatabase.LoadAssetAtPath` 后读取 characterTable | **已过**（183） |
| 字图 2048×2048、模式 Static | 资产属性检查 | **已过** |
| 全部运行时文案均有字形（含初始化、诊断、枚举名） | Editor Play 探针 `EGuidePreviewProbe` 运行期 `HasCharacter` | **已过** |
| 重点字：擎、缸、轨、喷、握、置、束、油、器、燃、牌 | `HasCharacter` 全覆盖 | **已过**（静态字库） |
| TMP Console 无缺字/特殊字符警告 | Editor Play 日志搜索 | **已过**（补齐 `_`、`-` 后无 "not available in font asset" 警告） |
| PICO Neo3 双眼读字 | 构建 APK 后戴机 | **待测** |
| 编辑器中实际渲染的方框检查 | Play 预览（已完成状态与文本探针） | 文本内容已校验；实际像素/字体观感仍需人工在 Game 视图或头显确认 |

### 图集容量与增改文案

- 当前所需唯一字符 183 个，2048×2048 字图 48pt SDFAA 余量充足。
- 改文案后：更新 `GuideCharacters.txt`（或依赖生成器自动追加 `GuideView` 常量文案）→ 重新运行 `Tools → E Guide → Rebuild All Assets`，或按 2.2 手工重生成；再跑预览 Play 测试查缺字。
- 若大幅增加超出容量：先看缺字数量，少量可改 Packing 或调 Padding；大量再升到 4096×4096 或做 Fallback。

## 3. 保存路径

```
Assets/Workshop/Guide/Fonts/
  ├── NotoSansCJKsc-Regular.otf          ← 源字体（随项目提交以复现；约 16 MB）
  ├── NotoSansCJKsc-Regular.otf.meta
  ├── LICENSE.txt                        ← SIL OFL 1.1 许可全文（随项目提交）
  ├── LICENSE.txt.meta
  ├── GuideCharacters.txt                ← UTF-8 字符清单（当前 183 个唯一字符所需）
  ├── GuideCharacters.txt.meta
  ├── WorkshopCN SDF.asset               ← 运行时静态 TMP 字库（含 Atlas/Material 子资源）
  └── WorkshopCN SDF.asset.meta
```

⚠️ 字体与字库较大，提交前请 A 确认仓库存储策略（Git LFS 可选）。运行时依赖是 `WorkshopCN SDF.asset`；`NotoSansCJKsc-Regular.otf` 只在编辑器生成字库时使用，但保留源文件便于复现与核查许可。

## 4. 许可与合规提醒

- 本仓库只应包含 Noto Sans CJK 的原始文件与 OFL 文本，不放任何系统字体。
- 如后续替换字体，请在本文记录：字体名、获取 URL、文件哈希、许可类型、许可文件路径，并确认允许随公开仓库分发与嵌入 APK。
- E 不是字体版权方，最终提交前请 A/B 按课程要求复核公开范围。
