using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace WorkshopVR.Tests.Editor
{
    /// <summary>
    /// C2 可重复构建：无网格 PF_Hit、绑定 flow/id 的 WorkshopTarget 测试场景。
    /// 只写 Assets/Workshop/XR 与 Assets/Workshop/Tests/C。
    /// </summary>
    public static class C2FlowSceneBuilder
    {
        public const string HitPrefabPath = "Assets/Workshop/XR/PF_Hit.prefab";
        public const string FlowScenePath = "Assets/Workshop/Tests/C/C_Flow.unity";
        public const string RigPath = "Assets/Workshop/XR/PF_Rig.prefab";
        public const string ResetMaterialPath = "Assets/Workshop/Tests/C/M_ResetBlue.mat";
        public const int WorkshopHitLayer = 8;
        public const int DefaultInteractionLayer = 1;

        [MenuItem("Workshop C/C2 - 重建 PF_Hit 与流程测试场景")]
        public static void Build()
        {
            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            if (hitLayer < 0)
                throw new InvalidOperationException("缺少物理层 WorkshopHit。");
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (rigPrefab == null)
                throw new InvalidOperationException("缺少 PF_Rig.prefab，请先完成 C1。");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildHitPrefab(hitLayer);
            var hitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HitPrefabPath);

            // 地面与照明。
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

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.name = "PF_Rig";
            rig.transform.position = Vector3.zero;
            var manager = rig.GetComponentInChildren<XRInteractionManager>(true);

            var flowGo = new GameObject("Flow");
            var flow = flowGo.AddComponent<WorkshopFlow>();

            // 测试方块：Block_Hood / Block_Engine 是可动根；Block_Guard 是用来验证“错误目标/忙碌拒绝”的常驻测试目标。
            var blockHood = CreateTestBlock("Block_Hood", new Vector3(0f, 1.25f, 1.5f), Vector3.one * 0.25f, null);
            var blockEngine = CreateTestBlock("Block_Engine", new Vector3(0.35f, 1.25f, 1.5f), Vector3.one * 0.25f, null);
            var blockGuard = CreateTestBlock("Block_Guard", new Vector3(-0.35f, 1.25f, 1.5f), Vector3.one * 0.25f, null);

            var resetButton = CreateTestBlock("ResetButton", new Vector3(0f, 1.72f, 1.5f),
                new Vector3(0.32f, 0.10f, 0.06f), GetOrCreateResetMaterial());

            var endHood = new GameObject("End_Hood");
            endHood.transform.position = new Vector3(0.65f, 1.25f, 1.5f);
            var endEngine = new GameObject("End_Engine");
            endEngine.transform.position = new Vector3(0.65f, 1.25f, 1.15f);

            var hitHood = CreateHit(hitPrefab, blockHood.transform, "Hit_Hood", flow, manager, TargetId.Hood);
            var hitEngine = CreateHit(hitPrefab, blockEngine.transform, "Hit_Engine", flow, manager, TargetId.Engine);
            var hitGuard = CreateHit(hitPrefab, blockGuard.transform, "Hit_Guard", flow, manager, TargetId.Engine);
            var hitReset = CreateHit(hitPrefab, resetButton.transform, "Hit_Reset", flow, manager, TargetId.Reset);

            flow.steps = new[]
            {
                new StepSpec
                {
                    id = TargetId.Hood,
                    movingRoot = blockHood.transform,
                    via = new Transform[0],
                    endPose = endHood.transform,
                    hitRoot = hitHood,
                    cue = blockHood.transform,
                    tint = new[] { blockHood.GetComponent<Renderer>() },
                    seconds = 0.5f
                },
                new StepSpec
                {
                    id = TargetId.Engine,
                    movingRoot = blockEngine.transform,
                    via = new Transform[0],
                    endPose = endEngine.transform,
                    hitRoot = hitEngine,
                    cue = blockEngine.transform,
                    tint = new[] { blockEngine.GetComponent<Renderer>() },
                    seconds = 0.5f
                }
            };

            // 编辑态也保持与流程初态相同的激活形状；运行时由 WorkshopFlow 再按状态刷新。
            hitEngine.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, FlowScenePath))
                throw new InvalidOperationException("C_Flow.unity 保存失败。");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("C2_BUILD_OK scene=" + FlowScenePath + " hitPrefab=" + HitPrefabPath);
            ValidateScene();
        }

        [MenuItem("Workshop C/C2 - 校验 PF_Hit 与流程测试场景")]
        public static void ValidateScene()
        {
            var passed = 0;
            var failed = 0;
            void Check(bool ok, string label)
            {
                if (ok) { passed++; Debug.Log("C2_CHECK PASS " + label); }
                else { failed++; Debug.LogError("C2_CHECK FAIL " + label); }
            }

            var hitLayer = LayerMask.NameToLayer("WorkshopHit");
            Check(hitLayer == WorkshopHitLayer, "物理层 WorkshopHit=8");

            var hitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HitPrefabPath);
            Check(hitAsset != null, "PF_Hit.prefab 存在");
            Check(hitAsset != null && PrefabUtility.GetPrefabAssetType(hitAsset) == PrefabAssetType.Regular,
                "PF_Hit 是普通 Prefab（不是场景专属实例）");
            if (hitAsset != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(HitPrefabPath);
                try
                {
                    Check(contents.layer == hitLayer, "PF_Hit 根在 WorkshopHit 层");
                    Check(Vector3.Distance(contents.transform.localScale, Vector3.one) < 0.0001f, "PF_Hit 根无缩放");
                    Check(contents.transform.childCount == 0, "PF_Hit 根没有子物体");
                    var comps = contents.GetComponents<Component>();
                    Check(comps.Length == 4, $"PF_Hit 只有 Transform+BoxCollider+XRSimpleInteractable+WorkshopTarget（实际 {comps.Length} 个组件）");
                    Check(contents.GetComponent<MeshRenderer>() == null && contents.GetComponent<MeshFilter>() == null,
                        "PF_Hit 不带任何网格外观");
                    Check(contents.GetComponent<Rigidbody>() == null, "PF_Hit 不带刚体/重力");

                    var box = contents.GetComponent<BoxCollider>();
                    Check(box != null && !box.isTrigger && Vector3.Distance(box.center, Vector3.zero) < 0.0001f &&
                          Vector3.Distance(box.size, Vector3.one) < 0.0001f,
                        "PF_Hit 有明确 BoxCollider（非 Trigger，Center=0，Size=1，实例上按需调尺寸）");
                    var simple = contents.GetComponent<XRSimpleInteractable>();
                    Check(simple != null && simple.colliders.Count == 1 && simple.colliders[0] == box,
                        "PF_Hit 的 XRSimpleInteractable.Colliders 只引用自身 BoxCollider");
                    Check(simple != null && simple.selectMode == InteractableSelectMode.Single,
                        "PF_Hit 选择模式 Single");
                    Check(simple != null && simple.interactionLayers.value == DefaultInteractionLayer,
                        "PF_Hit Interaction Layers 含 Default");
                    Check(simple != null && !simple.allowGazeInteraction && !simple.allowGazeSelect,
                        "PF_Hit 未开放凝视选择");
                    Check(simple != null && simple.selectEntered.GetPersistentEventCount() == 0,
                        "PF_Hit Inspector Select Entered 为空（仅代码注册）");
                    var target = contents.GetComponent<WorkshopTarget>();
                    Check(target != null, "PF_Hit 挂有 WorkshopTarget");
                    Check(target != null && target.flow == null && target.id == TargetId.None,
                        "PF_Hit 预制体内 flow 为空、id=None，由 A 在场景实例上绑定");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }

            var scene = EditorSceneManager.OpenScene(FlowScenePath, OpenSceneMode.Single);
            Check(scene.IsValid() && scene.isLoaded, "C_Flow.unity 打开成功");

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
            Check(rigGo != null, "场景存在 PF_Rig 实例");
            if (rigGo != null)
            {
                var activeInteractors = rigGo.GetComponentsInChildren<XRBaseInteractor>(true)
                    .Where(i => i.isActiveAndEnabled).ToArray();
                Check(activeInteractors.Length == 1 && activeInteractors[0] is XRRayInteractor,
                    "PF_Rig 仍只有右手普通 Ray 一个启用的交互器");
            }

            var flows = UnityEngine.Object.FindObjectsOfType<WorkshopFlow>(true);
            Check(flows.Length == 1, $"场景只有一个 WorkshopFlow（实际 {flows.Length}）");
            var flow = flows.Length > 0 ? flows[0] : null;
            Check(flow != null && flow.steps != null && flow.steps.Length == 2, "Flow 有 Hood、Engine 两行测试步骤");

            GameObject FindDeep(string objectName)
            {
                var found = UnityEngine.Object.FindObjectsOfType<Transform>(true)
                    .FirstOrDefault(t => t.name == objectName);
                return found != null ? found.gameObject : null;
            }

            var hitHood = FindDeep("Hit_Hood");
            var hitEngine = FindDeep("Hit_Engine");
            var hitGuard = FindDeep("Hit_Guard");
            var hitReset = FindDeep("Hit_Reset");
            Check(hitHood != null && hitHood.activeSelf, "Hit_Hood 初始激活");
            Check(hitEngine != null && !hitEngine.activeSelf, "Hit_Engine 编辑态按流程初态关闭（运行时由 Flow 再刷新）");
            Check(hitGuard != null && hitGuard.activeSelf, "Hit_Guard 常驻激活（用于错误目标/忙碌拒绝验证）");
            Check(hitReset != null && hitReset.activeSelf, "Hit_Reset 常驻激活，独立于普通步骤");

            if (flow != null && flow.steps != null && flow.steps.Length == 2)
            {
                var s0 = flow.steps[0];
                var s1 = flow.steps[1];
                Check(s0.id == TargetId.Hood && s1.id == TargetId.Engine, "Flow 顺序为 Hood -> Engine");
                Check(s0.movingRoot != null && s0.movingRoot.name == "Block_Hood" &&
                      s0.endPose != null && s0.endPose.name == "End_Hood" &&
                      s0.hitRoot == hitHood, "第 1 行绑定 Block_Hood / End_Hood / Hit_Hood");
                Check(s1.movingRoot != null && s1.movingRoot.name == "Block_Engine" &&
                      s1.endPose != null && s1.endPose.name == "End_Engine" &&
                      s1.hitRoot == hitEngine, "第 2 行绑定 Block_Engine / End_Engine / Hit_Engine");
                Check(s0.via != null && s0.via.Length == 0 && s1.via != null && s1.via.Length == 0,
                    "两行 via 为空（瞬间到位测试）");
                Check(s0.hitRoot != s0.movingRoot && s0.endPose != s0.movingRoot &&
                      s1.hitRoot != s1.movingRoot && s1.endPose != s1.movingRoot,
                    "hitRoot / endPose 未误填成 movingRoot");
                Check(s0.endPose.parent == null && s1.endPose.parent == null &&
                      !s0.movingRoot.IsChildOf(s0.endPose) && !s1.movingRoot.IsChildOf(s1.endPose),
                    "End 姿态点是独立根，不随移动根移动");
                Check(s0.tint != null && s0.tint.Length == 1 && s1.tint != null && s1.tint.Length == 1,
                    "tint 数组可留空或指向测试渲染器；此处各有 1 个测试渲染器");
                Check(s0.hitRoot != s1.hitRoot, "两行普通 hitRoot 不同");
            }

            var targets = UnityEngine.Object.FindObjectsOfType<WorkshopTarget>(true);
            Check(targets.Length == 4, $"场景有 4 个 WorkshopTarget 实例（实际 {targets.Length}）");
            if (flow != null)
            {
                CheckTarget(targets, hitHood, flow, TargetId.Hood, "Hit_Hood", Check);
                CheckTarget(targets, hitEngine, flow, TargetId.Engine, "Hit_Engine", Check);
                CheckTarget(targets, hitGuard, flow, TargetId.Engine, "Hit_Guard", Check);
                CheckTarget(targets, hitReset, flow, TargetId.Reset, "Hit_Reset", Check);
            }
            Check(targets.All(t => t.transform.GetComponent<XRSimpleInteractable>() != null &&
                                   t.transform.GetComponent<XRSimpleInteractable>().selectEntered.GetPersistentEventCount() == 0),
                "所有 WorkshopTarget 场景实例的 Select Entered 持久回调为空");

            if (hitAsset != null)
            {
                foreach (var hit in new[] { hitHood, hitEngine, hitGuard, hitReset })
                {
                    Check(hit != null && PrefabUtility.GetCorrespondingObjectFromSource(hit) == hitAsset,
                        $"{hit?.name} 是 PF_Hit 的 Prefab 实例（未改源 Prefab）");
                    var box = hit != null ? hit.GetComponent<BoxCollider>() : null;
                    Check(box != null && !box.isTrigger && Vector3.Distance(box.size, Vector3.one) < 0.0001f,
                        $"{hit?.name} BoxCollider 非 Trigger，实例沿用 Size=1 并按父级缩放贴合外观");
                }
            }

            var resetButton = GameObject.Find("ResetButton");
            var resetRenderer = resetButton != null ? resetButton.GetComponent<Renderer>() : null;
            var resetMaterial = AssetDatabase.LoadAssetAtPath<Material>(ResetMaterialPath);
            Check(resetRenderer != null && resetMaterial != null && resetRenderer.sharedMaterial == resetMaterial,
                "ResetButton 的可见蓝牌面与 Hit_Reset 碰撞盒使用同一整面尺寸");
            Check(resetButton != null && hitReset != null && hitReset.transform.parent == resetButton.transform &&
                  Vector3.Distance(hitReset.transform.localPosition, Vector3.zero) < 0.0001f &&
                  Vector3.Distance(hitReset.transform.localScale, Vector3.one) < 0.0001f,
                "Hit_Reset 位于 ResetButton 中心、局部缩放为 1");
            Check(resetButton != null && flow != null && flow.steps != null &&
                  flow.steps.All(s => s.hitRoot != hitReset), "Hit_Reset 不属于 steps，不会被流程按步骤禁用");

            Debug.Log($"C2_VALIDATE_SUMMARY pass={passed} fail={failed}");
            if (failed > 0)
                throw new InvalidOperationException($"C2 自检失败 {failed} 项。");
            Debug.Log("C2_VALIDATE_OK");
        }

        private static void CheckTarget(WorkshopTarget[] targets, GameObject hit, WorkshopFlow flow, TargetId expectedId,
            string hitName, Action<bool, string> check)
        {
            var target = hit != null ? hit.GetComponent<WorkshopTarget>() : null;
            check(target != null && target.flow == flow && target.id == expectedId,
                $"{hitName}.WorkshopTarget flow=Flow，id={expectedId}");
            var simple = hit != null ? hit.GetComponent<XRSimpleInteractable>() : null;
            check(simple != null && simple.colliders.Count == 1 && simple.colliders[0] == hit.GetComponent<BoxCollider>(),
                $"{hitName} 的 XRSimpleInteractable 只用自身 BoxCollider");
            check(simple != null && simple.interactionManager != null, $"{hitName}.Interaction Manager 已绑定");
            check(hit != null && hit.layer == WorkshopHitLayer, $"{hitName} 在 WorkshopHit 层");
        }

        private static void BuildHitPrefab(int hitLayer)
        {
            var root = new GameObject("PF_Hit");
            root.layer = hitLayer;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = Vector3.one;

            var simple = root.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(box);
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;

            var target = root.AddComponent<WorkshopTarget>();
            target.flow = null;
            target.id = TargetId.None;

            var asset = PrefabUtility.SaveAsPrefabAsset(root, HitPrefabPath, out var saved);
            if (!saved || asset == null)
                throw new InvalidOperationException("PF_Hit.prefab 保存失败。");
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject CreateTestBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.rotation = Quaternion.identity;
            cube.transform.localScale = scale;
            if (material != null)
                cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static Material GetOrCreateResetMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ResetMaterialPath);
            if (material == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null)
                    throw new InvalidOperationException("找不到 Standard 着色器。");
                material = new Material(shader);
                material.name = "M_ResetBlue";
                material.color = new Color(0.10f, 0.40f, 0.95f, 1f);
                AssetDatabase.CreateAsset(material, ResetMaterialPath);
            }
            else
            {
                material.color = new Color(0.10f, 0.40f, 0.95f, 1f);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        private static GameObject CreateHit(GameObject hitPrefab, Transform parent, string name, WorkshopFlow flow,
            XRInteractionManager manager, TargetId id)
        {
            var hit = (GameObject)PrefabUtility.InstantiatePrefab(hitPrefab, parent);
            hit.name = name;
            hit.transform.localPosition = Vector3.zero;
            hit.transform.localRotation = Quaternion.identity;
            hit.transform.localScale = Vector3.one;
            var target = hit.GetComponent<WorkshopTarget>();
            target.flow = flow;
            target.id = id;
            var simple = hit.GetComponent<XRSimpleInteractable>();
            simple.interactionManager = manager;
            return hit;
        }
    }
}
