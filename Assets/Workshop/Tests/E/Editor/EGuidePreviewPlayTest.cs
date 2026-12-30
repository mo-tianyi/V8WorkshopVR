using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorkshopVR.EditorTools
{
    /// <summary>
    /// 编辑器 Play 模式冒烟测试入口：加载 E_Guide.unity，挂上运行时探针
    /// EGuidePreviewProbe，加速轮播 9 个 Preview 状态并核对文本后由探针退出编辑器。
    /// 不涉及头显。运行：
    /// Unity.exe -batchmode -accept-apiupdate -projectPath &lt;项目&gt; ^
    ///   -executeMethod WorkshopVR.EditorTools.EGuidePreviewPlayTest.Run -logFile &lt;日志&gt;
    /// （不加 -quit；探针通过 EditorApplication.Exit 退出）
    /// </summary>
    public static class EGuidePreviewPlayTest
    {
        private const string ScenePath = "Assets/Workshop/Tests/E/E_Guide.unity";

        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GuideView guide = UnityEngine.Object.FindObjectOfType<GuideView>();
            if (guide == null) throw new Exception("找不到 GuideView");

            // 只改内存中的实例值加速测试，不保存场景文件。
            guide.previewInterval = 0.5f;
            guide.feedbackDuration = 5f;

            // 进入 Play 会触发域重载，静态回调会丢失，因此由运行时探针驱动和退出。
            GameObject probeGo = new GameObject("EGuidePreviewProbe");
            EGuidePreviewProbe probe = probeGo.AddComponent<EGuidePreviewProbe>();
            probe.guide = guide;
            probe.timeoutSeconds = 40f;
            probe.settleSeconds = 4.5f;

            EditorApplication.isPlaying = true;
        }
    }
}
