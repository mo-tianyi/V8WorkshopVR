# E 贡献记录

> GitHub 账号：【填写本人账号】　角色：E，负责中文提示与定位
>
> 项目：`V8WorkshopVR`，Unity 2022.3.62f3c1
>
> 阶段：E1（字库+面板）✅ → E2（对接 D 流程状态）✅ → E3（箭头+高亮）✅ → E4（验收材料）✅

---

## 核心改动

### E1：中文工位面板和重置牌
- [`Assets/Workshop/Guide/GuideView.cs`](Assets/Workshop/Guide/GuideView.cs) — 引导界面控制器，静态预览模式可独立演示六步→完成→复位
- [`Assets/Workshop/Guide/Fonts/GuideCharacters.txt`](Assets/Workshop/Guide/Fonts/GuideCharacters.txt) — 全部中文字符清单（70+ 字符）
- [`Assets/Workshop/Guide/PF_Guide_Build_Steps.md`](Assets/Workshop/Guide/PF_Guide_Build_Steps.md) — PF_Guide 预制件六层搭建步骤
- [`Assets/Workshop/Tests/E/E_Guide_Build_Steps.md`](Assets/Workshop/Tests/E/E_Guide_Build_Steps.md) — 测试场景 + 头显读字检查步骤
- [`Docs/E/Fonts.md`](Docs/E/Fonts.md) — 字体许可、Font Asset Creator 操作步骤

### E2：界面跟随流程状态
- `GuideView.cs`：严格对照 D 的 `GuideState` 轨迹，OnEnable 订阅 + 即时读 `flow.Current`，OnDisable 解绑
- Total=0 不显示 0/0；Busy 显示"正在…"；Last 仅用于 2.5 秒短反馈；Done 收起箭头提示重置牌；复位清所有旧计时
- 三步/六步状态到中文文案的完整映射，见 [`Docs/E/E2_Verification.md`](Docs/E/E2_Verification.md)

### E3：箭头定位与材质高亮
- MaterialPropertyBlock 高亮系统（`ApplyHighlight` / `ClearHighlight`），对标 `V8Alloy._Emphasis`
- 容错：null 数组、已销毁 Renderer、材质无属性、多材质对象均安全跳过
- SetMarker：Cue=null 时隐藏箭头并显示诊断提示，绝不放到世界原点
- 状态机集成：每次 `ApplyState` 入口清高亮，Busy 保留名称，OnDisable 还原
- 验证文档见 [`Docs/E/E3_Verification.md`](Docs/E/E3_Verification.md)

### E4：验收记录与演示材料
- [`Docs/E/QA.md`](Docs/E/QA.md) — E01–E12 + H01–H10 测试表，按阻塞程度三级排序
- [`Docs/E/Demo.md`](Docs/E/Demo.md) — 90 秒演示讲稿，操作者/E 口播分离，隐私审核清单

## 本人 commit

- [查看本人核心改动](https://github.com/OWNER/V8WorkshopVR/commit/实际完整SHA)
- [查看本人合并请求](https://github.com/OWNER/V8WorkshopVR/pull/实际编号)

## 复现步骤

### 静态预览（不依赖 D/B）
1. 打开 `Assets/Workshop/Tests/E/E_Guide.unity`（需先在 Unity 中按 `E_Guide_Build_Steps.md` 创建）
2. 进入 Play Mode，观察 Panel 自动轮播或右键 GuideView → E/预览 菜单切换状态
3. 验证六步→完成→复位→初始化的 9 个状态及中文文案

### 联调测试（D 接口就绪后）
1. 在主场景 Workshop.unity 中，A 将 `WorkshopFlow` 实例拖入 `GuideView.flow`
2. 关闭 Preview Auto Play，配置三步 steps
3. Play → 执行 `TrySelect` 逐步骤验证文字切换和高亮

## 已验证

| 项目 | 环境 | 结果 |
|---|---|---|
| D 类型兼容性 | 静态比对 | ✅ GuideView.cs 引用的 TargetId/GuideState/WorkshopFlow 与 D 的实际类型完全一致 |
| V8Alloy._Emphasis 可用 | 静态检查 | ✅ `V8Alloy.shader` L4 声明 `_Emphasis("Guide emphasis",Range(0,1))=0` |
| TMP Essentials 已导入 | 文件检查 | ✅ `LiberationSans SDF.asset` 等存在于 `Assets/TextMesh Pro/Resources/` |
| 所有文件已迁入项目 | 文件检查 | ✅ 4 个源文件 + 6 个文档文件均在正确位置 |

## 尚未验证

| 项目 | 阻塞条件 |
|---|---|
| 编辑器自动轮播预览 | 需在 Unity 中搭建 E_Guide 场景和 PF_Guide Prefab |
| Font Asset Creator 生成 SDF 中文字库 | 需下载 NotoSansCJKsc-Regular.otf 并执行 Font Asset Creator |
| 真实 GuideState 驱动联调 | 需 D 的 WorkshopFlow 实例 + B 的 step 配置 |
| Marker 跟随 Cue 位置 | 需 B 创建 Cue_Hood 等 6 个锚点 |
| 材质高亮运行时效果 | 需 B 的 Renderer 填入 Tint 数组 |
| PICO Neo3 双眼读字 | 需 A 构建 APK + 真机 |

## 文件清单

```
Assets/Workshop/Guide/
  GuideView.cs              ← E1+E2+E3
  PF_Guide_Build_Steps.md   ← E1
  Fonts/
    GuideCharacters.txt      ← E1
    (NotoSansCJKsc-Regular.otf → 待下载)
    (WorkshopCN SDF.asset    → 待 Font Asset Creator 生成)

Assets/Workshop/Tests/E/
  E_Guide_Build_Steps.md    ← E1+E2

Docs/E/
  Contribution.md           ← 本文件
  Fonts.md                  ← E1
  E2_Verification.md        ← E2
  E3_Verification.md        ← E3
  QA.md                     ← E4
  Demo.md                   ← E4
```

---

## 待人工完成的动作（按优先级）

### 🔴 今天就做（E 独立完成，不等任何人）
1. 下载 `NotoSansCJKsc-Regular.otf` → 放入 `Assets/Workshop/Guide/Fonts/`
2. Font Asset Creator 生成 `WorkshopCN SDF.asset`
3. 在 Unity 中按 `PF_Guide_Build_Steps.md` 搭建 PF_Guide Prefab
4. 按 `E_Guide_Build_Steps.md` 创建 E_Guide.unity 测试场景
5. Play 验证 9 个预览状态的文字

### 🟡 D 合入后
6. 在主场景中，A 把 WorkshopFlow 拖入 GuideView.flow 字段
7. 关闭 Preview Auto Play，执行联调测试

### 🟢 等 B 交付
8. 6 个 Cue 锚点就位后验证 Marker 定位
9. Tint 数组有值后验证材质高亮

### 🔵 首演前
10. APK 构建后执行真机读字检查（H01–H10）
11. 录制真机全程 → 填入 QA.md 和隐私审核