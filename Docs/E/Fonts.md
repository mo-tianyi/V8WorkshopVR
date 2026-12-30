# E 中文字体与字库记录

> 按项目总纲第 6 节：TextMeshPro 3.0.7，A 导入 TMP Essentials，E 自备可用中文字库并实机检查。

## 1. 推荐字体与许可

| 项目 | 内容 |
|---|---|
| **字体名** | Noto Sans CJK SC Regular（思源黑体 简体中文 Regular） |
| **下载地址** | [Noto CJK Sans/OTF/SimplifiedChinese](https://github.com/notofonts/noto-cjk/tree/main/Sans/OTF/SimplifiedChinese) |
| **直接文件** | `NotoSansCJKsc-Regular.otf`（约 15 MB，覆盖所有简体常用字） |
| **许可文件** | [SIL Open Font License 1.1](https://github.com/notofonts/noto-cjk/blob/main/Sans/LICENSE) |
| **可否公开分发** | ✅ 是。SIL OFL 1.1 允许商用、修改、再分发，仅要求保留版权声明且不得单独销售字体文件。 |
| **可否嵌入 APK** | ✅ 是。SIL OFL 1.1 允许嵌入文档和应用，包括静态字库子集（本项目用法）。 |
| **处理记录** | 下载 `NotoSansCJKsc-Regular.otf` → 放入 `Assets/Workshop/Guide/Fonts/` → 在 Font Asset Creator 生成 SDF 字图 → 保存为 `WorkshopCN SDF.asset`。 |

⚠️ **禁止从 `C:\Windows\Fonts` 复制任何字体**：SimSun（宋体）、SimHei（黑体）、Microsoft YaHei 等均为商业许可，不可随项目公开分发。

## 2. Font Asset Creator 操作步骤

### 前置条件
- 确认 A 已在 Window → TextMeshPro → Import TMP Essential Resources 完成导入。
- 将下载的 `NotoSansCJKsc-Regular.otf` 拖入 `Assets/Workshop/Guide/Fonts/`。

### 逐步操作

| 步骤 | 操作位置 | 具体动作 |
|---|---|---|
| 1 | Unity 菜单 Window → TextMeshPro → Font Asset Creator | 打开字库生成窗口 |
| 2 | Source Font File | 点击 ⦿ 选择刚导入的 `NotoSansCJKsc-Regular` |
| 3 | Sampling Point Size | 设为 **48**（Auto SDF 模式，点大小影响边缘精度） |
| 4 | Padding | 保持默认 **5**（给 SDF 边缘留空间，避免笔画粘连） |
| 5 | Packing Method | 选 **Fast**（字符少时足够；若缺字再换 Optimum） |
| 6 | Atlas Resolution | 先试 **2048 × 2048**（所需 70+ 字完全容纳） |
| 7 | Character Set | 下拉选 **Characters from File** |
| 8 | Character File | 点击 ⦿ 选 `Assets/Workshop/Guide/Fonts/GuideCharacters.txt` |
| 9 | Font Style | 保持 **Normal**，Font Weight 保持 **Regular** |
| 10 | Render Mode | 选 **SDFAA**（推荐用于 World Space 清晰显示） |
| 11 | 点击 **Generate Font Atlas** | 等待生成，观察左下角字符计数 |
| 12 | 检查结果 | 确认 "Characters in file: XX" 和 "Characters in Atlas: XX" 数字一致 |
| 13 | 点击 **Save** | 保存为 `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset` |

### 生成后验证
1. 在 Font Asset 的 Inspector 中展开 Character Table，检查是否有 **方框字符**（Missing Character Glyph）。
2. 重点关注这些在常规字库中容易遗漏的字：**擎、缸、轨、喷、握、束、油、器、燃、牌**。
3. 打开 Window → TextMeshPro → Font Asset Creator 底部 Character List，确认每字符均有纹理坐标且 Preview 可见。

### 图集大小判断
- 当前 `GuideCharacters.txt` 含约 70 个字符。
- 2048×2048、SDF 48pt 下每个字符约 80×80 像素，容纳 600+ 字符。
- 若后期增改文案超出容量，先在当前字图中搜索缺字：
  - 若缺 1–2 字：调整 Padding 或改用 Optimum Packing。
  - 若大量缺字：升级到 4096×4096（PICO Neo3 支持），或建 Fallback Font Asset。

### 备选字体
若 Noto Sans CJK 下载困难或文件过大（15 MB OTF），可改用只含简体常用字的 **Noto Sans SC**（约 5 MB）：
- 下载：[Google Fonts - Noto Sans SC](https://fonts.google.com/noto/specimen/Noto+Sans+SC)
- 许可同为 SIL OFL 1.1，字符覆盖 GB2312 一级字库，完全满足本项目的 70 字需求。

## 3. 字库保存路径

```
Assets/Workshop/Guide/Fonts/
  ├── NotoSansCJKsc-Regular.otf          ← 源字体（不随 APK 构建，仅编辑用）
  ├── GuideCharacters.txt                ← 字符清单（UTF-8）
  ├── WorkshopCN SDF.asset               ← TMP Font Asset（SDF 字图，随构建）
  └── LICENSE.txt                        ← SIL OFL 1.1 许可全文（从字体仓库复制）
```

⚠️ `NotoSansCJKsc-Regular.otf` 可能较大（15 MB），确认 `.gitignore` 或 Git LFS 规则后提交。字图 `.asset` 文件才是运行时依赖。

## 4. 缺字检查记录

**检查时间**：Font Asset Creator 生成后立即进行。

| 检查项 | 方法 | 结果 |
|---|---|---|
| Characters in File vs in Atlas 一致 | Font Asset Creator 底部计数对比 | ___/___ |
| "擎" 可渲染 | Character Table 中查找，Preview 可见 | 待查 |
| "缸" 可渲染 | 同 | 待查 |
| "轨" 可渲染 | 同 | 待查 |
| "喷" 可渲染 | 同 | 待查 |
| "握" 可渲染 | 同 | 待查 |
| "束" 可渲染 | 同 | 待查 |
| "油" 可渲染 | 同 | 待查 |
| "器" 可渲染 | 同 | 待查 |
| "燃" 可渲染 | 同 | 待查 |
| "牌" 可渲染 | 同 | 待查 |
| TMP Text 组件引用 WorkshopCN SDF 后无 Console 警告 | E_Guide 场景 Play | 待查 |

> E 手册 3.1 要求："在 E_Guide 里依次预览全部文字，检查 Console 缺字警告。重点看'擎、缸、轨、喷、握、置、束、油、器'。"