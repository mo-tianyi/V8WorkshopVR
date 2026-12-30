using System;
using System.Collections;
using System.Text;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// E3 高亮/定位的 Play 模式探针：使用真实的 D.WorkshopFlow 与 PF_Guide，
    /// 两个共用 V8 Alloy 材质的方块。仅用于 Tests/E 的临时测试场景。
    /// </summary>
    public class E3HighlightProbe : MonoBehaviour
    {
        public GuideView guide;
        public WorkshopFlow flow;
        public Renderer cubeA;
        public Renderer cubeB;
        public Material sharedMaterial;

        private int _errors;
        private bool _aborted;
        private readonly StringBuilder _report = new StringBuilder();

        private void Start()
        {
            StartCoroutine(RunAll());
        }

        private void Log(string s)
        {
            _report.AppendLine(s);
            Debug.Log("[E3HighlightTest] " + s);
        }

        private void Check(bool cond, string what)
        {
            if (cond) Log("PASS: " + what);
            else Fail(what);
        }

        private void Fail(string what)
        {
            _errors++;
            Debug.LogError("[E3HighlightTest] FAIL: " + what);
        }

        private void CheckTexts(string step, string title, string hint, string context)
        {
            Check(guide.stepText != null && guide.stepText.text == step, context + " | StepText=[" + step + "]");
            Check(guide.titleText != null && guide.titleText.text == title, context + " | TitleText=[" + title + "]");
            Check(guide.hintText != null && guide.hintText.text == hint, context + " | HintText=[" + hint + "]");
        }

        private float Emphasis(Renderer r)
        {
            if (r == null || !r) return -1f;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            return block.GetFloat("_Emphasis");
        }

        private bool MarkerNear(Transform cue)
        {
            if (cue == null) return false;
            return guide.marker.gameObject.activeSelf &&
                   Vector3.Distance(guide.marker.position, cue.position + Vector3.up * 0.05f) < 0.001f;
        }

        private bool EmphasisIs(Renderer r, float expected)
        {
            return Mathf.Abs(Emphasis(r) - expected) < 2e-3f;
        }

        private IEnumerator WaitUntil(Func<bool> cond, float timeout, string what)
        {
            float t = Time.realtimeSinceStartup;
            while (!cond())
            {
                if (Time.realtimeSinceStartup - t > timeout)
                {
                    Fail("超时：" + what);
                    _aborted = true;
                    yield break;
                }
                yield return null;
            }
        }

        private IEnumerator RunAll()
        {
            yield return null;
            yield return new WaitForSeconds(0.2f);

            if (guide == null || flow == null || cubeA == null || cubeB == null || sharedMaterial == null)
            {
                Fail("探针引用不完整");
                yield return FinishRoutine();
                yield break;
            }

            yield return WaitUntil(() => flow.Current.Total == 3 && !flow.Current.Busy, 6f, "流程初始化到 1/3");
            if (_aborted) { yield return FinishRoutine(); yield break; }

            var s0 = flow.Current;
            Check(s0.Id == TargetId.Hood && s0.Step == 1 && s0.Total == 3 && s0.Last == TargetId.None && !s0.Busy && !s0.Done,
                "初始状态：Id=Hood, Step=1, Total=3, Last=None, Busy=false, Done=false");
            CheckTexts("1/3", "打开引擎盖", "瞄准前沿箭头，按右手侧握键", "初始等待");
            Check(MarkerNear(flow.Current.Cue), "初始 Marker 位于 Cue_Hood 上方 5cm");
            Check(EmphasisIs(cubeA, 0.65f) && EmphasisIs(cubeB, 0f), "初始只高亮 Tint 中的 CubeA（0.65），CubeB 为 0");
            Check(cubeA.sharedMaterial == sharedMaterial && cubeB.sharedMaterial == sharedMaterial, "两个方块引用同一个共享材质实例");
            Check(Mathf.Abs(sharedMaterial.GetFloat("_Emphasis")) < 1e-5f, "sharedMaterial._Emphasis 保持 0（未被修改）");

            // ── 界面重新启用 ──
            guide.enabled = false;
            yield return null;
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), "禁用 GuideView：高亮被撤销");
            guide.enabled = true;
            yield return null;
            Check(EmphasisIs(cubeA, 0.65f) && EmphasisIs(cubeB, 0f), "重新启用 GuideView：立即恢复当前步高亮（只亮 CubeA）");
            CheckTexts("1/3", "打开引擎盖", "瞄准前沿箭头，按右手侧握键", "重新启用");
            Check(MarkerNear(flow.Current.Cue), "重新启用后 Marker 正确定位");
            Log("界面重新启用测试通过");

            // ── Round 1：完整三步 + Done + Reset ──
            Check(flow.TrySelect(TargetId.Hood), "Round1 TrySelect(Hood) 返回 true");
            yield return null;
            Check(flow.Current.Busy && flow.Current.Id == TargetId.Hood && flow.Current.Step == 1, "Round1 开盖中 Busy 且 Id/Step 不变");
            CheckTexts("1/3", "正在打开引擎盖", "请等待零件放稳", "Round1 Busy Hood");
            Check(!guide.marker.gameObject.activeSelf, "Busy 时箭头收起，中文名称仍显示");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), "Busy 时高亮撤销");

            yield return WaitUntil(() => !flow.Current.Busy && !flow.Current.Done && flow.Current.Id == TargetId.Engine && flow.Current.Step == 2 && flow.Current.Last == TargetId.Hood,
                6f, "Hood 到位 → Engine/2");
            if (_aborted) { yield return FinishRoutine(); yield break; }
            Check(flow.Current.Total == 3, "Round1 进度 2/3");
            CheckTexts("2/3", "取出 V8 发动机总成", "引擎盖已打开", "Round1 Engine 到达（Last 短反馈）");
            Check(MarkerNear(flow.Current.Cue), "Marker 位于 Cue_Engine 上方 5cm");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0.65f), "切换目标后只高亮 CubeB，CubeA 已还原");
            yield return new WaitForSeconds(0.7f);
            Check(guide.hintText.text == "瞄准发动机，按右手侧握键", "短反馈结束后恢复 Engine 操作提示");

            Check(flow.TrySelect(TargetId.Engine), "Round1 TrySelect(Engine) 返回 true");
            yield return null;
            CheckTexts("2/3", "发动机正移向工作台", "请等待零件放稳", "Round1 Busy Engine");
            Check(!guide.marker.gameObject.activeSelf, "Busy 时箭头收起（Engine）");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), "Busy 时 CubeB 高亮已撤销");

            yield return WaitUntil(() => !flow.Current.Busy && !flow.Current.Done && flow.Current.Id == TargetId.Harness && flow.Current.Step == 3 && flow.Current.Last == TargetId.Engine,
                6f, "Engine 到位 → Harness/3");
            if (_aborted) { yield return FinishRoutine(); yield break; }
            Check(flow.Current.Cue == null, "Harness 步骤 Cue 为 null（测试缺锚点）");
            CheckTexts("3/3", "拆下点火线束总成", "发动机已落在工作台", "Round1 Harness 到达");
            Check(!guide.marker.gameObject.activeSelf, "Cue 缺失时箭头隐藏");
            Check(guide.marker.position != Vector3.zero, "Cue 缺失时箭头未被移到世界原点");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), "空 Tint 数组时不高亮且不崩溃");

            yield return WaitUntil(() => guide.hintText.text == "定位标记缺失（Harness），请检查场景配置", 3f, "缺锚点诊断提示");
            if (_aborted) { yield return FinishRoutine(); yield break; }
            Check(guide.titleText.text == "拆下点火线束总成", "缺锚点时保留中文名称");
            Check(guide.hintText.text == "定位标记缺失（Harness），请检查场景配置", "缺锚点时给出可定位的缺失诊断");
            Log("空 Tint、Cue 缺失诊断测试通过");

            Check(flow.TrySelect(TargetId.Harness), "Round1 TrySelect(Harness) 返回 true");
            yield return null;
            CheckTexts("3/3", "正在拆下点火线束总成", "请等待零件放稳", "Round1 Busy Harness");
            Check(!guide.marker.gameObject.activeSelf, "Busy 时箭头收起（Harness）");

            yield return WaitUntil(() => flow.Current.Done, 6f, "Harness 到位 → Done");
            if (_aborted) { yield return FinishRoutine(); yield break; }
            Check(flow.Current.Id == TargetId.None && flow.Current.Step == 3 && flow.Current.Total == 3 &&
                  flow.Current.Last == TargetId.Harness && !flow.Current.Busy, "Done 状态字段：Id=None, Step=3, Total=3, Last=Harness, Busy=false");
            CheckTexts("3/3", "本轮拆卸完成", "点火线束总成已放入 1 号格\n瞄准蓝色重置牌，再按一次侧握键", "Round1 Done");
            Check(!guide.marker.gameObject.activeSelf, "Done 时收起普通目标箭头");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), "Done 时全部高亮撤销");

            flow.ResetAll();
            yield return null;
            CheckResetToHood("Round1 Reset");
            yield return null;

            // ── Round 2：移动中途重置 ──
            Check(flow.TrySelect(TargetId.Hood), "Round2 TrySelect(Hood) 返回 true");
            yield return new WaitForSeconds(0.2f);
            Check(flow.Current.Busy && flow.Current.Id == TargetId.Hood && flow.Current.Step == 1, "Round2 引擎盖移动中（Busy）");
            Check(flow.Current.Busy && guide.titleText.text == "正在打开引擎盖", "Round2 移动中显示“正在打开引擎盖”");
            flow.ResetAll();
            Check(!flow.Current.Busy && flow.Current.Id == TargetId.Hood && flow.Current.Step == 1 && flow.Current.Last == TargetId.None && !flow.Current.Done,
                "中途 ResetAll：立即回到 Hood/1、非忙碌、未完成");
            CheckTexts("1/3", "打开引擎盖", "瞄准前沿箭头，按右手侧握键", "Round2 中途重置后");
            Check(EmphasisIs(cubeA, 0.65f) && EmphasisIs(cubeB, 0f), "中途重置后只恢复 CubeA 高亮");
            Check(MarkerNear(flow.Current.Cue), "中途重置后 Marker 回到 Cue_Hood");
            yield return new WaitForSeconds(1.2f);
            Check(!flow.Current.Busy && flow.Current.Id == TargetId.Hood && flow.Current.Step == 1 && !flow.Current.Done,
                "中途重置后等待 1.2s 仍为 1/3（无延迟推进）");
            CheckTexts("1/3", "打开引擎盖", "瞄准前沿箭头，按右手侧握键", "Round2 等待无延迟动作后");

            // ── Round 3：再次完整完成并重置 ──
            yield return DoFullRound("Round3");
            if (_aborted) { yield return FinishRoutine(); yield break; }

            // ── 收尾检查 ──
            Check(Mathf.Abs(sharedMaterial.GetFloat("_Emphasis")) < 1e-5f, "全部结束后 sharedMaterial._Emphasis 仍为 0");
            Check(cubeA.sharedMaterial == sharedMaterial && cubeB.sharedMaterial == sharedMaterial, "全部结束后两个 Renderer 仍共用同一材质引用");
            Check(EmphasisIs(cubeA, 0.65f) && EmphasisIs(cubeB, 0f), "全部结束并重置后：仅当前步骤 CubeA 高亮，无残留 CubeB 高亮");

            yield return FinishRoutine();
        }

        private void CheckResetToHood(string context)
        {
            Check(!flow.Current.Busy && flow.Current.Id == TargetId.Hood && flow.Current.Step == 1 && flow.Current.Total == 3 &&
                  flow.Current.Last == TargetId.None && !flow.Current.Done, context + "：状态回到 Hood/1, Last=None");
            CheckTexts("1/3", "打开引擎盖", "瞄准前沿箭头，按右手侧握键", context);
            Check(EmphasisIs(cubeA, 0.65f) && EmphasisIs(cubeB, 0f), context + "：仅 CubeA 高亮，无残留");
            Check(MarkerNear(flow.Current.Cue), context + "：Marker 回到 Cue_Hood");
        }

        private IEnumerator DoFullRound(string tag)
        {
            Check(flow.TrySelect(TargetId.Hood), tag + " TrySelect(Hood) 返回 true");
            yield return WaitUntil(() => !flow.Current.Busy && flow.Current.Id == TargetId.Engine && flow.Current.Step == 2, 6f, tag + " → Engine/2");
            if (_aborted) yield break;
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0.65f), tag + " 到 Engine 后仅 CubeB 高亮");

            Check(flow.TrySelect(TargetId.Engine), tag + " TrySelect(Engine) 返回 true");
            yield return WaitUntil(() => !flow.Current.Busy && flow.Current.Id == TargetId.Harness && flow.Current.Step == 3, 6f, tag + " → Harness/3");
            if (_aborted) yield break;
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), tag + " 空 Tint 步骤无高亮");
            Check(!guide.marker.gameObject.activeSelf, tag + " Harness 无 Cue 时隐藏箭头");

            Check(flow.TrySelect(TargetId.Harness), tag + " TrySelect(Harness) 返回 true");
            yield return WaitUntil(() => flow.Current.Done, 6f, tag + " → Done");
            if (_aborted) yield break;
            CheckTexts("3/3", "本轮拆卸完成", "点火线束总成已放入 1 号格\n瞄准蓝色重置牌，再按一次侧握键", tag + " Done");
            Check(EmphasisIs(cubeA, 0f) && EmphasisIs(cubeB, 0f), tag + " Done 时无高亮");

            flow.ResetAll();
            yield return null;
            CheckResetToHood(tag + " Reset");
            yield return null;
        }

        private IEnumerator FinishRoutine()
        {
            // 等待一帧保证日志刷新
            yield return null;
            Debug.Log("[E3HighlightTest] 完整日志：\n" + _report);
            Debug.Log(_errors == 0 ? "[E3HighlightTest] RESULT=PASS" : "[E3HighlightTest] RESULT=FAIL errors=" + _errors);
            yield return null;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(_errors == 0 ? 0 : 1);
#else
            Application.Quit(_errors == 0 ? 0 : 1);
#endif
        }
    }
}
