using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 测试用探针：在 Play 模式中记录 E_Guide 的 Preview 轮播九个状态并校验关键文案。
    /// 只挂在临时测试对象上，不进入正式场景/Prefab。
    /// </summary>
    public class EGuidePreviewProbe : MonoBehaviour
    {
        public GuideView guide;
        public float timeoutSeconds = 40f;
        public float settleSeconds = 4.5f;

        private readonly StringBuilder _report = new StringBuilder();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private int _lastIndex = -1;
        private float _startTime;
        private bool _finished;
        private float _lastCaptureTime;

        private void Start()
        {
            _startTime = Time.realtimeSinceStartup;
            if (guide == null)
            {
                Debug.LogError("[EPreviewTest] FAIL: guide 为空");
                Finish(false);
            }
        }

        private void Update()
        {
            if (_finished) return;

            if (guide == null)
            {
                if (Time.realtimeSinceStartup - _startTime > 2f)
                {
                    Debug.LogError("[EPreviewTest] FAIL: Play 中 guide 丢失");
                    Finish(false);
                }
                return;
            }

            int idx = guide.previewStateIndex;
            if (idx != _lastIndex)
            {
                _lastIndex = idx;
                _seen.Add(idx);
                _captured[idx] = new[]
                {
                    guide.stepText.text,
                    guide.titleText.text,
                    guide.hintText.text
                };
                _lastCaptureTime = Time.realtimeSinceStartup - _startTime;
                _report.AppendLine($"state={idx} t={_lastCaptureTime:0.00}s | step=[{guide.stepText.text}] title=[{guide.titleText.text}] hint=[{guide.hintText.text}]");
                Debug.Log($"[EPreviewTest] state={idx} | step=[{guide.stepText.text}] title=[{guide.titleText.text}] hint=[{guide.hintText.text}]");
            }

            float elapsed = Time.realtimeSinceStartup - _startTime;
            if (_seen.Count == 9 && idx == 0 && elapsed - _lastCaptureTime > 0.02f && elapsed >= settleSeconds)
            {
                CheckResult();
                Finish(_failedFlag);
                return;
            }

            if (elapsed > timeoutSeconds)
            {
                Debug.LogError("[EPreviewTest] FAIL: 超时，已见状态=" + string.Join(",", _seen));
                Finish(false);
            }
        }

        private bool _failedFlag;

        private void CheckResult()
        {
            Debug.Log("[EPreviewTest] 完整状态记录：\n" + _report);

            foreach (int s in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                if (!_seen.Contains(s))
                {
                    _failedFlag = true;
                    Debug.LogError("[EPreviewTest] FAIL: 缺状态 " + s);
                }
            }

            // 逐状态核对关键文案（状态 0..8）
            CheckState(0, "1/6", "打开引擎盖", "瞄准前沿箭头，按右手侧握键");
            CheckState(1, "2/6", "取出 V8 发动机总成", "引擎盖已打开");
            CheckState(2, "3/6", "拆下点火线束总成", "发动机已落在工作台");
            CheckState(3, "4/6", "拆下 1 缸点火组件", "点火线束总成已放入 1 号格");
            CheckState(4, "5/6", "拆下燃油轨及油管总成", "1 缸点火组件已放入 2 号格");
            CheckState(5, "6/6", "拆下 1 缸喷油器", "燃油轨及油管总成已放入 3 号格");
            CheckState(6, "6/6", "本轮拆卸完成", "1 缸喷油器已放入 4 号格\n瞄准蓝色重置牌，再按一次侧握键");
            CheckState(7, "1/6", "打开引擎盖", "瞄准前沿箭头，按右手侧握键");
            CheckState(8, "", "正在准备", "请等待流程就绪");

            // 运行期字库覆盖（静态字库）
            TMP_FontAsset font = guide.stepText.font;
            if (font == null || !font.HasCharacter('擎') || !font.HasCharacter('缸') || !font.HasCharacter('轨') ||
                !font.HasCharacter('喷') || !font.HasCharacter('握') || !font.HasCharacter('置') ||
                !font.HasCharacter('束') || !font.HasCharacter('油') || !font.HasCharacter('器'))
            {
                _failedFlag = true;
                Debug.LogError("[EPreviewTest] FAIL: 静态字库缺少关键汉字");
            }
            if (font != null && font.atlasPopulationMode != AtlasPopulationMode.Static)
            {
                _failedFlag = true;
                Debug.LogError("[EPreviewTest] FAIL: 字库不是 Static");
            }

            Debug.Log(_failedFlag ? "[EPreviewTest] 文案核对：有失败项" : "[EPreviewTest] 9 个预览状态文案全部符合预期");
        }

        private readonly Dictionary<int, string[]> _captured = new Dictionary<int, string[]>();

        private void CheckState(int idx, string step, string title, string hint)
        {
            // 抓取日志里该状态的最后一次文本（状态只在首次进入时抓取）
            string[] actual = FindCaptured(idx);
            if (actual == null)
            {
                _failedFlag = true;
                Debug.LogError($"[EPreviewTest] FAIL: 未抓到状态 {idx}");
                return;
            }
            if (actual[0] != step || actual[1] != title || actual[2] != hint)
            {
                _failedFlag = true;
                Debug.LogError($"[EPreviewTest] FAIL: 状态 {idx} 文本不符。期望 step=[{step}] title=[{title}] hint=[{hint}]，实际 step=[{actual[0]}] title=[{actual[1]}] hint=[{actual[2]}]");
            }
            else
            {
                Debug.Log($"[EPreviewTest] 状态 {idx} 文本核对通过");
            }
        }

        private string[] FindCaptured(int idx)
        {
            // 在进入状态时存入 _captured；见下方 Update 修改
            return _captured.TryGetValue(idx, out string[] v) ? v : null;
        }

        private void Finish(bool failed)
        {
            _finished = true;
            Debug.Log(failed ? "[EPreviewTest] RESULT=FAIL" : "[EPreviewTest] RESULT=PASS");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failed ? 1 : 0);
#else
            Application.Quit(failed ? 1 : 0);
#endif
        }
    }
}
