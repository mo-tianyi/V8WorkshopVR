#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorkshopVR;

namespace WorkshopD
{
    /// <summary>
    /// 生成只用基础体的 D_Flow 占位测试场景。只写 Tests/D 下的场景，
    /// 不读取 B 的真实模型，也不引用 C/E/XR/PICO 的任何脚本或资源。
    /// </summary>
    public static class DFlowTestSceneBuilder
    {
        public const string ScenePath = "Assets/Workshop/Tests/D/D_Flow.unity";

        [MenuItem("Workshop D/Rebuild D_Flow Test Scene")]
        private static void RebuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("D_Flow", "请先退出 Play 模式，再重建 D_Flow 测试场景。", "好");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Build();
        }

        /// <summary>供菜单和 Unity -executeMethod 调用。</summary>
        public static void Build()
        {
            string directory = Path.GetDirectoryName(ScenePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 静态环境：只用基础体。所有碰撞盒都会被移除，也不放在 WorkshopHit 层。
            Transform environment = new GameObject("Environment").transform;
            CreateBox("Ground", environment, new Vector3(0.60f, -0.025f, 1.40f), new Vector3(4.60f, 0.05f, 3.80f));
            CreateBox("CarBody", environment, new Vector3(-0.68f, 0.275f, 1.475f), new Vector3(1.30f, 0.55f, 1.35f));
            CreateBox("BenchTop", environment, new Vector3(0.70f, 0.74f, 1.48f), new Vector3(1.50f, 0.08f, 1.10f));
            CreateBox("BenchLeg_FL", environment, new Vector3(0.05f, 0.35f, 1.03f), new Vector3(0.08f, 0.70f, 0.08f));
            CreateBox("BenchLeg_FR", environment, new Vector3(1.35f, 0.35f, 1.03f), new Vector3(0.08f, 0.70f, 0.08f));
            CreateBox("BenchLeg_BL", environment, new Vector3(0.05f, 0.35f, 1.93f), new Vector3(0.08f, 0.70f, 0.08f));
            CreateBox("BenchLeg_BR", environment, new Vector3(1.35f, 0.35f, 1.93f), new Vector3(0.08f, 0.70f, 0.08f));
            CreateBox("Tray1", environment, new Vector3(1.95f, 0.575f, 1.20f), new Vector3(0.75f, 0.05f, 0.60f));
            CreateBox("TrayStand", environment, new Vector3(1.95f, 0.275f, 1.20f), new Vector3(0.55f, 0.55f, 0.40f));

            // HoodPivot 位于靠挡风玻璃的后沿，盖板向车头 -Z 方向伸出。
            Transform hoodPivot = new GameObject("HoodPivot").transform;
            hoodPivot.position = new Vector3(-0.68f, 1.22f, 2.08f);
            GameObject hoodMesh = CreateBox("HoodMesh", hoodPivot, new Vector3(0f, 0f, -0.58f), new Vector3(1.20f, 0.06f, 1.20f));

            // EngineRoot 用底部基准：根在发动机底面，车舱内和台面上的根高度可直接对应。
            Transform engineRoot = new GameObject("EngineRoot").transform;
            engineRoot.position = new Vector3(-0.68f, 0.55f, 1.48f);
            GameObject engineBase = CreateBox("Base", engineRoot, new Vector3(0f, 0.20f, 0f), new Vector3(0.55f, 0.40f, 0.60f));

            // 线束占位：Part_Harness 是空根，两条细长条一起跟随、一起被拆下。
            Transform partHarness = new GameObject("Part_Harness").transform;
            partHarness.SetParent(engineRoot, false);
            partHarness.localPosition = new Vector3(0f, 0.44f, 0f);
            GameObject harnessNear = CreateBox("HarnessNear", partHarness, new Vector3(0f, 0f, -0.23f), new Vector3(0.42f, 0.05f, 0.05f));
            GameObject harnessFar = CreateBox("HarnessFar", partHarness, new Vector3(0f, 0f, 0.23f), new Vector3(0.42f, 0.05f, 0.05f));

            // 静止姿态点：不挂在任何会动的根下。
            Transform poses = new GameObject("Poses").transform;

            Transform endHood = CreateEmpty("End_Hood", poses);
            endHood.position = hoodPivot.position;
            endHood.rotation = Quaternion.Euler(80f, 0f, 0f);

            Transform liftEngine = CreateEmpty("Lift_Engine", poses);
            liftEngine.position = new Vector3(-0.68f, 1.30f, 1.48f);

            Transform aboveBench = CreateEmpty("Above_Bench", poses);
            aboveBench.position = new Vector3(0.70f, 1.30f, 1.48f);

            Transform endEngine = CreateEmpty("End_Engine", poses);
            endEngine.position = new Vector3(0.70f, 0.78f, 1.48f);

            // Part_Harness 在整机已落到工作台后的世界位置是 (0.70, 1.22, 1.48)。
            Transform liftHarness = CreateEmpty("Lift_Harness", poses);
            liftHarness.position = new Vector3(0.70f, 1.57f, 1.48f);

            // Tray1 顶面 Y=0.60，线束条半高 0.025，留 0.005 间隙。
            Transform endHarness = CreateEmpty("End_Harness", poses);
            endHarness.position = new Vector3(1.95f, 0.63f, 1.20f);

            // Cue 跟着各自的目标移动根走；Hit 是独立的空子物体，不承担外观。
            Transform cueHood = CreateEmpty("Cue_Hood", hoodPivot);
            cueHood.localPosition = new Vector3(0f, 0.05f, -1.12f);

            Transform cueEngine = CreateEmpty("Cue_Engine", engineRoot);
            cueEngine.localPosition = new Vector3(0f, 0.50f, 0f);

            Transform cueHarness = CreateEmpty("Cue_Harness", partHarness);
            cueHarness.localPosition = new Vector3(0f, 0.05f, -0.23f);

            GameObject hitHood = CreateEmpty("Hit_Hood", hoodPivot).gameObject;
            hitHood.transform.localPosition = new Vector3(0f, 0f, -0.58f);

            GameObject hitEngine = CreateEmpty("Hit_Engine", engineRoot).gameObject;
            hitEngine.transform.localPosition = new Vector3(0f, 0.20f, 0f);

            GameObject hitHarness = CreateEmpty("Hit_Harness", partHarness).gameObject;
            hitHarness.transform.localPosition = Vector3.zero;

            WorkshopFlow flow = new GameObject("Flow").AddComponent<WorkshopFlow>();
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
                    tint = new Renderer[] { hoodMesh.GetComponent<Renderer>() },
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
                    tint = new Renderer[] { engineBase.GetComponent<Renderer>() },
                    seconds = 2.2f
                },
                new StepSpec
                {
                    id = TargetId.Harness,
                    movingRoot = partHarness,
                    via = new[] { liftHarness },
                    endPose = endHarness,
                    hitRoot = hitHarness,
                    cue = cueHarness,
                    tint = new Renderer[]
                    {
                        harnessNear.GetComponent<Renderer>(),
                        harnessFar.GetComponent<Renderer>()
                    },
                    seconds = 1.1f
                }
            };

            // 仅用于在 Game 视图里看清基础体，不是 XR Rig，也不带 PICO 或 XRI 组件。
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0.35f, 1.80f, -2.00f);
            cameraObject.transform.LookAt(new Vector3(0.45f, 0.90f, 1.50f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.12f, 0.15f, 1f);
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;

            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("DFlowTestSceneBuilder: 保存失败 " + ScenePath);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DFlowTestSceneBuilder: 已生成 " + ScenePath + "，steps=3（Hood → Engine → Harness），仅使用基础体。");
        }

        private static Transform CreateEmpty(string objectName, Transform parent)
        {
            var gameObject = new GameObject(objectName);
            gameObject.transform.SetParent(parent, false);
            return gameObject.transform;
        }

        private static GameObject CreateBox(string objectName, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gameObject.name = objectName;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = Quaternion.identity;
            gameObject.transform.localScale = localScale;

            Collider collider = gameObject.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }

            return gameObject;
        }
    }
}
#endif
