using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace WorkshopVR.Tests.Editor
{
    /// <summary>
    /// C1 的可重复构建与自检入口。只写 Assets/Workshop/XR 与 Assets/Workshop/Tests/C。
    /// 生成物：PF_Rig（XR Interaction Setup 的 Prefab Variant）和 C_Ray 测试场景。
    /// </summary>
    public static class C1SceneBuilder
    {
        public const string ScenePath = "Assets/Workshop/Tests/C/C_Ray.unity";
        public const string RigPath = "Assets/Workshop/XR/PF_Rig.prefab";
        public const string SetupPrefabPath =
            "Assets/Samples/XR Interaction Toolkit/2.6.4/Starter Assets/Prefabs/XR Interaction Setup.prefab";
        public const float RayDistance = 4f;
        public const int DefaultInteractionLayer = 1;
        public const int WorkshopHitLayer = 8;

        [MenuItem("Workshop C/C1 - 重建测试场景与 PF_Rig")]
        public static void Build()
        {
            EnsureFolder("Assets/Workshop", "XR");
            EnsureFolder("Assets/Workshop", "Tests");
            EnsureFolder("Assets/Workshop/Tests", "C");

            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            if (hitLayer < 0)
                throw new InvalidOperationException("缺少物理层 WorkshopHit。请先由 A 在 Tags and Layers 中配置。");
            if (hitLayer != WorkshopHitLayer)
                Debug.LogWarning($"C1_BUILD WorkshopHit 位于层 {hitLayer}，与 A 记录的 8 不一致，射线掩码按实际层写入。");

            var setupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetupPrefabPath);
            if (setupPrefab == null)
                throw new InvalidOperationException("找不到 Starter Assets 2.6.4 的 XR Interaction Setup.prefab。");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 地面与照明：保留默认材质，测试方块只用射线物理层 WorkshopHit 接收命中。
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.rotation = Quaternion.identity;
            floor.transform.localScale = Vector3.one;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 按手册 2.1：测试立方体在 (0, 1.25, 1.5)，缩放约 0.25。
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "TestCube";
            cube.transform.position = new Vector3(0f, 1.25f, 1.5f);
            cube.transform.rotation = Quaternion.identity;
            cube.transform.localScale = Vector3.one * 0.25f;
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());

            var probeGo = new GameObject("Hit_Probe");
            probeGo.transform.SetParent(cube.transform, false);
            probeGo.transform.localPosition = Vector3.zero;
            probeGo.transform.localRotation = Quaternion.identity;
            probeGo.transform.localScale = Vector3.one;
            probeGo.layer = hitLayer;

            var box = probeGo.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = Vector3.one; // 父物体缩放 0.25，世界尺寸 0.25 米，贴合方块外观。

            var simple = probeGo.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(box);
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;

            var labelGo = new GameObject("CountLabel");
            labelGo.transform.position = new Vector3(0f, 1.46f, 1.5f);
            labelGo.transform.rotation = Quaternion.identity;
            var label = labelGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                throw new InvalidOperationException("找不到内置字体 LegacyRuntime.ttf，无法生成计数标签。");
            label.font = font;
            label.fontSize = 80;
            label.characterSize = 0.01f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            label.text = "Count: 0";
            var labelRenderer = labelGo.GetComponent<MeshRenderer>();
            if (labelRenderer != null)
                labelRenderer.sharedMaterial = font.material;

            var probe = probeGo.AddComponent<SelectCounterProbe>();

            // 由 Starter Assets 原样生成并配置，再另存为 Prefab Variant。绝不修改 Samples 源资产。
            var template = (GameObject)PrefabUtility.InstantiatePrefab(setupPrefab);
            template.name = "PF_Rig";
            ConfigureRig(template, hitLayer);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RigPath) != null)
                AssetDatabase.DeleteAsset(RigPath);
            var rigAsset = PrefabUtility.SaveAsPrefabAsset(template, RigPath, out var rigSaved);
            if (!rigSaved || rigAsset == null)
                throw new InvalidOperationException("PF_Rig 变体保存失败。");
            UnityEngine.Object.DestroyImmediate(template);

            // 场景只放变体实例；场景特异的 Manager 引用保存在 C_Ray.unity，不写进源 Prefab。
            var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset);
            rigInstance.name = "PF_Rig";
            rigInstance.transform.position = Vector3.zero;
            rigInstance.transform.rotation = Quaternion.identity;
            rigInstance.transform.localScale = Vector3.one;

            var manager = rigInstance.GetComponentInChildren<XRInteractionManager>(true);
            simple.interactionManager = manager;

            var probeSo = new SerializedObject(probe);
            probeSo.FindProperty("interactable").objectReferenceValue = simple;
            probeSo.FindProperty("targetRenderer").objectReferenceValue = cube.GetComponent<Renderer>();
            probeSo.FindProperty("countLabel").objectReferenceValue = label;
            probeSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("C_Ray.unity 保存失败。");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("C1_BUILD_OK scene=" + ScenePath + " rig=" + RigPath);
            ValidateScene();
        }

        [MenuItem("Workshop C/C1 - 校验场景与 PF_Rig")]
        public static void ValidateScene()
        {
            var passed = 0;
            var failed = 0;
            void Check(bool ok, string label)
            {
                if (ok)
                {
                    passed++;
                    Debug.Log("C1_CHECK PASS " + label);
                }
                else
                {
                    failed++;
                    Debug.LogError("C1_CHECK FAIL " + label);
                }
            }

            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            Check(hitLayer == WorkshopHitLayer, $"物理层 WorkshopHit 存在且为 8（实际 {hitLayer}）");

            var setupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetupPrefabPath);
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            Check(rigAsset != null, "PF_Rig.prefab 存在");
            Check(rigAsset != null && PrefabUtility.GetPrefabAssetType(rigAsset) == PrefabAssetType.Variant,
                "PF_Rig 是 Prefab Variant");
            var rigSource = rigAsset != null ? PrefabUtility.GetCorrespondingObjectFromSource(rigAsset) : null;
            Check(rigSource == setupPrefab, "PF_Rig 的源 Prefab 是 XR Interaction Setup");

            if (rigAsset != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(RigPath);
                try
                {
                    CheckRig(contents, hitLayer, "Prefab", Check);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Check(scene.IsValid() && scene.isLoaded, "C_Ray.unity 打开成功");

            var origins = UnityEngine.Object.FindObjectsOfType<XROrigin>(true);
            Check(origins.Length == 1, $"场景只有一个 XR Origin（实际 {origins.Length}）");
            var managers = UnityEngine.Object.FindObjectsOfType<XRInteractionManager>(true);
            Check(managers.Length == 1, $"场景只有一个 XR Interaction Manager（实际 {managers.Length}）");
            var inputManagers = UnityEngine.Object.FindObjectsOfType<InputActionManager>(true);
            Check(inputManagers.Length == 1 && inputManagers[0].isActiveAndEnabled,
                $"场景只有一个启用的 Input Action Manager（实际 {inputManagers.Length}）");
            var cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true);
            Check(cameras.Length == 1 && cameras[0].isActiveAndEnabled && cameras[0].CompareTag("MainCamera"),
                $"场景只有一台启用的 Main Camera（实际 {cameras.Length}）");
            var listeners = UnityEngine.Object.FindObjectsOfType<AudioListener>(true);
            Check(listeners.Length == 1 && listeners[0].isActiveAndEnabled,
                $"场景只有一个启用的 Audio Listener（实际 {listeners.Length}）");
            var eventSystems = UnityEngine.Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>(true);
            Check(eventSystems.Length == 1, $"场景只有一个 EventSystem（实际 {eventSystems.Length}）");

            var rigScene = GameObject.Find("PF_Rig");
            Check(rigScene != null, "场景存在 PF_Rig 实例");
            if (rigScene != null)
            {
                var sceneSource = PrefabUtility.GetCorrespondingObjectFromSource(rigScene);
                Check(AssetDatabase.GetAssetPath(sceneSource) == RigPath, "场景中的 PF_Rig 实例引用 PF_Rig 变体资产");
                Check(!PrefabUtility.HasPrefabInstanceAnyOverrides(rigScene, false),
                    "场景中的 PF_Rig 实例相对变体资产无覆盖");
                CheckRig(rigScene, hitLayer, "Scene", Check);
            }

            var cube = GameObject.Find("TestCube");
            Check(cube != null, "TestCube 存在");
            if (cube != null)
            {
                Check(Vector3.Distance(cube.transform.position, new Vector3(0f, 1.25f, 1.5f)) < 0.0001f,
                    "TestCube 位于 (0, 1.25, 1.5)");
                Check(Vector3.Distance(cube.transform.localScale, Vector3.one * 0.25f) < 0.0001f,
                    "TestCube 缩放约 0.25");
                Check(cube.GetComponent<Collider>() == null, "TestCube 自身旧碰撞盒已移除");
                Check(cube.GetComponent<Renderer>() != null, "TestCube 有可见网格");
            }

            var probeGo = GameObject.Find("Hit_Probe");
            Check(probeGo != null, "Hit_Probe 存在");
            if (probeGo != null && cube != null)
            {
                Check(probeGo.transform.parent == cube.transform, "Hit_Probe 是 TestCube 的子物体");
                Check(Vector3.Distance(probeGo.transform.localPosition, Vector3.zero) < 0.0001f,
                    "Hit_Probe 局部位置归零");
                Check(Quaternion.Angle(probeGo.transform.localRotation, Quaternion.identity) < 0.001f,
                    "Hit_Probe 局部旋转归零");
                Check(Vector3.Distance(probeGo.transform.localScale, Vector3.one) < 0.0001f,
                    "Hit_Probe 局部缩放为 1");
                Check(probeGo.layer == hitLayer, $"Hit_Probe 在 WorkshopHit 层（{probeGo.layer}）");

                var box = probeGo.GetComponent<BoxCollider>();
                Check(box != null && !box.isTrigger, "Hit_Probe 有非 Trigger 的 BoxCollider");
                Check(box != null && Vector3.Distance(box.center, Vector3.zero) < 0.0001f &&
                      Vector3.Distance(box.size, Vector3.one) < 0.0001f,
                    "Hit_Probe 碰撞盒 Center=0、Size=1，随父物体缩放到 0.25 米");

                var simple = probeGo.GetComponent<XRSimpleInteractable>();
                Check(simple != null, "Hit_Probe 挂有 XRSimpleInteractable");
                if (simple != null)
                {
                    Check(simple.colliders.Count == 1 && simple.colliders[0] == box,
                        "XRSimpleInteractable.Colliders 只显式引用 Hit_Probe 的 BoxCollider");
                    Check(simple.selectMode == InteractableSelectMode.Single, "选择模式为 Single");
                    Check(simple.interactionLayers.value == DefaultInteractionLayer, "相互作用层包含 Default（1）");
                    Check(simple.interactionManager != null &&
                          simple.interactionManager == (managers.Length > 0 ? managers[0] : null),
                        "XRSimpleInteractable.Interaction Manager 绑定场景唯一 Manager");
                    Check(!simple.allowGazeInteraction && !simple.allowGazeSelect, "测试方块未开放凝视交互/选择");
                }

                var probe = probeGo.GetComponent<SelectCounterProbe>();
                Check(probe != null && probe.Count == 0, "SelectCounterProbe 存在且初始 Count=0");
                if (probe != null && simple != null && cube != null)
                {
                    var probeSo = new SerializedObject(probe);
                    Check(probeSo.FindProperty("interactable").objectReferenceValue == simple,
                        "SelectCounterProbe.interactable 指向 Hit_Probe 的 XRSimpleInteractable");
                    Check(probeSo.FindProperty("targetRenderer").objectReferenceValue == cube.GetComponent<Renderer>(),
                        "SelectCounterProbe.targetRenderer 指向 TestCube 的 Renderer");
                    var label = GameObject.Find("CountLabel");
                    var labelText = label != null ? label.GetComponent<TextMesh>() : null;
                    Check(labelText != null && probeSo.FindProperty("countLabel").objectReferenceValue == labelText,
                        "SelectCounterProbe.countLabel 指向 CountLabel 的 TextMesh");
                    Check(labelText != null && labelText.text == "Count: 0",
                        "CountLabel 初始文字为 Count: 0");
                }
            }

            var activeHitColliders = UnityEngine.Object.FindObjectsOfType<Collider>(true)
                .Where(c => c.gameObject.layer == hitLayer && c.enabled && c.gameObject.activeInHierarchy).ToArray();
            Check(activeHitColliders.Length == 1, $"WorkshopHit 层只有 Hit_Probe 一个启用的碰撞盒（实际 {activeHitColliders.Length}）");

            Check(UnityEngine.Object.FindObjectsOfType<XRGrabInteractable>(true).Length == 0,
                "场景没有 XR Grab Interactable");

            Debug.Log($"C1_VALIDATE_SUMMARY pass={passed} fail={failed}");
            if (failed > 0)
                throw new InvalidOperationException($"C1 自检失败 {failed} 项。");
            Debug.Log("C1_VALIDATE_OK");
        }

        private static void ConfigureRig(GameObject rig, int hitLayer)
        {
            var origin = rig.transform.Find("XR Origin (XR Rig)");
            if (origin == null)
                throw new InvalidOperationException("Starter Assets 结构变化：找不到 XR Origin (XR Rig)。");

            // 先关掉会按输入设备类型自动启停左右控制器的管理器，否则左控制器会被重新打开。
            var modality = origin.GetComponent<XRInputModalityManager>();
            if (modality != null)
                modality.enabled = false;

            var offset = origin.Find("Camera Offset");
            if (offset == null)
                throw new InvalidOperationException("找不到 Camera Offset。");

            var gaze = offset.Find("Gaze Interactor");
            if (gaze != null)
                gaze.gameObject.SetActive(false);

            var left = offset.Find("Left Controller");
            if (left == null)
                throw new InvalidOperationException("找不到 Left Controller。");
            left.gameObject.SetActive(false);

            var right = offset.Find("Right Controller");
            if (right == null)
                throw new InvalidOperationException("找不到 Right Controller。");
            right.gameObject.SetActive(true);

            // 样例管理脚本会按摇杆/传送输入在 Ray 与 Teleport 间切换；首演固定站位故关闭它。
            var controllerManager = right.GetComponent<ActionBasedControllerManager>();
            if (controllerManager != null)
                controllerManager.enabled = false;

            foreach (var disabled in new[] { "Poke Interactor", "Direct Interactor", "Teleport Interactor" })
            {
                var t = right.Find(disabled);
                if (t == null)
                    throw new InvalidOperationException("Right Controller 下找不到 " + disabled);
                t.gameObject.SetActive(false);
            }

            var rayTransform = right.Find("Ray Interactor");
            if (rayTransform == null)
                throw new InvalidOperationException("Right Controller 下找不到 Ray Interactor");
            rayTransform.gameObject.SetActive(true);

            var ray = rayTransform.GetComponent<XRRayInteractor>();
            if (ray == null)
                throw new InvalidOperationException("Right Ray Interactor 缺少 XRRayInteractor。");
            ray.lineType = XRRayInteractor.LineType.StraightLine;
            ray.maxRaycastDistance = RayDistance;
            ray.raycastMask = 1 << hitLayer; // 只测物理层 WorkshopHit（8）。
            ray.interactionLayers = DefaultInteractionLayer; // XRI 交互层 Default。
            ray.selectActionTrigger = XRBaseControllerInteractor.InputTriggerType.StateChange;
            ray.hitClosestOnly = true;
            ray.allowAnchorControl = false;
            ray.enableUIInteraction = false;
            ray.hoverToSelect = false;
            ray.autoDeselect = false;

            var lineVisual = rayTransform.GetComponent<XRInteractorLineVisual>();
            if (lineVisual == null)
                throw new InvalidOperationException("Right Ray Interactor 缺少 XRInteractorLineVisual。");
            lineVisual.enabled = true;
            lineVisual.lineWidth = 0.008f;
            lineVisual.overrideInteractorLineLength = true;
            lineVisual.lineLength = RayDistance;
            lineVisual.autoAdjustLineLength = true;
            lineVisual.useDistanceToHitAsMaxLineLength = true;
            lineVisual.setLineColorGradient = true;

            var lineRenderer = rayTransform.GetComponent<LineRenderer>();
            if (lineRenderer == null)
                throw new InvalidOperationException("Right Ray Interactor 缺少 LineRenderer。");
            lineRenderer.enabled = true;

            var controller = right.GetComponent<ActionBasedController>();
            if (controller == null)
                throw new InvalidOperationException("Right Controller 缺少 ActionBasedController。");
            controller.enabled = true;

            // 固定站位：关闭全部移动/转向/传送/攀爬 Provider。
            var locomotion = origin.Find("Locomotion System");
            if (locomotion != null)
            {
                foreach (var name in new[] { "Turn", "Move", "Grab Move", "Teleportation", "Climb" })
                {
                    var provider = locomotion.Find(name);
                    if (provider != null)
                        provider.gameObject.SetActive(false);
                }
            }
        }

        private static void CheckRig(GameObject rig, int hitLayer, string tag, Action<bool, string> check)
        {
            var origin = rig.transform.Find("XR Origin (XR Rig)");
            check(origin != null, tag + ": XR Origin (XR Rig) 存在");
            if (origin == null)
                return;

            var modality = origin.GetComponent<XRInputModalityManager>();
            check(modality != null && !modality.enabled, tag + ": XRInputModalityManager 已禁用");

            var offset = origin.Find("Camera Offset");
            check(offset != null, tag + ": Camera Offset 存在");
            if (offset == null)
                return;

            var mainCamera = offset.Find("Main Camera");
            var camera = mainCamera != null ? mainCamera.GetComponent<Camera>() : null;
            var listener = mainCamera != null ? mainCamera.GetComponent<AudioListener>() : null;
            var poseDriver = mainCamera != null
                ? mainCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>()
                : null;
            check(mainCamera != null && mainCamera.gameObject.activeInHierarchy && camera != null && camera.enabled &&
                  camera.CompareTag("MainCamera"), tag + ": Main Camera 启用且标记 MainCamera");
            check(listener != null && listener.enabled, tag + ": Main Camera 带唯一 Audio Listener");
            check(poseDriver != null && poseDriver.enabled, tag + ": Main Camera 保留 TrackedPoseDriver 头部追踪");

            var gaze = offset.Find("Gaze Interactor");
            check(gaze != null && !gaze.gameObject.activeSelf, tag + ": Gaze Interactor 未激活");

            var left = offset.Find("Left Controller");
            check(left != null && !left.gameObject.activeSelf, tag + ": Left Controller 已停用（含全部左手交互器）");

            var right = offset.Find("Right Controller");
            check(right != null && right.gameObject.activeSelf, tag + ": Right Controller 保持启用");
            if (right == null)
                return;

            var rightManager = right.GetComponent<ActionBasedControllerManager>();
            check(rightManager == null || !rightManager.enabled, tag + ": 右手样例 ActionBasedControllerManager 已禁用");

            var poke = right.Find("Poke Interactor");
            var direct = right.Find("Direct Interactor");
            var teleport = right.Find("Teleport Interactor");
            var rayT = right.Find("Ray Interactor");
            check(poke != null && !poke.gameObject.activeSelf, tag + ": Right Poke Interactor 未激活");
            check(direct != null && !direct.gameObject.activeSelf, tag + ": Right Direct Interactor 未激活");
            check(teleport != null && !teleport.gameObject.activeSelf, tag + ": Right Teleport Interactor 未激活");
            check(rayT != null && rayT.gameObject.activeSelf, tag + ": Right Ray Interactor 激活");

            var activeInteractors = rig.GetComponentsInChildren<XRBaseInteractor>(true)
                .Where(i => i.isActiveAndEnabled).ToArray();
            var ray = rayT != null ? rayT.GetComponent<XRRayInteractor>() : null;
            check(activeInteractors.Length == 1 && ray != null && activeInteractors[0] == ray,
                tag + ": 整套 Rig 只有一个启用的交互器，即右手普通 Ray");

            var activeControllers = rig.GetComponentsInChildren<ActionBasedController>(true)
                .Where(c => c.isActiveAndEnabled).ToArray();
            var rightController = right.GetComponent<ActionBasedController>();
            check(activeControllers.Length == 1 && rightController != null && activeControllers[0] == rightController,
                tag + ": 只有一个启用的 ActionBasedController，即右手控制器");

            var managers = rig.GetComponentsInChildren<ActionBasedControllerManager>(true);
            check(managers.All(m => !m.isActiveAndEnabled), tag + ": 所有样例 ActionBasedControllerManager 均未启用");

            var providers = rig.GetComponentsInChildren<LocomotionProvider>(true);
            check(providers.Length > 0 && providers.All(p => !p.isActiveAndEnabled),
                tag + ": 平移、转向、传送、攀爬 Provider 全部停用");

            if (ray != null)
            {
                check(ray.lineType == XRRayInteractor.LineType.StraightLine, tag + ": Ray Line Type = Straight Line");
                check(Mathf.Approximately(ray.maxRaycastDistance, RayDistance),
                    tag + ": Ray Max Raycast Distance = 4");
                check(ray.raycastMask.value == 1 << hitLayer,
                    tag + $": Raycast Mask 只含 WorkshopHit（位值 {ray.raycastMask.value}）");
                check(ray.interactionLayers.value == DefaultInteractionLayer,
                    tag + ": Interaction Layers 含 Default");
                check(ray.selectActionTrigger == XRBaseControllerInteractor.InputTriggerType.StateChange,
                    tag + ": Select Action Trigger = State Change");
                check(ray.hitClosestOnly, tag + ": Hit Closest Only = On");
                check(!ray.allowAnchorControl, tag + ": Allow Anchor Control = Off");
                check(!ray.enableUIInteraction, tag + ": Enable UI Interaction = Off");
                check(!ray.hoverToSelect && !ray.autoDeselect, tag + ": Hover To Select / Auto Deselect = Off");
            }

            var lineVisual = rayT != null ? rayT.GetComponent<XRInteractorLineVisual>() : null;
            var lineRenderer = rayT != null ? rayT.GetComponent<LineRenderer>() : null;
            check(lineVisual != null && lineVisual.enabled, tag + ": XRInteractorLineVisual 启用");
            check(lineVisual != null && Mathf.Approximately(lineVisual.lineLength, RayDistance) &&
                  lineVisual.setLineColorGradient, tag + ": 射线可视长度 4 米，命中/未命中颜色渐变开启");
            check(lineRenderer != null && lineRenderer.enabled, tag + ": LineRenderer 启用");

            if (rightController != null)
            {
                var so = new SerializedObject(rightController);
                check(GetActionPath(so, "m_SelectAction") == "XRI RightHand Interaction/Select",
                    tag + ": Select 引用 XRI RightHand Interaction/Select");
                check(GetActionPath(so, "m_SelectActionValue") == "XRI RightHand Interaction/Select Value",
                    tag + ": Select Value 引用 XRI RightHand Interaction/Select Value");
                check(GetActionPath(so, "m_PositionAction") == "XRI RightHand/Position",
                    tag + ": Position 引用右手 Position");
                check(GetActionPath(so, "m_RotationAction") == "XRI RightHand/Rotation",
                    tag + ": Rotation 引用右手 Rotation");
                check(GetActionPath(so, "m_TrackingStateAction") == "XRI RightHand/Tracking State",
                    tag + ": Tracking State 引用右手 Tracking State");
            }
        }

        private static string GetActionPath(SerializedObject controllerSo, string propertyName)
        {
            var prop = controllerSo.FindProperty(propertyName);
            var refProp = prop != null ? prop.FindPropertyRelative("m_Reference") : null;
            var reference = refProp != null ? refProp.objectReferenceValue as InputActionReference : null;
            var action = reference != null ? reference.action : null;
            if (action == null)
                return "<missing>";
            var mapName = action.actionMap != null ? action.actionMap.name : "<no-map>";
            return mapName + "/" + action.name;
        }

        private static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
