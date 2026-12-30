# A3 三步首演正式总装记录

## 场景与分支

- 分支：`feat/a-assembly`
- 正式启动场景：`Assets/Workshop/Main/Workshop.unity`
- 基线：`main d6c54cb`，已包含 A/B/C/D/E 的合并模块。

## 场景结构

- `PF_Rig`：C 的固定站位右手射线 Variant；A 在 XR Origin 上补充 `PXR_Manager` 并设置 `RequestedTrackingOriginMode = Floor`。
- `PF_Workbay`：B 的黑色 M4、V8、工作台、托盘与 Pose Prefab。
- `PF_Guide`：E 的中文面板、三维箭头和蓝色重置牌。
- `Flow`：唯一 `WorkshopFlow`。
- `Hit_Hood`：挂在 `HoodPivot` 下，覆盖引擎盖前部。
- `Hit_Engine`：挂在 `EngineRoot` 下，覆盖发动机主体。
- `Hit_Harness`：挂在 `EngineRoot/Part_Harness` 下，由 `Box_Near` 与 `Box_Far` 两个窄盒组成。
- `ResetSign`：使用 E 的 `Plate` 碰撞体，添加唯一 `XRSimpleInteractable` 和 `WorkshopTarget id=Reset`。

## Flow 三步

| 顺序 | id | movingRoot | via | endPose | hitRoot | cue | seconds |
|---|---|---|---|---|---|---|---|
| 1 | Hood | HoodPivot | 空 | End_Hood | Hit_Hood | Cue_Hood | 0.8 |
| 2 | Engine | EngineRoot | Lift_Engine、Above_Bench | End_Engine | Hit_Engine | Cue_Engine | 2.2 |
| 3 | Harness | EngineRoot/Part_Harness | Lift_Harness、Above_Tray01 | End_Harness | Hit_Harness | Cue_Harness | 1.1 |

`GuideView.flow` 已绑定同一个 Flow，`previewAutoPlay=false`。

## 自动结构校验

`Workshop A/A3 - Build Final Three-Step Scene` 实际执行结果：

```text
A3_VALIDATE_OK scene=Assets/Workshop/Main/Workshop.unity
steps=3 targets=4 simples=4 guideFlow=Flow pxr=1
```

同时确认：

- 正式场景中没有 A 的占位车头或临时预览相机。
- 四个 `WorkshopTarget` 均绑定同一个 Flow，ID 分别为 Hood、Engine、Harness、Reset。
- 所有 `XRSimpleInteractable` 均绑定唯一 `XRInteractionManager`，没有持久 Select Entered 回调。
- `Hit_Engine` 覆盖发动机，`Hit_Harness` 使用 C 实测的双窄盒坐标。
- `PXR_Manager` 唯一，Tracking Origin 请求为 Floor。

## Android/PICO 构建与安装

APK：

```text
Builds\V8Workshop-three-step.apk
```

构建结果：

- Result：Succeeded
- errors：0
- warnings：10
- build time：111.43 秒
- APK：36,626,783 字节
- package：`com.teamv8.workshopvr`
- application：`V8 Workshop VR`
- Minimum API：29
- native code：`arm64-v8a`

设备：

- PICO Neo 3
- OS 5.6.4
- Android 10
- ARM64

ADB 安装返回 `Success`。冷启动返回 `Status: ok`，进程保持运行；PICO OpenXR Runtime 成功创建实例，应用日志未发现 Unity 运行时异常或原生崩溃。

## 尚未完成的真机人工验收

- 实际佩戴后的双眼画面、面板可读性和最长行截断。
- 右手 Grip 选择与按住不连发。
- Hood → Engine → Harness 完整三步。
- 整机移动中和线束入盘前 Reset。
- 完成后 Reset 再跑第二轮。
- PICO 真机帧率、卡顿和舒适度。

本轮在设备未佩戴时启动，PICO 系统会自动回到穿透设置；因此不把安装/进程存活写作实际佩戴通过。
