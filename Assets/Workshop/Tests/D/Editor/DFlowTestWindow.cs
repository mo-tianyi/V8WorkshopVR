#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorkshopVR;

namespace WorkshopD
{
    /// <summary>
    /// D4 验证入口：只在 Play 模式且当前活动场景为 D_Flow 时操作该场景的唯一
    /// WorkshopFlow。所有显示都读取公开 Current，所有调用都只走公开 TrySelect，
    /// 不访问私有进度、不跳关、不自行写成功。
    /// </summary>
    public sealed class DFlowTestWindow : EditorWindow
    {
        private const string TargetSceneName = "D_Flow";
        private const string NotCalledText = "尚未调用";
        private const string NoReturnText = "—";

        private WorkshopFlow _flow;
        private string _lastInput = NotCalledText;
        private string _lastReturn = NoReturnText;
        private string _bindProblem = null;

        [MenuItem("Workshop D/D_Flow Test Window")]
        public static void Open()
        {
            DFlowTestWindow window = GetWindow<DFlowTestWindow>();
            window.titleContent = new GUIContent("D_Flow 验证入口");
            window.minSize = new Vector2(420f, 380f);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            UnbindFlow();
        }

        private void OnDestroy()
        {
            UnbindFlow();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            UnbindFlow();
            if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.ExitingPlayMode)
            {
                _lastInput = NotCalledText;
                _lastReturn = NoReturnText;
            }
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("D_Flow 验证入口（只作用于 Play 模式下的 D_Flow）", EditorStyles.boldLabel);

            if (!Application.isPlaying)
            {
                UnbindFlow();
                EditorGUILayout.HelpBox(
                    "当前不是 Play 模式。请先打开 Assets/Workshop/Tests/D/D_Flow.unity 并进入 Play。",
                    MessageType.Info);
                return;
            }

            if (SceneManager.GetActiveScene().name != TargetSceneName)
            {
                UnbindFlow();
                EditorGUILayout.HelpBox(
                    "当前活动场景不是 D_Flow。本窗口不会操作其他场景。",
                    MessageType.Warning);
                return;
            }

            if (_flow == null)
            {
                BindFlow();
            }

            if (_flow == null)
            {
                EditorGUILayout.HelpBox(_bindProblem ?? "无法找到 D_Flow 场景中的 WorkshopFlow。", MessageType.Error);
                return;
            }

            EditorGUILayout.HelpBox(
                "按钮只调用公开 TrySelect；下方只读公开 Current。当前串行运动中 Reset 可打断，命中根在 LateUpdate 按状态切换。",
                MessageType.None);
            EditorGUILayout.Space(4f);

            EditorGUILayout.LabelField("调用按钮", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawButton(TargetId.Hood);
                DrawButton(TargetId.Engine);
                DrawButton(TargetId.Harness);
                DrawButton(TargetId.Ignition1);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawButton(TargetId.Rail);
                DrawButton(TargetId.Injector1);
                DrawButton(TargetId.Reset);
                DrawButton(TargetId.None);
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("最近一次 TrySelect", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("输入", _lastInput);
            EditorGUILayout.LabelField("返回值", _lastReturn);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Current（只读）", EditorStyles.boldLabel);
            GuideState current = _flow.Current;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField("Step / Total", current.Step + " / " + current.Total);
                EditorGUILayout.TextField("Id", current.Id.ToString());
                EditorGUILayout.TextField("Last", current.Last.ToString());
                EditorGUILayout.TextField("Busy", current.Busy.ToString());
                EditorGUILayout.TextField("Done", current.Done.ToString());
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Changed 只触发重绘，不写日志；窗口禁用或退出 Play 时解绑。", EditorStyles.miniLabel);
        }

        private void DrawButton(TargetId id)
        {
            string label = id == TargetId.None ? "None（非法）" : id.ToString();
            if (GUILayout.Button(label, GUILayout.Height(26f)))
            {
                Invoke(id);
            }
        }

        private void Invoke(TargetId id)
        {
            if (_flow == null)
            {
                return;
            }

            bool accepted = _flow.TrySelect(id);
            _lastInput = id == TargetId.None ? "None（非法）" : id.ToString();
            _lastReturn = accepted ? "true（接受）" : "false（拒绝）";
            Repaint();
        }

        private void BindFlow()
        {
            UnbindFlow();

            WorkshopFlow found = null;
            int count = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (WorkshopFlow candidate in root.GetComponentsInChildren<WorkshopFlow>(true))
                {
                    if (candidate == null)
                    {
                        continue;
                    }

                    count++;
                    if (found == null)
                    {
                        found = candidate;
                    }
                }
            }

            if (count != 1)
            {
                _bindProblem = count == 0
                    ? "当前 D_Flow 场景中没有 WorkshopFlow。"
                    : "当前 D_Flow 场景中有 " + count + " 个 WorkshopFlow，入口只操作唯一对象。";
                return;
            }

            _flow = found;
            _bindProblem = null;
            _flow.Changed += OnFlowChanged;
        }

        private void UnbindFlow()
        {
            if (_flow != null)
            {
                _flow.Changed -= OnFlowChanged;
            }
            _flow = null;
        }

        private void OnFlowChanged(GuideState state)
        {
            // 只用 Changed 通知触发重绘；显示内容仍从公开 Current 读取，不逐帧写日志。
            Repaint();
        }
    }
}
#endif
