# V8WorkshopVR

Unity 2022.3 与 PICO Neo 3 的 V8 发动机引导拆卸课程项目。五人分别负责平台与总装、建模、手柄交互、流程逻辑和中文引导。

> 当前仓库已经完成五人模块合并和 A 的三步首演主场景总装。正式三步 APK 已构建并安装到 PICO Neo 3；头显内实际手柄操作、帧率与读字仍需佩戴联调。

## 当前状态

| 模块 | 负责人 | 状态 |
|---|---|---|
| Public 仓库、平台、正式三步总装、APK 构建与设备安装 | A | 三步场景已接线；真机佩戴联调待做 |
| 车间、车盖、V8、线束、工作台和姿态点 | B | 已合入 `main` |
| 右手射线、命中区和单次选择 | C | 已合入 `main` |
| `WorkshopFlow`、串行动作、中断与复位 | D | 已合入 `main` |
| 中文、箭头、高亮和编辑器验收 | E | 已合入 `main`；头显读字待测 |

## 环境

- Unity：`2022.3.62f3c1`
- 模板：3D Built-In
- Input System：`1.14.0`
- XR Interaction Toolkit：`2.6.4`
- XR Plug-in Management：`4.4.0`
- TextMeshPro：`3.0.7`
- PICO Integration：`2.5.3`，固定到官方提交 `b316cb8b53e8b6d602af90e7bcc00b316eda60e1`
- Android：IL2CPP、ARM64、Minimum API 29、OpenGLES3、Multiview、72Hz

官方 PICO 包通过 `Packages/manifest.json` 的固定 Git 地址恢复，不在仓库中保存某位同学的本地绝对路径。

## 打开工程

1. 将仓库克隆到纯英文路径，例如 `D:\VR\V8WorkshopVR`。
2. 安装 Unity Hub 与 Unity `2022.3.62f3c1`。
3. 用 Unity Hub 添加仓库根目录，确保该目录同时包含 `Assets`、`Packages` 和 `ProjectSettings`。
4. 首次打开时等待 Package Manager 从固定版本恢复依赖。
5. 打开 `Assets/Workshop/Main/Workshop.unity`。

Android 工具链对中文路径存在限制，请勿把 Unity 工程放在中文目录。

## 正式总装场景

- `Assets/Workshop/Main/Workshop.unity`：三步首演正式场景，包含 `PF_Workbay`、`PF_Rig`、`PF_Guide`、`Flow`、`Hit_Hood`、`Hit_Engine`、双盒 `Hit_Harness` 和常驻 `ResetSign`。
- `Assets/Workshop/Tests/A/A_PlatformSmoke.unity`：带地面、方块、唯一 XR 相机与 `PXR_Manager` 的平台启动测试场景。
- `Assets/Workshop/Platform/Editor/AProjectSetup.cs`：A 平台配置与早期平台测试包构建工具。
- `Assets/Workshop/Platform/Editor/AFinalSceneBuilder.cs`：A3 正式三步场景总装、校验和完整 APK 构建工具。

Unity 菜单：

```text
Workshop A/Configure Project and Create Scenes
Workshop A/Build Android Platform Smoke APK
Workshop A/A3 - Build Final Three-Step Scene
Workshop A/A3 - Validate Final Scene
Workshop A/A3 - Build Final PICO Three-Step APK
```

`WorkshopHit` 位于 User Layer 8。C 的射线只检测该物理层。

## 共享 BMW M4 G82 Blender 参考资料

仓库在以下目录提供一套无交互的 Blender 5.3.1 参考资料，五位成员拉取 `main` 后均可直接使用：

```text
Reference/BMW_M4_G82_Blender/
```

包含：

- `BMW_M4_G82_Competition_Black.blend`：可编辑静态汽车工程。
- `renders/BMW_M4_G82_black_hero.png`：前侧棚拍主视角。
- `BMW_M4_G82_black_8view_check.png`：八视图建模参考板。
- `README.md`、`BMW_M4_G82_CREDITS.md` 和 `LICENSE`。
- `THIRD_PARTY/hang0611-code/`：原始模型的许可与署名。

B 可以把 M4 的车头轮廓、引擎盖、车漆和摄影棚作为自制工位的外观参考，也可以复制到仓库外的工作副本后继续改造。该目录故意不放在 Unity `Assets/` 下，避免编辑器自动调用 Blender 导入而生成无关资产。正式接入 Unity 前应由 B 检查尺寸、材质、授权和性能，再导出适用的 FBX 或 Prefab。

原始车身基础由 hang0611-code 制作，采用 CC BY 4.0；修改、分享或再发布时必须保留署名和许可链接，且不得暗示 BMW 官方认可。

## 目标玩法

三步首演：

1. 打开引擎盖。
2. 将 V8 发动机总成取出并移动到工作台。
3. 拆下点火线束总成并放入 1 号托盘。
4. 随时选择蓝色重置牌恢复初始状态。

六步完整版在首演成功后增加 `Ignition1`、`Rail` 和 `Injector1`。

## 协作规则

- 只由 A 修改 `Assets/Workshop/Main/`、`Packages/`、`ProjectSettings/` 和公共 XR 配置。
- B 只修改 `Assets/Workshop/Art/`、`Tests/B/`、`Docs/B/`。
- C 只修改 `Assets/Workshop/XR/`、`Tests/C/`、`Docs/C/`。
- D 只修改 `Assets/Workshop/Flow/`、`Tests/D/`、`Docs/D/`。
- E 只修改 `Assets/Workshop/Guide/`、`Tests/E/`、`Docs/E/`。
- 每项工作从最新 `main` 新建 `feat/<字母>-<主题>` 分支，通过 Pull Request 合入。
- 使用 `Create a merge commit`，保留每位作者的原始提交。
- 不提交 `Library/`、`Temp/`、`Builds/`、密钥、签名、设备序列号或授权不明资源。

## A 的首次验证方法

```powershell
$adb = "C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
& $adb devices
& $adb install -r ".\Builds\V8Workshop-three-step.apk"
```

构建报告写入 `Builds/three_step_build_report.json`，该目录不进入 Git。正式三步包已在本轮 PICO Neo 3（OS 5.6.4）完成安装与冷启动，未出现 Unity 运行时异常；实际佩戴、Grip 按键、三步全流程、帧率和双眼读字仍待现场记录。

## 贡献索引

| 成员 | 核心模块 | 贡献记录 |
|---|---|---|
| A | 仓库、平台、Android/PICO、总装 | `Docs/A/Contribution.md` |
| B | 车间和 V8 模型 | `Docs/B/Assets.md` |
| C | 手柄射线和命中区 | `Docs/C/Controls.md` |
| D | 流程、移动与复位 | `Docs/D/FlowTests.md` |
| E | 中文引导与编辑器验收 | `Docs/E/Contribution.md` |

## 许可与公开范围

仓库只公开有权再分发的代码、自制或已确认许可的资源。原始 V8 素材公开范围由 B 核实后写入 `Docs/B/Assets.md`。第三方资源和 SDK 保留各自许可，不因放入本项目而改变。
