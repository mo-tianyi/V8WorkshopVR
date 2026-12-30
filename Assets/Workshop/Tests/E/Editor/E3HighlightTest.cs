using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorkshopVR.EditorTools
{
    /// <summary>
    /// E3 高亮 Play 测试的装配器：建立临时场景（不保存）——
    /// 两个共用 V8 Alloy 材质的方块、真实 WorkshopFlow（三步）、PF_Guide 实例、E3HighlightProbe。
    /// 运行：Unity.exe -batchmode -projectPath &lt;项目&gt; -executeMethod WorkshopVR.EditorTools.E3HighlightTest.Run -logFile &lt;log&gt;
    /// </summary>
    public static class E3HighlightTest
    {
        private const string SharedMatPath = "Assets/Workshop/Tests/E/Materials/M_E3Shared.mat";
        private const string PrefabPath = "Assets/Workshop/Guide/PF_Guide.prefab";

        public static void Run()
        {
            Material shared = AssetDatabase.LoadAssetAtPath<Material>(SharedMatPath);
            if (shared == null)
            {
                Shader sh = Shader.Find("WorkshopB/V8 Alloy");
                if (sh == null) throw new Exception("找不到 Shader：WorkshopB/V8 Alloy（V8Alloy.shader 未导入？）");
                shared = new Material(sh) { name = "M_E3Shared" };
                shared.SetFloat("_Emphasis", 0f);
                AssetDatabase.CreateAsset(shared, SharedMatPath);
                AssetDatabase.SaveAssets();
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cubeA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeA.name = "CubeA";
            cubeA.transform.position = new Vector3(-0.8f, 1.0f, 1.2f);
            cubeA.transform.localScale = Vector3.one * 0.25f;
            Renderer ra = cubeA.GetComponent<Renderer>();
            ra.sharedMaterial = shared;

            GameObject cubeB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeB.name = "CubeB";
            cubeB.transform.position = new Vector3(0.8f, 1.0f, 1.2f);
            cubeB.transform.localScale = Vector3.one * 0.25f;
            Renderer rb = cubeB.GetComponent<Renderer>();
            rb.sharedMaterial = shared;

            Transform endA = new GameObject("EndA").transform;
            endA.position = new Vector3(0.8f, 1.0f, 1.2f);
            Transform endB = new GameObject("EndB").transform;
            endB.position = new Vector3(-0.8f, 1.0f, 1.2f);
            Transform endA2 = new GameObject("EndA2").transform;
            endA2.position = new Vector3(0.8f, 1.0f, 2.0f);

            GameObject hit0 = new GameObject("Hit0");
            GameObject hit1 = new GameObject("Hit1");
            GameObject hit2 = new GameObject("Hit2");

            Transform cue0 = new GameObject("Cue0").transform;
            cue0.position = new Vector3(-0.8f, 1.25f, 1.2f);
            Transform cue1 = new GameObject("Cue1").transform;
            cue1.position = new Vector3(0.8f, 1.25f, 1.2f);

            GameObject flowGo = new GameObject("Flow");
            WorkshopFlow flow = flowGo.AddComponent<WorkshopFlow>();
            StepSpec s0 = new StepSpec
            {
                id = TargetId.Hood,
                movingRoot = cubeA.transform,
                via = Array.Empty<Transform>(),
                endPose = endA,
                hitRoot = hit0,
                cue = cue0,
                tint = new Renderer[] { ra },
                seconds = 1.0f
            };
            StepSpec s1 = new StepSpec
            {
                id = TargetId.Engine,
                movingRoot = cubeB.transform,
                via = Array.Empty<Transform>(),
                endPose = endB,
                hitRoot = hit1,
                cue = cue1,
                tint = new Renderer[] { null, rb },   // 同时测试 Tint 中的 null 元素
                seconds = 0.4f
            };
            StepSpec s2 = new StepSpec
            {
                id = TargetId.Harness,
                movingRoot = cubeA.transform,
                via = Array.Empty<Transform>(),
                endPose = endA2,
                hitRoot = hit2,
                cue = null,                           // 同时测试 Cue 缺失
                tint = Array.Empty<Renderer>(),       // 同时测试空 Tint
                seconds = 0.3f
            };
            flow.steps = new StepSpec[] { s0, s1, s2 };

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new Exception("找不到 PF_Guide：" + PrefabPath);
            GameObject guideGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            guideGo.name = "PF_Guide";
            guideGo.transform.position = Vector3.zero;
            GuideView guide = guideGo.GetComponent<GuideView>();
            guide.flow = flow;
            guide.previewAutoPlay = false;
            guide.feedbackDuration = 0.4f;

            GameObject probeGo = new GameObject("E3Probe");
            E3HighlightProbe probe = probeGo.AddComponent<E3HighlightProbe>();
            probe.guide = guide;
            probe.flow = flow;
            probe.cubeA = ra;
            probe.cubeB = rb;
            probe.sharedMaterial = shared;

            Debug.Log("[E3HighlightTest] 测试场景已装配，进入 Play 模式。");
            EditorApplication.isPlaying = true;
        }
    }
}
