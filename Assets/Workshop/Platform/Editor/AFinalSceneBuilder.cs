using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using Unity.XR.PXR;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using WorkshopVR;

namespace WorkshopA
{
    /// <summary>
    /// A3 final assembly for the three-step first presentation:
    /// Hood -> Engine -> Harness, plus always-available Reset and GuideView.
    /// </summary>
    public static class AFinalSceneBuilder
    {
        private const string MainScenePath = "Assets/Workshop/Main/Workshop.unity";
        private const string WorkbayPath = "Assets/Workshop/Art/G82_V8/PF_Workbay.prefab";
        private const string RigPath = "Assets/Workshop/XR/PF_Rig.prefab";
        private const string HitPath = "Assets/Workshop/XR/PF_Hit.prefab";
        private const string GuidePath = "Assets/Workshop/Guide/PF_Guide.prefab";
        private const string ApkPath = @"D:\VR\V8WorkshopVR\Builds\V8Workshop-three-step.apk";
        private const string ReportPath = @"D:\VR\V8WorkshopVR\Builds\three_step_build_report.json";
        private const int WorkshopHitLayer = 8;
        private const int DefaultInteractionLayer = 1;

        private static readonly Vector3 NearHarnessCenter =
            new Vector3(0.00953f, 0f, -0.25723f);
        private static readonly Vector3 FarHarnessCenter =
            new Vector3(-0.00953f, 0f, 0.25723f);
        private static readonly Vector3 HarnessBoxSize =
            new Vector3(0.43f, 0.06f, 0.06f);

        [MenuItem("Workshop A/A3 - Build Final Three-Step Scene")]
        public static void BuildFinalThreeStepScene()
        {
            int hitLayer = LayerMask.NameToLayer("WorkshopHit");
            if (hitLayer != WorkshopHitLayer)
                throw new InvalidOperationException(
                    $"WorkshopHit 层应为 {WorkshopHitLayer}，实际 {hitLayer}。"
                );

            GameObject workbayPrefab = LoadRequired(WorkbayPath);
            GameObject rigPrefab = LoadRequired(RigPath);
            GameObject hitPrefab = LoadRequired(HitPath);
            GameObject guidePrefab = LoadRequired(GuidePath);

            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            ConfigureRendering();

            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.name = "PF_Rig";
            rig.transform.position = Vector3.zero;
            rig.transform.rotation = Quaternion.identity;
            XRInteractionManager interactionManager =
                rig.GetComponentInChildren<XRInteractionManager>(true);
            if (interactionManager == null)
                throw new InvalidOperationException("PF_Rig 缺少 XRInteractionManager。");

            XROrigin origin = rig.GetComponentInChildren<XROrigin>(true);
            if (origin != null)
            {
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                if (origin.GetComponent<PXR_Manager>() == null)
                    origin.gameObject.AddComponent<PXR_Manager>();
            }
            else
            {
                Debug.LogWarning("[A3] PF_Rig 未找到 XROrigin，无法设置 Floor。");
            }

            GameObject workbay = (GameObject)PrefabUtility.InstantiatePrefab(workbayPrefab);
            workbay.name = "PF_Workbay";
            workbay.transform.position = Vector3.zero;
            workbay.transform.rotation = Quaternion.identity;

            GameObject guide = (GameObject)PrefabUtility.InstantiatePrefab(guidePrefab);
            guide.name = "PF_Guide";
            guide.transform.position = Vector3.zero;
            guide.transform.rotation = Quaternion.identity;
            GuideView guideView = guide.GetComponent<GuideView>();
            if (guideView == null)
                throw new InvalidOperationException("PF_Guide 根缺少 GuideView。");

            GameObject flowGo = new GameObject("Flow");
            WorkshopFlow flow = flowGo.AddComponent<WorkshopFlow>();

            Transform hoodPivot = FindRequired(workbay.transform, "HoodPivot");
            Transform engineRoot = FindRequired(workbay.transform, "EngineRoot");
            Transform partHarness = FindRequired(engineRoot, "Part_Harness");
            Transform poses = FindRequired(workbay.transform, "Poses");

            Transform endHood = FindRequired(poses, "End_Hood");
            Transform liftEngine = FindRequired(poses, "Lift_Engine");
            Transform aboveBench = FindRequired(poses, "Above_Bench");
            Transform endEngine = FindRequired(poses, "End_Engine");
            Transform liftHarness = FindRequired(poses, "Lift_Harness");
            Transform aboveTray01 = FindRequired(poses, "Above_Tray01");
            Transform endHarness = FindRequired(poses, "End_Harness");

            Transform cueHood = FindRequired(workbay.transform, "Cue_Hood");
            Transform cueEngine = FindRequired(workbay.transform, "Cue_Engine");
            Transform cueHarness = FindRequired(partHarness, "Cue_Harness");
            Transform wireA = FindRequired(partHarness, "WIREA");
            Transform wireB = FindRequired(partHarness, "WIREB");

            Bounds hoodBounds = CombinedBounds(hoodPivot);
            Vector3 hoodPoint = new Vector3(
                hoodBounds.center.x,
                hoodBounds.max.y + 0.02f,
                hoodBounds.min.z + Mathf.Min(0.18f, hoodBounds.extents.z * 0.35f)
            );
            Vector3 hoodSize = new Vector3(
                Mathf.Clamp(hoodBounds.size.x * 0.72f, 0.70f, 1.25f),
                0.28f,
                0.46f
            );

            Bounds engineBounds = CombinedBounds(engineRoot);
            Vector3 enginePoint = new Vector3(
                engineBounds.center.x,
                engineBounds.center.y + 0.06f,
                engineBounds.center.z
            );
            Vector3 engineSize = new Vector3(
                Mathf.Clamp(engineBounds.size.x * 0.68f, 0.50f, 0.78f),
                Mathf.Clamp(engineBounds.size.y * 0.54f, 0.42f, 0.62f),
                Mathf.Clamp(engineBounds.size.z * 0.55f, 0.52f, 0.82f)
            );

            GameObject hitHood = CreateHit(
                hitPrefab, hoodPivot, "Hit_Hood", hoodPoint, hoodSize,
                flow, interactionManager, TargetId.Hood
            );
            GameObject hitEngine = CreateHit(
                hitPrefab, engineRoot, "Hit_Engine", enginePoint, engineSize,
                flow, interactionManager, TargetId.Engine
            );
            GameObject hitHarness = CreateHarnessHit(
                partHarness, flow, interactionManager
            );

            GameObject resetSign = FindRequired(guide.transform, "ResetSign").gameObject;
            Transform plate = FindRequired(resetSign.transform, "Plate");
            Collider resetCollider = plate.GetComponent<Collider>();
            if (resetCollider == null)
                throw new InvalidOperationException("PF_Guide/ResetSign/Plate 缺少 Collider。");
            ConfigureResetTarget(
                resetSign, resetCollider, flow, interactionManager
            );

            Renderer[] engineTints = FilterEmphasisRenderers(
                FindOptional(engineRoot, "Base") ?? engineRoot
            );
            Renderer[] harnessTints = new[]
            {
                wireA.GetComponent<Renderer>(),
                wireB.GetComponent<Renderer>()
            }.Where(r => r != null).ToArray();

            flow.steps = new[]
            {
                new StepSpec
                {
                    id = TargetId.Hood,
                    movingRoot = hoodPivot,
                    via = Array.Empty<Transform>(),
                    endPose = endHood,
                    hitRoot = hitHood,
                    cue = cueHood,
                    tint = Array.Empty<Renderer>(),
                    seconds = 0.8f
                },
                new StepSpec
                {
                    id = TargetId.Engine,
                    movingRoot = engineRoot,
                    via = new[] { liftEngine, aboveBench },
                    endPose = endEngine,
                    hitRoot = hitEngine,
                    cue = cueEngine,
                    tint = engineTints,
                    seconds = 2.2f
                },
                new StepSpec
                {
                    id = TargetId.Harness,
                    movingRoot = partHarness,
                    via = new[] { liftHarness, aboveTray01 },
                    endPose = endHarness,
                    hitRoot = hitHarness,
                    cue = cueHarness,
                    tint = harnessTints,
                    seconds = 1.1f
                }
            };

            guideView.flow = flow;
            guideView.previewAutoPlay = false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MainScenePath))
                throw new InvalidOperationException("保存正式 Workshop.unity 失败。");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[A3] scene saved. hoodCenter={hoodPoint} hoodSize={hoodSize}; " +
                $"engineCenter={enginePoint} engineSize={engineSize}; " +
                $"engineTints={engineTints.Length}; harnessTints={harnessTints.Length}"
            );
            ValidateFinalScene();
        }

        [MenuItem("Workshop A/A3 - Validate Final Scene")]
        public static void ValidateFinalScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            WorkshopFlow flow = FindSingle<WorkshopFlow>();
            GuideView guide = FindSingle<GuideView>();
            XRInteractionManager manager = FindSingle<XRInteractionManager>();

            Require(flow != null, "场景缺少唯一 WorkshopFlow。");
            Require(guide != null, "场景缺少唯一 GuideView。");
            Require(manager != null, "场景缺少唯一 XRInteractionManager。");
            Require(flow.steps != null && flow.steps.Length == 3, "Flow 必须配置三步。");
            Require(guide.flow == flow, "GuideView.flow 未绑定唯一 Flow。");
            Require(!guide.previewAutoPlay, "正式场景必须关闭 Preview Auto Play。");

            ExpectStep(flow.steps[0], TargetId.Hood, "HoodPivot", "End_Hood", "Hit_Hood", "Cue_Hood", 0.8f);
            ExpectStep(flow.steps[1], TargetId.Engine, "EngineRoot", "End_Engine", "Hit_Engine", "Cue_Engine", 2.2f);
            ExpectStep(flow.steps[2], TargetId.Harness, "Part_Harness", "End_Harness", "Hit_Harness", "Cue_Harness", 1.1f);
            Require(flow.steps[1].via != null && flow.steps[1].via.Length == 2, "Engine via 必须为两点。");
            Require(flow.steps[2].via != null && flow.steps[2].via.Length == 2, "Harness via 必须为两点。");

            WorkshopTarget[] targets = UnityEngine.Object.FindObjectsOfType<WorkshopTarget>(true);
            Require(targets.Length == 4, $"正式场景应有 4 个 WorkshopTarget，实际 {targets.Length}。");
            Require(targets.All(t => t.flow == flow), "存在未绑定同一 Flow 的 WorkshopTarget。");
            Require(targets.Count(t => t.id == TargetId.Reset) == 1, "必须存在一个 Reset 目标。");
            Require(targets.Count(t => t.id == TargetId.Hood) == 1, "必须存在一个 Hood 目标。");
            Require(targets.Count(t => t.id == TargetId.Engine) == 1, "必须存在一个 Engine 目标。");
            Require(targets.Count(t => t.id == TargetId.Harness) == 1, "必须存在一个 Harness 目标。");

            XRSimpleInteractable[] simples = UnityEngine.Object.FindObjectsOfType<XRSimpleInteractable>(true);
            Require(simples.Length == 4, $"正式场景应有 4 个 XRSimpleInteractable，实际 {simples.Length}。");
            Require(simples.All(s => s.interactionManager == manager), "存在未绑定唯一 XRInteractionManager 的交互区。");
            Require(simples.All(s => s.selectEntered.GetPersistentEventCount() == 0), "Select Entered 持久回调必须为空。");

            PXR_Manager[] pxr = UnityEngine.Object.FindObjectsOfType<PXR_Manager>(true);
            Require(pxr.Length == 1, $"正式场景应有一个 PXR_Manager，实际 {pxr.Length}。");
            XROrigin origin = FindSingle<XROrigin>();
            Require(
                origin != null && origin.RequestedTrackingOriginMode == XROrigin.TrackingOriginMode.Floor,
                "XROrigin 必须请求 Floor Tracking Origin。"
            );

            Require(GameObject.Find("A_PlaceholderCarHead") == null, "正式场景仍含 A 占位车头。");
            Require(GameObject.Find("Temporary Preview Camera") == null, "正式场景仍含 A 临时预览相机。");
            Require(GameObject.Find("PF_Workbay") != null, "缺少 PF_Workbay 实例。");
            Require(GameObject.Find("PF_Rig") != null, "缺少 PF_Rig 实例。");
            Require(GameObject.Find("PF_Guide") != null, "缺少 PF_Guide 实例。");

            Debug.Log(
                $"A3_VALIDATE_OK scene={scene.path} steps=3 targets=4 simples=4 " +
                $"guideFlow={guide.flow.name} pxr={pxr.Length}"
            );
        }

        [MenuItem("Workshop A/A3 - Build Final PICO Three-Step APK")]
        public static void BuildFinalApk()
        {
            BuildFinalThreeStepScene();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            File.WriteAllText(
                ReportPath,
                "{\n" +
                $"  \"result\": \"{report.summary.result}\",\n" +
                $"  \"errors\": {report.summary.totalErrors},\n" +
                $"  \"warnings\": {report.summary.totalWarnings},\n" +
                $"  \"size_bytes\": {report.summary.totalSize},\n" +
                $"  \"build_seconds\": {report.summary.totalTime.TotalSeconds:F2},\n" +
                $"  \"scene\": \"{MainScenePath}\"\n" +
                "}\n"
            );
            Debug.Log($"A3_BUILD result={report.summary.result} errors={report.summary.totalErrors}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 2);
        }

        private static void ConfigureRendering()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.77f, 0.85f, 1f);
            RenderSettings.reflectionIntensity = 0.35f;

            GameObject lightGo = new GameObject("A_MainKeyLight");
            lightGo.transform.rotation = Quaternion.Euler(51f, -23f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.07f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.65f;
        }

        private static GameObject CreateHit(
            GameObject prefab,
            Transform parent,
            string name,
            Vector3 worldCenter,
            Vector3 size,
            WorkshopFlow flow,
            XRInteractionManager manager,
            TargetId id
        )
        {
            GameObject hit = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            hit.name = name;
            hit.layer = WorkshopHitLayer;
            hit.transform.position = worldCenter;
            hit.transform.localRotation = Quaternion.identity;
            hit.transform.localScale = Vector3.one;
            BoxCollider box = hit.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
            box.isTrigger = false;
            XRSimpleInteractable simple = hit.GetComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(box);
            simple.interactionManager = manager;
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;
            WorkshopTarget target = hit.GetComponent<WorkshopTarget>();
            target.flow = flow;
            target.id = id;
            return hit;
        }

        private static GameObject CreateHarnessHit(
            Transform partHarness,
            WorkshopFlow flow,
            XRInteractionManager manager
        )
        {
            GameObject hit = new GameObject("Hit_Harness");
            hit.transform.SetParent(partHarness, false);
            hit.transform.localPosition = Vector3.zero;
            hit.transform.localRotation = Quaternion.identity;
            hit.transform.localScale = Vector3.one;
            hit.layer = WorkshopHitLayer;

            BoxCollider near = CreateChildBox(
                hit.transform, "Box_Near", NearHarnessCenter
            );
            BoxCollider far = CreateChildBox(
                hit.transform, "Box_Far", FarHarnessCenter
            );

            XRSimpleInteractable simple = hit.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(near);
            simple.colliders.Add(far);
            simple.interactionManager = manager;
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;

            WorkshopTarget target = hit.AddComponent<WorkshopTarget>();
            target.flow = flow;
            target.id = TargetId.Harness;
            return hit;
        }

        private static BoxCollider CreateChildBox(
            Transform parent,
            string name,
            Vector3 localPosition
        )
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.layer = WorkshopHitLayer;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = HarnessBoxSize;
            box.isTrigger = false;
            return box;
        }

        private static void ConfigureResetTarget(
            GameObject resetSign,
            Collider plateCollider,
            WorkshopFlow flow,
            XRInteractionManager manager
        )
        {
            resetSign.layer = WorkshopHitLayer;
            plateCollider.gameObject.layer = WorkshopHitLayer;
            XRSimpleInteractable simple =
                resetSign.GetComponent<XRSimpleInteractable>() ??
                resetSign.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear();
            simple.colliders.Add(plateCollider);
            simple.interactionManager = manager;
            simple.selectMode = InteractableSelectMode.Single;
            simple.interactionLayers = DefaultInteractionLayer;
            simple.allowGazeInteraction = false;
            simple.allowGazeSelect = false;
            WorkshopTarget target =
                resetSign.GetComponent<WorkshopTarget>() ??
                resetSign.AddComponent<WorkshopTarget>();
            target.flow = flow;
            target.id = TargetId.Reset;
        }

        private static Renderer[] FilterEmphasisRenderers(Transform root)
        {
            return root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r != null &&
                            r.sharedMaterial != null &&
                            r.sharedMaterial.HasProperty("_Emphasis"))
                .ToArray();
        }

        private static Bounds CombinedBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException($"{root.name} 没有 Renderer，无法计算命中范围。");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void ExpectStep(
            StepSpec step,
            TargetId id,
            string movingName,
            string endName,
            string hitName,
            string cueName,
            float seconds
        )
        {
            Require(step.id == id, $"步骤 {id} ID 错误。");
            Require(step.movingRoot != null && step.movingRoot.name == movingName, $"{id} movingRoot 错误。");
            Require(step.endPose != null && step.endPose.name == endName, $"{id} endPose 错误。");
            Require(step.hitRoot != null && step.hitRoot.name == hitName, $"{id} hitRoot 错误。");
            Require(step.cue != null && step.cue.name == cueName, $"{id} cue 错误。");
            Require(Mathf.Abs(step.seconds - seconds) < 0.001f, $"{id} seconds 错误。");
            Require(step.hitRoot != step.movingRoot.gameObject, $"{id} hitRoot 不能等于 movingRoot。");
        }

        private static GameObject LoadRequired(string path)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                throw new InvalidOperationException($"缺少资产：{path}");
            return asset;
        }

        private static Transform FindOptional(Transform root, string name)
        {
            return FindDeep(root, name);
        }

        private static Transform FindRequired(Transform root, string name)
        {
            Transform found = FindDeep(root, name);
            if (found == null)
                throw new InvalidOperationException($"{root.name} 下缺少 {name}。");
            return found;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static T FindSingle<T>() where T : UnityEngine.Object
        {
            T[] found = UnityEngine.Object.FindObjectsOfType<T>(true);
            if (found.Length > 1)
                throw new InvalidOperationException(
                    $"{typeof(T).Name} 应唯一，实际 {found.Length} 个。"
                );
            return found.FirstOrDefault();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("[A3 VALIDATE] " + message);
        }
    }
}
