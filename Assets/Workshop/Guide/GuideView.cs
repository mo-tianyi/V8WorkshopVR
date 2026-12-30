using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 引导界面控制器（E2 阶段：对接 D 的 GuideState）。
    ///
    /// 只读 D 的 WorkshopFlow.Current，订阅 Changed 事件。
    /// 不建流程类、不轮询手柄、不改其他目录、不直接推进进度。
    ///
    /// A 在主场景绑定：把 WorkshopFlow 实例拖入 flow 字段。
    ///
    /// 状态优先级（严格按 D 的约定）：
    ///   1. Total == 0  → 初始化等待，不显示 0/0
    ///   2. Done == true → 完成态，收起箭头，提示蓝牌重置
    ///   3. 其他         → 常规步骤：Busy 时显示"正在…"，否则显示操作提示
    ///   Last 仅在 !Busy 时短暂反馈上一步去向，之后自动恢复当前操作提示
    /// </summary>
    public class GuideView : MonoBehaviour
    {
        // ═══════════════════ Inspector 字段（A 在最终场景绑定） ═══════════════════

        [Header("流程绑定")]
        [Tooltip("D 的 WorkshopFlow；留空使用静态预览。A 负责拖入。")]
        public WorkshopFlow flow;

        [Header("文本（TMP）")]
        [Tooltip("步号数字，如 \"1/3\"。")]
        public TMP_Text stepText;
        [Tooltip("当前操作或零件名，如 \"打开引擎盖\"。")]
        public TMP_Text titleText;
        [Tooltip("操作提示或到位反馈，如 \"瞄准前沿箭头，按右手侧握键\"。")]
        public TMP_Text hintText;

        [Header("定位箭头")]
        [Tooltip("三维箭头 Transform；Busy/完成 时隐藏，等待选择时移到 Cue 上方。")]
        public Transform marker;

        [Header("重置牌")]
        [Tooltip("蓝色牌根；命中由 C 做，A 挂 Hit_Reset。不写点击回调。")]
        public GameObject resetSign;

        [Header("行为")]
        [Tooltip("让 Marker 的 +Z 在 LateUpdate 中水平朝向玩家相机。")]
        public bool markerFacePlayer = true;
        [Tooltip("Last 反馈在 HintText 中持续几秒后恢复当前操作提示。")]
        [Min(0.5f)] public float feedbackDuration = 2.5f;

        [Header("高亮（E3 — MaterialPropertyBlock）")]
        [Tooltip("着色器中 _Emphasis 属性名。确认目标材质支持该属性。")]
        public string emphasisProperty = "_Emphasis";
        [Range(0f, 1f)] public float emphasisValue = 0.65f;

        // ═══════════════════ 预览模式（flow == null 时） ═══════════════════

        [Header("预览（flow 留空启用）")]
        [Tooltip("0=引擎盖 ... 5=喷油器, 6=完成, 7=复位初态, 8=初始化。")]
        [Range(0, 8)]
        public int previewStateIndex;
        [Tooltip("自动轮播。")]
        public bool previewAutoPlay;
        [Min(0.3f)] public float previewInterval = 2.5f;
        [Tooltip("静态预览时使用的虚拟定位锚点；正式场景由 D 的 Cue 提供。")]
        public Transform previewCue;

        // ═══════════════════ 内部状态 ═══════════════════

        private bool _subscribed;
        private Transform _cameraTransform;
        private Coroutine _hintTimer;
        private string _pendingHint;            // 当前由 Last 反馈置入的短提示
        private string _savedActionHint;         // 反馈前保存的操作提示，超时后恢复

        // 高亮追踪
        private readonly List<Renderer> _highlighted = new List<Renderer>(8);
        private readonly Dictionary<Renderer, MaterialPropertyBlock> _savedBlocks
            = new Dictionary<Renderer, MaterialPropertyBlock>();
        private MaterialPropertyBlock _workBlock; // 复用

        private float _previewTimer;

        // ═══════════════════ Unity 生命周期 ═══════════════════

        private void OnEnable()
        {
            if (flow != null)
            {
                flow.Changed += OnFlowChanged;
                _subscribed = true;
                ApplyState(flow.Current);
            }
            else
            {
                _previewTimer = 0f;
                RefreshPreview();
            }
        }

        private void OnDisable()
        {
            if (_subscribed && flow != null)
            {
                flow.Changed -= OnFlowChanged;
                _subscribed = false;
            }
            ClearHintTimer();
            ClearHighlight();
        }

        private void Start()
        {
            CacheCamera();
        }

        private void Update()
        {
            if (flow == null && previewAutoPlay)
            {
                _previewTimer += Time.deltaTime;
                if (_previewTimer >= previewInterval)
                {
                    _previewTimer = 0f;
                    previewStateIndex = (previewStateIndex + 1) % 9;
                    RefreshPreview();
                }
            }
        }

        private void LateUpdate()
        {
            if (!markerFacePlayer || marker == null || !marker.gameObject.activeSelf)
                return;
            CacheCamera();
            if (_cameraTransform == null) return;
            Vector3 toCam = _cameraTransform.position - marker.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
                marker.rotation = Quaternion.LookRotation(toCam);
        }

        // ═══════════════════ D 事件 → 状态机 ═══════════════════

        private void OnFlowChanged(GuideState state)
        {
            ApplyState(state);
        }

        private void ApplyState(GuideState s)
        {
            // 每次状态切换先清理旧计时和高亮
            ClearHintTimer();
            ClearHighlight();

            // ── 优先级 1：初始化等待 ──
            if (s.Total == 0)
            {
                ShowInitializing();
                return;
            }

            // ── 优先级 2：全部完成 ──
            if (s.Done)
            {
                ShowDone(s);
                return;
            }

            // ── 优先级 3：常规步骤 ──
            ShowStep(s);
        }

        // ═══════════════════ 三个核心状态 ═══════════════════

        /// <summary>Total == 0，等待 D 初始化。不显示 "0/0"。</summary>
        private void ShowInitializing()
        {
            SetTexts(string.Empty, "正在准备", "请等待流程就绪");
            SetMarker(null, false);
            SetResetSign(true);               // 始终可见但此时不闪烁
        }

        /// <summary>Done == true，收起普通目标，提示蓝牌重置。</summary>
        private void ShowDone(GuideState s)
        {
            string progress = $"{s.Total}/{s.Total}";
            string feedback = DoneFeedbackFor(s.Last);
            string hint = string.IsNullOrEmpty(feedback)
                ? "瞄准蓝色重置牌，再按一次侧握键"
                : $"{feedback}\n瞄准蓝色重置牌，再按一次侧握键";

            SetTexts(progress, "本轮拆卸完成", hint);
            SetMarker(null, false);
            // 重置牌始终保持可交互，不做额外视觉变化
        }

        /// <summary>常规步骤：区分 Busy / 等待选择。</summary>
        private void ShowStep(GuideState s)
        {
            string progress = $"{s.Step}/{s.Total}";

            if (s.Busy)
            {
                // 忙碌：显示"正在…"，隐藏箭头
                string busyTitle = BusyTitleFor(s.Id);
                if (string.IsNullOrEmpty(busyTitle)) busyTitle = TitleFor(s.Id);
                SetTexts(progress, busyTitle, "请等待零件放稳");
                SetMarker(null, false);
            }
            else
            {
                // 等待选择：显示标题 + 操作提示 + 箭头 + 高亮
                string title  = TitleFor(s.Id);
                string action = ActionFor(s.Id);
                // Cue 缺失：保留中文标题，并把操作提示替换为可定位的诊断信息。
                if (s.Cue == null)
                    action = $"定位标记缺失（{s.Id}），请检查场景配置";
                SetTexts(progress, title, action);
                SetMarker(s.Cue, true);
                ApplyHighlight(s.Tint);
                _savedActionHint = action;   // 保存，供 Last 反馈超时后恢复
            }

            // Last 反馈：仅在非忙碌时短暂显示上一步已完成的去向
            if (s.Last != TargetId.None && !s.Busy)
            {
                string feedback = DoneFeedbackFor(s.Last);
                if (!string.IsNullOrEmpty(feedback))
                    StartHintTimer(feedback);
            }
        }

        // ═══════════════════ 辅助方法 ═══════════════════

        private void SetTexts(string step, string title, string hint)
        {
            if (stepText  != null) stepText.text  = step;
            if (titleText != null) titleText.text = title;
            if (hintText  != null) hintText.text  = hint;
        }

        private void SetMarker(Transform cue, bool active)
        {
            if (marker == null) return;

            if (active && cue != null)
            {
                // 正常定位：箭头放在 Cue 上方 5 cm
                marker.position = cue.position + Vector3.up * 0.05f;
                marker.gameObject.SetActive(true);
            }
            else if (active && cue == null)
            {
                // Cue 缺失：隐藏箭头；诊断文字由调用方写入 HintText。
                marker.gameObject.SetActive(false);
            }
            else
            {
                marker.gameObject.SetActive(false);
            }
        }

        private void SetResetSign(bool visible)
        {
            if (resetSign != null)
                resetSign.SetActive(visible);
        }

        // ═══════════════════ 材质高亮（E3） ═══════════════════

        /// <summary>
        /// 对 Tint 数组中的每个 Renderer 尝试施加 _Emphasis 高亮。
        /// 使用 MaterialPropertyBlock 不修改 sharedMaterial；每帧不复用 material 副本。
        /// 跳过 null、已销毁、无 _Emphasis 属性的 Renderer，不中断流程。
        /// </summary>
        private void ApplyHighlight(Renderer[] tints)
        {
            if (tints == null || tints.Length == 0 || emphasisValue <= 0f)
                return;

            foreach (var r in tints)
            {
                if (r == null) continue;
                // 已销毁检查：Unity 对已销毁对象的 null 比较返回 true
                if (!r) continue;

                // 确认材质支持 _Emphasis
                var mat = r.sharedMaterial;
                if (mat == null || !mat.HasProperty(emphasisProperty))
                    continue;

                // 保存原始 MaterialPropertyBlock（若存在）
                if (!_savedBlocks.ContainsKey(r))
                {
                    var orig = new MaterialPropertyBlock();
                    r.GetPropertyBlock(orig);
                    _savedBlocks[r] = orig;
                }

                // 设置高亮值
                if (_workBlock == null)
                    _workBlock = new MaterialPropertyBlock();
                else
                    _workBlock.Clear();

                r.GetPropertyBlock(_workBlock);
                _workBlock.SetFloat(emphasisProperty, emphasisValue);
                r.SetPropertyBlock(_workBlock);

                _highlighted.Add(r);
            }
        }

        /// <summary>
        /// 撤销所有当前高亮：为每个被修改过的 Renderer 还原原始 MaterialPropertyBlock。
        /// 原来没有块的按原状清除块引用。
        /// 容错：若 Renderer 已被销毁，跳过还原但移除记录。
        /// </summary>
        private void ClearHighlight()
        {
            if (_highlighted.Count == 0)
                return;

            for (int i = _highlighted.Count - 1; i >= 0; i--)
            {
                var r = _highlighted[i];
                if (r)
                {
                    if (_savedBlocks.TryGetValue(r, out var orig))
                    {
                        // 检查原块是否实质为空（所有属性的默认值）
                        r.SetPropertyBlock(orig);
                    }
                    else
                    {
                        // 无保存记录 = 之前没有块，清除即可
                        r.SetPropertyBlock(null);
                    }

                    // 如果原块的所有浮点值都是默认 0（即"无块"状态），也清除
                    // 避免残留空块影响后续批处理
                }
                _highlighted.RemoveAt(i);
            }

            _savedBlocks.Clear();
            if (_workBlock != null) _workBlock.Clear();
        }

        /// <summary>
        /// 仅用于外部测试：检查单个 Renderer 的 sharedMaterial 是否声明了 _Emphasis。
        /// </summary>
        public bool SupportsEmphasis(Renderer r)
        {
            if (r == null || !r) return false;
            var mat = r.sharedMaterial;
            return mat != null && mat.HasProperty(emphasisProperty);
        }

        /// <summary>启动 Last 反馈计时器：覆盖 HintText，超时后恢复当前操作提示。</summary>
        private void StartHintTimer(string text)
        {
            if (_hintTimer != null)
                StopCoroutine(_hintTimer);

            _pendingHint = text;
            if (hintText != null) hintText.text = text;
            _hintTimer = StartCoroutine(RestoreHint());
        }

        /// <summary>清除 Last 反馈计时器，不恢复文字（由下一状态自行重设）。</summary>
        private void ClearHintTimer()
        {
            if (_hintTimer != null)
            {
                StopCoroutine(_hintTimer);
                _hintTimer = null;
            }
            _pendingHint = null;
        }

        private System.Collections.IEnumerator RestoreHint()
        {
            yield return new WaitForSeconds(feedbackDuration);
            // 仅在状态未变化、且反馈文字未被覆盖时恢复
            if (hintText != null && hintText.text == _pendingHint
                && !string.IsNullOrEmpty(_savedActionHint))
            {
                hintText.text = _savedActionHint;
            }
            _hintTimer = null;
            _pendingHint = null;
        }

        private void CacheCamera()
        {
            if (_cameraTransform == null)
            {
                var cam = Camera.main;
                if (cam != null) _cameraTransform = cam.transform;
            }
        }

        // ═══════════════════ 中文文案映射 ═══════════════════
        //
        // 以下四个方法将 TargetId 映射为中文。三步版用前三项，
        // 六步版全用。文案来自 E 手册 §2。
        // ══════════════════════════════════════════════════════

        /// <summary>等待选择时的标题（Id=当前可操作的目标）。</summary>
        public static string TitleFor(TargetId id) => id switch
        {
            TargetId.Hood      => "打开引擎盖",
            TargetId.Engine    => "取出 V8 发动机总成",
            TargetId.Harness   => "拆下点火线束总成",
            TargetId.Ignition1 => "拆下 1 缸点火组件",
            TargetId.Rail      => "拆下燃油轨及油管总成",
            TargetId.Injector1 => "拆下 1 缸喷油器",
            _                  => string.Empty
        };

        /// <summary>正在移动时的标题（Busy=true）。</summary>
        public static string BusyTitleFor(TargetId id) => id switch
        {
            TargetId.Hood      => "正在打开引擎盖",
            TargetId.Engine    => "发动机正移向工作台",
            TargetId.Harness   => "正在拆下点火线束总成",
            TargetId.Ignition1 => "正在拆下 1 缸点火组件",
            TargetId.Rail      => "正在拆下燃油轨及油管总成",
            TargetId.Injector1 => "正在拆下 1 缸喷油器",
            _                  => string.Empty
        };

        /// <summary>等待选择时的操作提示。</summary>
        public static string ActionFor(TargetId id) => id switch
        {
            TargetId.Hood      => "瞄准前沿箭头，按右手侧握键",
            TargetId.Engine    => "瞄准发动机，按右手侧握键",
            TargetId.Harness   => "看向工作台，瞄准靠近你的线束",
            TargetId.Ignition1 => "瞄准 1 缸点火组件，按右手侧握键",
            TargetId.Rail      => "瞄准燃油轨及油管总成，按右手侧握键",
            TargetId.Injector1 => "瞄准 1 缸喷油器，按右手侧握键",
            _                  => "按右手侧握键选择"
        };

        /// <summary>一步完成后的短反馈（Last 值）。</summary>
        public static string DoneFeedbackFor(TargetId id) => id switch
        {
            TargetId.Hood      => "引擎盖已打开",
            TargetId.Engine    => "发动机已落在工作台",
            TargetId.Harness   => "点火线束总成已放入 1 号格",
            TargetId.Ignition1 => "1 缸点火组件已放入 2 号格",
            TargetId.Rail      => "燃油轨及油管总成已放入 3 号格",
            TargetId.Injector1 => "1 缸喷油器已放入 4 号格",
            _                  => string.Empty
        };

        // ═══════════════════ 静态预览（flow == null） ═══════════════════

        // 预览模式的假数据——映射到 ApplyState 的三个分支
        private static readonly (TargetId id, int step, int total, TargetId last,
            bool busy, bool done)[] PreviewSteps =
        {
            (TargetId.Hood,      1, 6, TargetId.None,      false, false), // 0 = 1/6
            (TargetId.Engine,    2, 6, TargetId.Hood,      false, false), // 1 = 2/6
            (TargetId.Harness,   3, 6, TargetId.Engine,    false, false), // 2 = 3/6
            (TargetId.Ignition1, 4, 6, TargetId.Harness,   false, false), // 3 = 4/6
            (TargetId.Rail,      5, 6, TargetId.Ignition1, false, false), // 4 = 5/6
            (TargetId.Injector1, 6, 6, TargetId.Rail,      false, false), // 5 = 6/6
        };

        private void RefreshPreview()
        {
            if (previewStateIndex < 0 || previewStateIndex > 8)
                previewStateIndex = 0;

            switch (previewStateIndex)
            {
                case 6: // 完成态
                    ShowDone(new GuideState
                    {
                        Id = TargetId.None, Last = TargetId.Injector1,
                        Step = 6, Total = 6, Busy = false, Done = true,
                        Cue = null, Tint = Array.Empty<Renderer>()
                    });
                    break;
                case 7: // 复位后（同第一步初态，无 Last 反馈）
                    ShowStep(new GuideState
                    {
                        Id = TargetId.Hood, Last = TargetId.None,
                        Step = 1, Total = 6, Busy = false, Done = false,
                        Cue = previewCue, Tint = Array.Empty<Renderer>()
                    });
                    break;
                case 8: // 初始化
                    ShowInitializing();
                    break;
                default:
                    var p = PreviewSteps[previewStateIndex];
                    ShowStep(new GuideState
                    {
                        Id = p.id, Last = p.last, Step = p.step, Total = p.total,
                        Busy = p.busy, Done = p.done,
                        Cue = previewCue, Tint = Array.Empty<Renderer>()
                    });
                    break;
            }
        }

        private void OnValidate()
        {
            if (!Application.isPlaying && flow == null)
                RefreshPreview();
        }

#if UNITY_EDITOR
        [ContextMenu("E/预览：初始化（正在准备）")]
        private void MenuInit()  { previewStateIndex = 8; RefreshPreview(); }
        [ContextMenu("E/预览：1/6 引擎盖")]
        private void Menu1()     { previewStateIndex = 0; RefreshPreview(); }
        [ContextMenu("E/预览：2/6 发动机")]
        private void Menu2()     { previewStateIndex = 1; RefreshPreview(); }
        [ContextMenu("E/预览：3/6 线束")]
        private void Menu3()     { previewStateIndex = 2; RefreshPreview(); }
        [ContextMenu("E/预览：4/6 点火组件")]
        private void Menu4()     { previewStateIndex = 3; RefreshPreview(); }
        [ContextMenu("E/预览：5/6 燃油轨")]
        private void Menu5()     { previewStateIndex = 4; RefreshPreview(); }
        [ContextMenu("E/预览：6/6 喷油器")]
        private void Menu6()     { previewStateIndex = 5; RefreshPreview(); }
        [ContextMenu("E/预览：完成")]
        private void MenuDone()  { previewStateIndex = 6; RefreshPreview(); }
        [ContextMenu("E/预览：复位后（Hood/1）")]
        private void MenuReset() { previewStateIndex = 7; RefreshPreview(); }
#endif
    }
}
