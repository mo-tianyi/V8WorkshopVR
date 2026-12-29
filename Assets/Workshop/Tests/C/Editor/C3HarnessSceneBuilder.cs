using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace WorkshopVR.Tests.Editor
{
    /// <summary>
    /// C3 可重复构建：只在 Tests/C 的场景副本中引用 B 的 PF_Workbay，
    /// 在 Part_Harness 下新增 Hit_Harness（一个交互体、一个目标、两只窄盒）。
    /// 绝不修改 B 的源 Prefab、主场景、Packages 或 ProjectSettings。
    /// </summary>
    public static class C3HarnessSceneBuilder
    {
        public const string HarnessScenePath = "Assets/Workshop/Tests/C/C_Harness.unity";
        public const string WorkbayPath = "Assets/Workshop/Art/G82_V8/PF_Workbay.prefab";
        public const string RigPath = "Assets/Workshop/XR/PF_Rig.prefab";
        public const int WorkshopHitLayer = 8;
        public const int DefaultInteractionLayer = 1;

        // 实测 B 的 PF_Workbay：Part_Harness 局部位置 (0,0.44789,0)，无旋转/缩放；
        // WIREA/WIREB 相对 Part_Harness 的网格包围盒中心与尺寸如下。
        public static readonly Vector3 WireANearCenter = new Vector3(0.00953f, 0f, -0.25723f);
        public static readonly Vector3 WireBFarCenter = new Vector3(-0.00953f, 0f, 0.25723f);
        public static readonly Vector3 WireBoxSize = new Vector3(0.40906f, 0.01836f, 0.03333f);

        // 每侧窄盒初值：延续手册 (0.43,0.06,0.06)，中心按 B 的当前实测值重算。
        public static readonly Vector3 NearBoxCenter = new Vector3(0.00953f, 0f, -0.25723f);
        public static readonly Vector3 FarBoxCenter = new Vector3(-0.00953f, 0f, 0.25723f);
        public static readonly Vector3 NarrowBoxSize = new Vector3(0.43f, 0.06f, 0.06f);

        [MenuItem("Workshop C/C3 - 重建线束双盒验证场景")]
        public static void Build()
        {
            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            if (hitLayer < 0 || hitLayer != WorkshopHitLayer)
                throw new InvalidOperationException("WorkshopHit 物理层应为 8。");
            var workbayAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbayPath);
            if (workbayAsset == null)
                throw new InvalidOperationException("缺少 B 的 PF_Workbay.prefab。");
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (rigAsset == null)
                throw new InvalidOperationException("缺少 C 的 PF_Rig.prefab，请先完成 C1。");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.77f, 0.85f, 1f);
            RenderSettings.reflectionIntensity = 0.35f;

            var lightGo = new GameObject("C3_KeyLight");
            lightGo.transform.rotation = Quaternion.Euler(51f, -23f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.07f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.65f;

            // 直接实例 B 的源 Prefab；只读引用，不拆包、不 Apply。
            var workbay = (GameObject)PrefabUtility.InstantiatePrefab(workbayAsset);
            workbay.name = "PF_Workbay";
            workbay.transform.position = Vector3.zero;
            workbay.transform.rotation = Quaternion.identity;
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset);
            rig.name = "PF_Rig";
            rig.transform.position = Vector3.zero;
            var manager = rig.GetComponentInChildren<XRInteractionManager>(true);

            var engineRoot = workbay.transform.Find("EngineRoot");
            var partHarness = engineRoot != null ? engineRoot.Find("Part_Harness") : null;
            var poses = workbay.transform.Find("Poses");
            if (partHarness == null || poses == null)
                throw new InvalidOperationException("B 的 PF_Workbay 缺少 EngineRoot/Part_Harness 或 Poses。");
            var liftHarness = poses.Find("Lift_Harness");
            var aboveTray01 = poses.Find("Above_Tray01");
            var endHarness = poses.Find("End_Harness");
            var cueHarness = partHarness.Find("Cue_Harness");
            var wireA = partHarness.Find("WIREA");
            var wireB = partHarness.Find("WIREB");
            if (liftHarness == null || aboveTray01 == null || endHarness == null || cueHarness == null ||
                wireA == null || wireB == null)
                throw new InvalidOperationException("B 的 Part_Harness 子物体或姿态点不完整，无法生成 C3 双重检查。");

            // 场景唯一新增的命中根：放在 Part_Harness 下，随 Part_Harness 一起移动/复位。
            var hitGo = new GameObject("Hit_Harness");
            hitGo.transform.SetParent(partHarness, false);
            hitGo.transform.localPosition = Vector3.zero;
            hitGo.transform.localRotation = Quaternion.identity;
            hitGo.transform.localScale = Vector3.one;
            hitGo.layer = hitLayer;

            var nearGo = CreateBox("Box_Near", hitGo.transform, NearBoxCenter, hitLayer);
            var farGo = CreateBox("Box_Far", hitGo.transform, FarBoxCenter, hitLayer);
            var nearBox = nearGo.GetComponent<BoxCollider>();
            var farBox = farGo.GetComponent<BoxCollider>();

            var simple = hitGo.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(nearBox);
            simple.colliders.Add(farBox);
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;
            simple.interactionManager = manager;

            var flowGo = new GameObject("Flow");
            var flow = flowGo.AddComponent<WorkshopFlow>();
            flow.steps = new[]
            {
                new StepSpec
                {
                    id = TargetId.Harness,
                    movingRoot = partHarness,
                    via = new[] { liftHarness, aboveTray01 },
                    endPose = endHarness,
                    hitRoot = hitGo,
                    cue = cueHarness,
                    tint = new[]
                    {
                        wireA.GetComponent<Renderer>(),
                        wireB.GetComponent<Renderer>()
                    },
                    seconds = 1.1f
                }
            };

            var target = hitGo.AddComponent<WorkshopTarget>();
            target.flow = flow;
            target.id = TargetId.Harness;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, HarnessScenePath))
                throw new InvalidOperationException("C_Harness.unity 保存失败。");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("C3_BUILD_OK scene=" + HarnessScenePath);
            ValidateScene();
        }

        [MenuItem("Workshop C/C3 - 校验线束双盒场景")]
        public static void ValidateScene()
        {
            var passed = 0;
            var failed = 0;
            void Check(bool ok, string label)
            {
                if (ok) { passed++; Debug.Log("C3_CHECK PASS " + label); }
                else { failed++; Debug.LogError("C3_CHECK FAIL " + label); }
            }

            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            Check(hitLayer == WorkshopHitLayer, "物理层 WorkshopHit=8");

            // B 源 Prefab 必须保持原样：无 Collider、无 XR、无 C 的对象。
            var workbayAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbayPath);
            Check(workbayAsset != null, "B 的 PF_Workbay.prefab 存在");
            if (workbayAsset != null)
            {
                var src = PrefabUtility.LoadPrefabContents(WorkbayPath);
                try
                {
                    var hasCollider = src.GetComponentsInChildren<Collider>(true).Length > 0;
                    var hasXr = src.GetComponentsInChildren<XRBaseInteractor>(true).Length > 0 ||
                                src.GetComponentsInChildren<XRBaseInteractable>(true).Length > 0;
                    var hasOwnComponents = src.GetComponentsInChildren<WorkshopTarget>(true).Length > 0 ||
                                           src.GetComponentsInChildren<WorkshopFlow>(true).Length > 0;
                    Check(!hasCollider && !hasXr && !hasOwnComponents &&
                          src.transform.Find("EngineRoot/Part_Harness/Hit_Harness") == null,
                        "B 源 Prefab 未被修改（无 Collider/XR/C 对象，无 Hit_Harness）");
                    var srcHarness = src.transform.Find("EngineRoot/Part_Harness");
                    Check(srcHarness != null && srcHarness.Find("WIREA") != null && srcHarness.Find("WIREB") != null,
                        "B 源 Prefab 的 Part_Harness/WIREA/WIREB 保持原结构");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(src);
                }
            }

            var scene = EditorSceneManager.OpenScene(HarnessScenePath, OpenSceneMode.Single);
            Check(scene.IsValid() && scene.isLoaded, "C_Harness.unity 打开成功");
            var origins = UnityEngine.Object.FindObjectsOfType<XROrigin>(true);
            Check(origins.Length == 1, $"场景只有一个 XR Origin（实际 {origins.Length}）");
            var managers = UnityEngine.Object.FindObjectsOfType<XRInteractionManager>(true);
            Check(managers.Length == 1, $"场景只有一个 XR Interaction Manager（实际 {managers.Length}）");
            var cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true);
            Check(cameras.Length == 1 && cameras[0].isActiveAndEnabled && cameras[0].CompareTag("MainCamera"),
                "场景只有一台启用的 Main Camera");
            var listeners = UnityEngine.Object.FindObjectsOfType<AudioListener>(true);
            Check(listeners.Length == 1 && listeners[0].isActiveAndEnabled, "场景只有一个启用的 Audio Listener");

            var rigGo = GameObject.Find("PF_Rig");
            if (rigGo != null)
            {
                var activeInteractors = rigGo.GetComponentsInChildren<XRBaseInteractor>(true)
                    .Where(i => i.isActiveAndEnabled).ToArray();
                Check(activeInteractors.Length == 1 && activeInteractors[0] is XRRayInteractor,
                    "PF_Rig 仍只有右手普通 Ray 一个启用的交互器");
            }
            else
            {
                Check(false, "场景存在 PF_Rig 实例");
            }

            var workbay = GameObject.Find("PF_Workbay");
            Check(workbay != null && PrefabUtility.GetCorrespondingObjectFromSource(workbay) == workbayAsset,
                "场景中的 PF_Workbay 仍是 B 源 Prefab 的实例（未拆包）");
            if (workbay == null)
            {
                Check(false, "场景存在 PF_Workbay");
                return;
            }

            var partHarness = workbay.transform.Find("EngineRoot/Part_Harness");
            Check(partHarness != null, "EngineRoot/Part_Harness 存在");
            if (partHarness == null)
                return;
            Check(Vector3.Distance(partHarness.localPosition, new Vector3(0f, 0.44789f, 0f)) < 0.0001f &&
                  Quaternion.Angle(partHarness.localRotation, Quaternion.identity) < 0.001f &&
                  Vector3.Distance(partHarness.localScale, Vector3.one) < 0.0001f,
                "Part_Harness 原点/轴向/比例与实测一致：localPos=(0,0.44789,0)、无旋转、Scale=1");

            var wireA = partHarness.Find("WIREA");
            var wireB = partHarness.Find("WIREB");
            Check(wireA != null && wireB != null, "WIREA、WIREB 两个网格存在");
            if (wireA != null && wireB != null)
            {
                var aBounds = LocalBounds(partHarness, wireA.GetComponent<MeshRenderer>());
                var bBounds = LocalBounds(partHarness, wireB.GetComponent<MeshRenderer>());
                Check(Vector3.Distance(aBounds.center, WireANearCenter) < 0.0002f &&
                      Vector3.Distance(aBounds.size, WireBoxSize) < 0.0002f,
                    $"WIREA 实测中心 {F(aBounds.center)} 尺寸 {F(aBounds.size)} 与预期一致");
                Check(Vector3.Distance(bBounds.center, WireBFarCenter) < 0.0002f &&
                      Vector3.Distance(bBounds.size, WireBoxSize) < 0.0002f,
                    $"WIREB 实测中心 {F(bBounds.center)} 尺寸 {F(bBounds.size)} 与预期一致");
            }

            var hitHarness = partHarness.Find("Hit_Harness");
            Check(hitHarness != null, "Hit_Harness 是 Part_Harness 的子物体");
            if (hitHarness == null)
                return;
            var hitGo = hitHarness.gameObject;
            Check(hitHarness.parent == partHarness &&
                  Vector3.Distance(hitHarness.localPosition, Vector3.zero) < 0.0001f &&
                  Quaternion.Angle(hitHarness.localRotation, Quaternion.identity) < 0.001f &&
                  Vector3.Distance(hitHarness.localScale, Vector3.one) < 0.0001f &&
                  hitGo.layer == hitLayer,
                "Hit_Harness 局部归零、Scale=1、在 WorkshopHit 层");
            Check(hitGo.GetComponent<BoxCollider>() == null, "Hit_Harness 根没有遗留默认大盒");
            Check(hitGo.GetComponentsInChildren<BoxCollider>(true).Length == 2,
                "Hit_Harness 下只有两只 BoxCollider");

            var nearT = hitHarness.Find("Box_Near");
            var farT = hitHarness.Find("Box_Far");
            Check(nearT != null && farT != null, "Box_Near、Box_Far 都存在");
            if (nearT != null && farT != null)
            {
                var nearBox = nearT.GetComponent<BoxCollider>();
                var farBox = farT.GetComponent<BoxCollider>();
                Check(nearBox != null && farBox != null && !nearBox.isTrigger && !farBox.isTrigger,
                    "两只 BoxCollider 都是非 Trigger");
                Check(Vector3.Distance(nearT.localPosition, NearBoxCenter) < 0.0001f &&
                      Vector3.Distance(farT.localPosition, FarBoxCenter) < 0.0001f &&
                      Vector3.Distance(nearBox.size, NarrowBoxSize) < 0.0001f &&
                      Vector3.Distance(farBox.size, NarrowBoxSize) < 0.0001f &&
                      nearT.localScale == Vector3.one && farT.localScale == Vector3.one &&
                      nearT.gameObject.layer == hitLayer && farT.gameObject.layer == hitLayer,
                    "近/远窄盒局部中心按实测重算为 ±0.00953/∓0.25723，Size=(0.43,0.06,0.06)，Scale=1，层=WorkshopHit");
                Check(nearBox.center == Vector3.zero && farBox.center == Vector3.zero,
                    "两只 BoxCollider Center 归零，用子物体局部位置定位");
                Check(nearT.localRotation == Quaternion.identity && farT.localRotation == Quaternion.identity,
                    "两只 BoxCollider 子物体无旋转");

                if (wireA != null && wireB != null)
                {
                    var aBounds = LocalBounds(partHarness, wireA.GetComponent<MeshRenderer>());
                    var bBounds = LocalBounds(partHarness, wireB.GetComponent<MeshRenderer>());
                    Check(new Bounds(NearBoxCenter, NarrowBoxSize).Contains(aBounds.min) &&
                          new Bounds(NearBoxCenter, NarrowBoxSize).Contains(aBounds.max),
                        "近盒覆盖 WIREA 实测包围盒，且不是整机大盒");
                    Check(new Bounds(FarBoxCenter, NarrowBoxSize).Contains(bBounds.min) &&
                          new Bounds(FarBoxCenter, NarrowBoxSize).Contains(bBounds.max),
                        "远盒覆盖 WIREB 实测包围盒");
                    Check(BoxesOverlap(NearBoxCenter, FarBoxCenter, NarrowBoxSize, NarrowBoxSize) == false,
                        "两盒不重叠，中缝为无命中区");
                    var gapProbe = new Vector3(0f, 0f, 0f);
                    Check(!InsideBox(gapProbe, NearBoxCenter, NarrowBoxSize) && !InsideBox(gapProbe, FarBoxCenter, NarrowBoxSize),
                        "Part_Harness 局部中点 (0,0,0) 不在任一窄盒内");
                    var samplesInGap = 0;
                    for (var x = -0.19f; x <= 0.19f; x += 0.05f)
                    for (var y = -0.02f; y <= 0.02f; y += 0.02f)
                    for (var z = -0.22f; z <= 0.22f; z += 0.02f)
                    {
                        var p = new Vector3(x, y, z);
                        if (InsideBox(p, NearBoxCenter, NarrowBoxSize) || InsideBox(p, FarBoxCenter, NarrowBoxSize))
                            samplesInGap++;
                    }
                    Check(samplesInGap == 0, "中缝三维采样网格（在 HARNESS_HIT 两盒之间）全部不落入任一方盒");
                }
            }

            var simple = hitGo.GetComponent<XRSimpleInteractable>();
            Check(simple != null, "Hit_Harness 有唯一 XRSimpleInteractable");
            if (simple != null)
            {
                Check(simple.colliders.Count == 2 &&
                      simple.colliders[0] == nearT.GetComponent<BoxCollider>() &&
                      simple.colliders[1] == farT.GetComponent<BoxCollider>(),
                    "XRSimpleInteractable.Colliders 显式列表 = [Box_Near, Box_Far]，无遗留大盒");
                Check(simple.selectMode == InteractableSelectMode.Single, "选择模式 Single");
                Check(simple.interactionLayers.value == DefaultInteractionLayer, "Interaction Layers 含 Default");
                Check(!simple.allowGazeInteraction && !simple.allowGazeSelect, "未开放凝视选择");
                Check(simple.interactionManager == (managers.Length > 0 ? managers[0] : null),
                    "Interaction Manager 绑定场景唯一 Manager");
                Check(simple.selectEntered.GetPersistentEventCount() == 0,
                    "Select Entered Inspector 持久回调为空（代码注册）");
            }

            Check(UnityEngine.Object.FindObjectsOfType<XRSimpleInteractable>(true).Length == 1,
                "整个 C_Harness 场景只有一个 XRSimpleInteractable");
            Check(UnityEngine.Object.FindObjectsOfType<WorkshopTarget>(true).Length == 1,
                "整个 C_Harness 场景只有一个 WorkshopTarget");
            Check(UnityEngine.Object.FindObjectsOfType<XRGrabInteractable>(true).Length == 0,
                "场景没有 XRGrabInteractable");
            var activeHitColliders = UnityEngine.Object.FindObjectsOfType<Collider>(true)
                .Where(c => c.gameObject.layer == hitLayer && c.enabled && c.gameObject.activeInHierarchy).ToArray();
            Check(activeHitColliders.Length == 2 && activeHitColliders.Contains(nearT.GetComponent<BoxCollider>()) &&
                  activeHitColliders.Contains(farT.GetComponent<BoxCollider>()),
                $"WorkshopHit 层只有 Box_Near/Box_Far 两只启用的碰撞盒（实际 {activeHitColliders.Length}）");

            var targets = UnityEngine.Object.FindObjectsOfType<WorkshopTarget>(true);
            var target = targets.Length > 0 ? targets[0] : null;
            var flows = UnityEngine.Object.FindObjectsOfType<WorkshopFlow>(true);
            var flow = flows.Length > 0 ? flows[0] : null;
            Check(target != null && target.id == TargetId.Harness, "WorkshopTarget.id = Harness");
            Check(target != null && flow != null && target.flow == flow, "WorkshopTarget.flow 绑定场景唯一 Flow");
            Check(flow != null && flow.steps != null && flow.steps.Length == 1, "Flow 为单步 Harness 配置");
            if (flow != null && flow.steps != null && flow.steps.Length == 1)
            {
                var step = flow.steps[0];
                var endHarness = workbay.transform.Find("Poses/End_Harness");
                var lift = workbay.transform.Find("Poses/Lift_Harness");
                var above = workbay.transform.Find("Poses/Above_Tray01");
                var cue = partHarness.Find("Cue_Harness");
                Check(step.id == TargetId.Harness, "steps[0].id = Harness");
                Check(step.movingRoot == partHarness, "steps[0].movingRoot = EngineRoot/Part_Harness");
                Check(step.via != null && step.via.Length == 2 && step.via[0] == lift && step.via[1] == above,
                    "steps[0].via = [Poses/Lift_Harness, Poses/Above_Tray01]");
                Check(step.endPose == endHarness, "steps[0].endPose = Poses/End_Harness（独立静止根）");
                Check(step.hitRoot == hitGo, "steps[0].hitRoot = Hit_Harness（场景副本中的新增根）");
                Check(step.cue == cue, "steps[0].cue = Cue_Harness");
                Check(step.tint != null && step.tint.Length == 2 &&
                      step.tint.Contains(wireA.GetComponent<Renderer>()) && step.tint.Contains(wireB.GetComponent<Renderer>()),
                    "steps[0].tint = WIREA/WIREB 的 Renderer");
                Check(endHarness != null && !endHarness.IsChildOf(partHarness) && !partHarness.IsChildOf(endHarness) &&
                      hitHarness.IsChildOf(partHarness),
                    "endPose 不在 movingRoot 下；hitRoot 是 movingRoot 的子物体而不是其父级");
                Check(Mathf.Approximately(step.seconds, 1.1f), "steps[0].seconds = 1.1");
            }

            Debug.Log($"C3_VALIDATE_SUMMARY pass={passed} fail={failed}");
            if (failed > 0)
                throw new InvalidOperationException($"C3 自检失败 {failed} 项。");
            Debug.Log("C3_VALIDATE_OK");
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localCenter, int hitLayer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.layer = hitLayer;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = NarrowBoxSize;
            return go;
        }

        private static Bounds LocalBounds(Transform reference, MeshRenderer mr)
        {
            var mf = mr != null ? mr.GetComponent<MeshFilter>() : null;
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null)
                return mr != null ? mr.localBounds : new Bounds();
            var mb = mesh.bounds;
            var rel = reference.worldToLocalMatrix * mr.transform.localToWorldMatrix;
            var corners = new Vector3[8];
            var i = 0;
            var min = mb.min;
            var max = mb.max;
            for (var x = 0; x < 2; x++)
            for (var y = 0; y < 2; y++)
            for (var z = 0; z < 2; z++)
                corners[i++] = rel.MultiplyPoint3x4(new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z));
            var b = new Bounds(corners[0], Vector3.zero);
            foreach (var c in corners) b.Encapsulate(c);
            return b;
        }

        private static bool InsideBox(Vector3 p, Vector3 center, Vector3 size)
        {
            var h = size * 0.5f;
            return Mathf.Abs(p.x - center.x) < h.x && Mathf.Abs(p.y - center.y) < h.y && Mathf.Abs(p.z - center.z) < h.z;
        }

        private static bool BoxesOverlap(Vector3 c1, Vector3 c2, Vector3 s1, Vector3 s2)
        {
            var a = new Bounds(c1, s1);
            var b = new Bounds(c2, s2);
            return a.min.x < b.max.x && a.max.x > b.min.x &&
                   a.min.y < b.max.y && a.max.y > b.min.y &&
                   a.min.z < b.max.z && a.max.z > b.min.z;
        }

        private static string F(Vector3 v) => $"({v.x:0.#####},{v.y:0.00000},{v.z:0.00000})";
    }
}
