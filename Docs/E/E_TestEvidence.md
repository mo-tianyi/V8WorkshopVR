# E 阶段实测证据（2026-12-30）

- **环境**：Unity 2022.3.62f3c1，Windows，编辑器批处理（`-batchmode`）中的 Editor Play 模式。TextMeshPro 3.0.7。Built-in 渲染管线。
- **范围**：仅编辑器内实际执行；**没有** APK 构建、安装、设备启动或 PICO Neo3 头显佩戴记录。
- **Git**：已提交并推送 `feat/e-guide`（`15d1416`、`9b32397`），通过 PR #13 合并入 `main`（合并提交 `c4192cd`）。

## 1. 资源生成与校验（`EGuideBuilder.BuildAll`）

命令（相对项目根）：

```
Unity.exe -batchmode -quit -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.EGuideBuilder.BuildAll -logFile <日志>
```

最后一次实际运行结果：进程退出码 **0**，日志关键行：

```
[EGuideBuilder] 所需字符数=183
[EGuideBuilder] TryAddCharacters=True missing=0 missingChars=[]
[EGuideBuilder] 字库已保存：Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset；glyph=183；atlas=2048x2048
[EGuideBuilder] Prefab 已保存：Assets/Workshop/Guide/PF_Guide.prefab
[EGuideBuilder] 测试场景已保存：Assets/Workshop/Tests/E/E_Guide.unity
[EGuideBuilder] 字库覆盖校验通过：183/183；atlasPopulationMode=Static；atlas=2048x2048
[EGuideBuilder] Prefab 结构校验通过：Canvas 900x270（scale 0.0008）、三文本无 Raycast、Marker 无碰撞体、ResetSign 保留 Plate 碰撞体且无脚本。
[EGuideBuilder] 场景校验通过：Assets/Workshop/Tests/E/E_Guide.unity
[EGuideBuilder] BUILD_COMPLETE
```

生成物（均已在磁盘上）：
- `Assets/Workshop/Guide/Fonts/WorkshopCN SDF.asset`（Static，2048×2048，183 字形）
- `Assets/Workshop/Guide/PF_Guide.prefab`、`Materials/M_Marker.mat`、`Materials/M_ResetSign.mat`
- `Assets/Workshop/Tests/E/E_Guide.unity`、`Materials/M_Ground.mat`
- `Assets/Workshop/Tests/E/Editor/EGuideBuilder.cs`（可重复生成器）

## 2. 预览状态机 Play 测试（`EGuidePreviewPlayTest.Run`）

命令（相对项目根，不加 `-quit`，由测试调用 `EditorApplication.Exit` 结束）：

```
Unity.exe -batchmode -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.EGuidePreviewPlayTest.Run -logFile <日志>
```

实际运行：退出码 **0**，`[EPreviewTest] RESULT=PASS`。探针 `EGuidePreviewProbe` 加速间隔 0.5s（仅内存，不保存场景），实际记录并核对的状态：

| 状态 | StepText | TitleText | HintText（捕获时） |
|---|---|---|---|
| 0 | 1/6 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 |
| 1 | 2/6 | 取出 V8 发动机总成 | 引擎盖已打开（Last 短反馈） |
| 2 | 3/6 | 拆下点火线束总成 | 发动机已落在工作台 |
| 3 | 4/6 | 拆下 1 缸点火组件 | 点火线束总成已放入 1 号格 |
| 4 | 5/6 | 拆下燃油轨及油管总成 | 1 缸点火组件已放入 2 号格 |
| 5 | 6/6 | 拆下 1 缸喷油器 | 燃油轨及油管总成已放入 3 号格 |
| 6 | 6/6 | 本轮拆卸完成 | 1 缸喷油器已放入 4 号格 ↵ 瞄准蓝色重置牌，再按一次侧握键 |
| 7 | 1/6 | 打开引擎盖 | 瞄准前沿箭头，按右手侧握键 |
| 8 | （空） | 正在准备 | 请等待流程就绪 |
| →0 | 1/6 | 打开引擎盖 | 完整循环回到状态 0 |

另外确认：运行期字库覆盖全部所需文案字符；`atlasPopulationMode=Static`；日志中没有 `not available in font asset` 缺字警告（通过把 `_`、`-` 加入字符集消除 Underline/Strikethrough 警告）。

## 3. E3 高亮与定位 Play 测试（`E3HighlightTest.Run`）

命令：

```
Unity.exe -batchmode -accept-apiupdate -projectPath <项目根> ^
  -executeMethod WorkshopVR.EditorTools.E3HighlightTest.Run -logFile <日志>
```

实际运行：退出码 **0**，`[E3HighlightTest] RESULT=PASS`。测试用临时场景（不保存）：
- 两个 Cube（CubeA/CubeB）共用 `Assets/Workshop/Tests/E/Materials/M_E3Shared.mat`，Shader=`WorkshopB/V8 Alloy`（含 `_Emphasis`）；
- D 的真实 `WorkshopFlow`，三步：Hood（Tint=[CubeA]，cue=Cue0）、Engine（Tint=[null, CubeB]，cue=Cue1）、Harness（Tint=[]，cue=null，用于空 Tint 与缺锚点）；seconds 1.0/0.4/0.3；
- `PF_Guide.prefab` 实例的 GuideView.flow 指向该 flow；探针读取每个 Renderer 的 MaterialPropertyBlock `_Emphasis`、文本、Marker active/position；`feedbackDuration=0.4s`（加速）。

通过的关键断言：
1. 初始 Hood/1：1/3、打开引擎盖、操作提示；Marker 位于 Cue0 上方 5cm；CubeA `_Emphasis=0.65`、CubeB=0；两个 Renderer 共享同一材质；`sharedMaterial._Emphasis` 仍为 0。
2. GuideView 禁用：高亮清零；重新启用：立即恢复当前状态文字、Marker 与仅 CubeA 高亮。
3. TrySelect(Hood) → Busy：仍 1/3、正在打开引擎盖、请等待零件放稳；Marker 隐藏；高亮清零。
4. 到 Engine/2：2/3、取出 V8 发动机总成、短反馈"引擎盖已打开"；Marker 到 Cue1 上方；CubeA 还原、仅 CubeB=0.65；反馈结束恢复"瞄准发动机，按右手侧握键"。
5. Busy Engine：2/3、发动机正移向工作台、请等待零件放稳；Marker 隐藏；高亮清零。
6. 到 Harness/3（Cue=null，空 Tint，Last=Engine）：3/3、拆下点火线束总成；短反馈后显示"定位标记缺失（Harness），请检查场景配置"；标题保留；Marker 隐藏且位置未变为世界原点；高亮为 0。
7. TrySelect(Harness)→Done：3/3、本轮拆卸完成、`点火线束总成已放入 1 号格\n瞄准蓝色重置牌，再按一次侧握键`；Marker 隐藏；高亮清零。
8. ResetAll：回 1/3、打开引擎盖、操作提示；Marker 回 Cue0；仅 CubeA 高亮。
9. 中途重置：开盖 Busy 0.2s 时 ResetAll → 立即 Hood/1、Busy/Done=false、文字/箭头/高亮正确；再等 1.2s 仍是 1/3（无延迟推进）。
10. 第三轮完整三步并 Reset，重复验证无残留；结束后两 Renderer 仍共用材质、sharedMaterial._Emphasis=0，仅当前步骤 CubeA 高亮。

**未覆盖/未验证**：真实像素渲染观感、头显、APK；真实 B 的 Renderer 材质槽与多材质对象；Renderer 被销毁；材质无 `_Emphasis`；原始属性块带其他属性的保留；`emphasisValue<=0` 与运行时调参；D 的 Total=0 无效配置；A 主场景真实绑定。

## 4. 结论边界

- 上述「已过」**仅指 Editor Play 的脚本逻辑/文本/属性块断言**；不构成构建、安装、真机启动或佩戴验收。
- 仍待测的条目见 `Docs/E/QA.md`（所有 HMD/Build/Install 行）与 `Docs/E/E3_Verification.md` §七。
- 自动测试脚本均在 `Assets/Workshop/Tests/E/` 内，不进入正式场景，不依赖头显。
