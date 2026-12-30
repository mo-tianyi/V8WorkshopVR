# A 贡献记录

- GitHub 账号：`@mo-tianyi`
- 角色：A，组长、平台与总装负责人。
- 负责范围：Public 仓库、Unity 2022.3 基线、包与 XR 配置、Android/PICO 构建、主场景入口、五人协作规则和最终复建。

## 已完成的实质性工作

- 建立 Unity 2022.3.62f3c1、Built-In 3D 工程基线。
- 固定 Input System、XRI、XR Management、TMP 和官方 PICO Integration 2.5.3 版本。
- 配置 Android IL2CPP、ARM64、Minimum API 29、OpenGLES3、Multiview、72Hz。
- 创建并固定 `WorkshopHit` User Layer 8。
- 创建 `Assets/Workshop/Main/Workshop.unity` 和 A 的平台启动测试场景。
- 导入 TMP Essentials 与 XRI Starter Assets。
- 构建并检查 Android/PICO 平台测试 APK。
- 编写 README、环境固定版本和协作目录规则。
- 在五人的 B/C/D/E 模块全部合并后，完成 A3 正式三步主场景总装。
- 创建可重复执行的 `AFinalSceneBuilder`，自动绑定 B 工位、C 射线/命中、D Flow 和 E Guide。
- 为 XR Origin 补充 `PXR_Manager` 与 Floor Tracking，构建正式三步 Android/PICO APK。
- 将正式 APK 安装到 PICO Neo 3 并完成冷启动、PXR Loader 和运行时日志检查。

## 核心提交与 Pull Request

- [A 个人平台核心提交 681bba9](https://github.com/mo-tianyi/V8WorkshopVR/commit/681bba967974d48969c276f3d8fbd8751195e102)
- [A 平台 Pull Request #1](https://github.com/mo-tianyi/V8WorkshopVR/pull/1)
- 合并提交：`ce498ab`，使用 Create a merge commit 保留原始功能提交。
- [A3 正式三步总装提交 9693992](https://github.com/mo-tianyi/V8WorkshopVR/commit/9693992)
- [A3 总装 Pull Request #15](https://github.com/mo-tianyi/V8WorkshopVR/pull/15)
- A3 合并提交：`2ae907c`，保留原始功能提交。

## 复现与证据

1. 克隆仓库到纯英文路径。
2. 用 Unity `2022.3.62f3c1` 打开。
3. 执行 `Workshop A/Configure Project and Create Scenes`。
4. 执行 `Workshop A/Build Android Platform Smoke APK`。
5. 执行 `Workshop A/A3 - Build Final Three-Step Scene`。
6. 执行 `Workshop A/A3 - Validate Final Scene`。
7. 执行 `Workshop A/A3 - Build Final PICO Three-Step APK`。
8. 核对 `Docs/A/Platform.md`、`Docs/A/Assembly.md` 与本地构建报告。

当前真实结果：

- 平台 APK 构建成功，0 errors。
- APK 已核对包名、版本、Minimum API 29、ARM64。
- 正式三步场景结构校验：3 步、4 目标、4 交互区、GuideView 同 Flow、PXR Manager 唯一且 Floor。
- 正式三步 APK 构建成功，0 errors，已在 PICO Neo 3 OS 5.6.4 安装并冷启动。
- PXR OpenXR Runtime 初始化成功，未发现 Unity 运行时异常或原生崩溃。
- 实际佩戴后的三步操作、读字、帧率和复位复测仍需在头显内人工完成，因此暂不标记为完整真机验收通过。
