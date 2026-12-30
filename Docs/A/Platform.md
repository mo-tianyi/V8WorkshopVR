# A 平台基线记录

## 固定版本

- Unity `2022.3.62f3c1`，3D Built-In。
- Input System `1.14.0`。
- XR Interaction Toolkit `2.6.4`。
- XR Plug-in Management `4.4.0`。
- TextMeshPro `3.0.7`。
- PICO Integration 官方 `release_2.5.0` 分支，包内部版本 `2.5.3`，固定提交 `b316cb8b53e8b6d602af90e7bcc00b316eda60e1`。

## Android / PICO 配置

- 包名：`com.teamv8.workshopvr`
- 版本：`0.1.0`，Version Code 1
- Scripting Backend：IL2CPP
- Target Architecture：ARM64
- Minimum API：29
- Graphics API：OpenGLES3
- PICO Stereo Rendering：Multiview
- System Display Frequency：72Hz
- PICO Loader：Android，Initialize XR on Startup
- 物理层：User Layer 8 = `WorkshopHit`

## 设备验证边界

测试设备为 PICO Neo 3，系统 OS 5.6.3。官方 2.5.3 说明要求更高系统版本，因此本组合必须先通过空场景启动与手柄验证后才可作为课程演示基线；不自动升级或改造借用设备。

## 本轮实际结果

- Unity 自动配置完成，`WorkshopHit` 分配到 User Layer 8。
- Android PICO Loader 绑定成功，Initialize XR on Startup 已开启。
- TMP Essential Resources 已导入到 `Assets/TextMesh Pro/`。
- XRI 2.6.4 Starter Assets 已导入到 `Assets/Samples/XR Interaction Toolkit/2.6.4/Starter Assets/`。
- Android 平台测试包构建成功：0 errors，10 warnings。
- 构建报告：429,191,519 字节，构建耗时约 59 秒。
- 生成的 APK 为 27,561,553 字节。
- APK 包名 `com.teamv8.workshopvr`，版本 0.1.0，Minimum API 29，只包含 `arm64-v8a`。
- 安装验证时 PICO 设备已从 USB 断开，因此本轮只完成“构建成功”和包结构检查；安装、冷启动和实际佩戴仍为待测，不记为真机通过。

后续 A3 总装阶段已在另一台 PICO Neo 3（OS 5.6.4）上完成正式三步 APK 的 ADB 安装和冷启动，详见 `Docs/A/Assembly.md`。平台 Smoke 包本身的历史记录保持如上，不把后续正式包结果回填为早期 Smoke 包结果。

## 复现

1. 用 Unity `2022.3.62f3c1` 打开仓库根目录。
2. 执行 `Workshop A/Configure Project and Create Scenes`。
3. 执行 `Workshop A/Build Android Platform Smoke APK`。
4. 检查 `Builds/platform_build_report.json`。
5. 用 ADB 安装到设备，并记录冷启动、头显画面和手柄结果。
