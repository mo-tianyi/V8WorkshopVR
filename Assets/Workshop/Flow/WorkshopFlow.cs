using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 唯一的拆卸进度与复位逻辑。
    /// 合法选择后锁定 Busy，按 movingRoot → via… → endPose 串行运动；每段均分
    /// seconds，世界姿态 Lerp/Slerp，末帧精确对齐。到位后才推进 Last 与下一步。
    /// </summary>
    [DisallowMultipleComponent]
    public class WorkshopFlow : MonoBehaviour
    {
        public StepSpec[] steps;

        public GuideState Current { get; private set; } = new GuideState { Tint = Array.Empty<Renderer>() };

        public event Action<GuideState> Changed;

        private struct PoseSnapshot
        {
            public Transform target;
            public Transform parent;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 localScale;
            public int depth;
        }

        private PoseSnapshot[] _initialPoses = Array.Empty<PoseSnapshot>();
        private bool _initialized;
        private bool _configurationValid;
        private bool _hasEnabledBefore;
        private int _index;
        private int _round;
        private Coroutine _moveRoutine;
        private bool _hitStateDirty;
        private int _desiredHitIndex = -1;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (!_initialized)
            {
                EnsureInitialized();
            }

            if (_hasEnabledBefore)
            {
                ResetAll();
            }
            else
            {
                _hasEnabledBefore = true;
            }
        }

        private void OnDisable()
        {
            // 让禁用前尚未完成的操作失效并停止协程；再次启用时 OnEnable 会调用
            // ResetAll 恢复初始姿态。
            _round++;
            StopMoveRoutine();
            _hitStateDirty = false;
        }

        private void LateUpdate()
        {
            // 统一在安全时机刷新命中根，避免在 XRI 选择回调中禁用回调自身。
            if (_hitStateDirty)
            {
                ApplyHitRootsNow(_desiredHitIndex);
            }
        }

        /// <summary>
        /// 处理 C 的玩家选择。Reset 永远先于忙碌与完成判断；其余输入只有
        /// 命中当前目标且流程空闲时才会被接受。
        /// </summary>
        public bool TrySelect(TargetId id)
        {
            EnsureInitialized();

            if (id == TargetId.Reset)
            {
                ResetAll();
                return true;
            }

            if (!_configurationValid)
            {
                return false;
            }

            if (Current.Busy || Current.Done)
            {
                return false;
            }

            if (id == TargetId.None || id != Current.Id)
            {
                return false;
            }

            if (_index < 0 || _index >= steps.Length)
            {
                return false;
            }

            StepSpec step = steps[_index];
            int round = _round;

            // 开动：立即锁住重复输入并发布 Busy；Id、Step、Last 仍指向当前件。
            // 普通命中根只做延迟切换，不在当前选择回调里直接 SetActive。
            RequestHitRoots(-1);
            Publish(Current.Id, Current.Last, Current.Step, Current.Total, true, false, Current.Cue, Current.Tint);

            // 重置优先：若订阅者在 Busy 通知中重置或禁用了流程，本次操作不再启动。
            if (round != _round)
            {
                return true;
            }

            _moveRoutine = StartCoroutine(MoveStep(step, _index, round));
            return true;
        }

        /// <summary>
        /// 可随时调用，包括忙碌、已拆到一半或已完成时。恢复最初姿态、
        /// 第一行提示、普通命中区和计数，并发布重置后的状态。
        /// </summary>
        public void ResetAll()
        {
            EnsureInitialized();
            _round++;
            StopMoveRoutine();
            // 丢掉上一轮排队但尚未在 LateUpdate 执行的命中根切换。
            _hitStateDirty = false;

            if (!_configurationValid)
            {
                RequestHitRoots(-1);
                PublishIdleState();
                return;
            }

            RestoreInitialPoses();
            _index = 0;
            RequestHitRoots(0);

            StepSpec first = steps[0];
            Publish(first.id, TargetId.None, 1, steps.Length, false, false, first.cue, first.tint);
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _configurationValid = false;
            _index = 0;

            if (steps == null || steps.Length == 0)
            {
                Debug.LogError("WorkshopFlow: steps 未配置（null 或为空），流程保持空闲，不会发布完成状态。", this);
                ApplyHitRootsNow(-1);
                PublishIdleState();
                return;
            }

            string error;
            if (!ValidateSteps(out error))
            {
                Debug.LogError("WorkshopFlow: steps 配置无效，流程保持空闲，不会发布完成状态：" + error, this);
                ApplyHitRootsNow(-1);
                PublishIdleState();
                return;
            }

            CacheInitialPoses();
            _configurationValid = true;
            ApplyHitRootsNow(0);

            StepSpec first = steps[0];
            Publish(first.id, TargetId.None, 1, steps.Length, false, false, first.cue, first.tint);
        }

        private bool ValidateSteps(out string error)
        {
            error = null;

            for (int i = 0; i < steps.Length; i++)
            {
                StepSpec step = steps[i];
                if (step == null)
                {
                    error = "steps[" + i + "] 为空。";
                    return false;
                }

                if (!IsOperationalTarget(step.id))
                {
                    error = "steps[" + i + "].id 为 " + step.id +
                            "，必须是 Hood、Engine、Harness、Ignition1、Rail 或 Injector1；不能是 None、Reset 或未定义值。";
                    return false;
                }

                if (step.movingRoot == null)
                {
                    error = "steps[" + i + "].movingRoot 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.endPose == null)
                {
                    error = "steps[" + i + "].endPose 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.hitRoot == null)
                {
                    error = "steps[" + i + "].hitRoot 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.hitRoot.transform == step.movingRoot || step.movingRoot.IsChildOf(step.hitRoot.transform))
                {
                    error = "steps[" + i + "].hitRoot 不能是 movingRoot 本身或其父级（id=" + step.id +
                            "），否则停用命中区会把外观一起隐藏。";
                    return false;
                }

                if (step.endPose == step.movingRoot || step.endPose.IsChildOf(step.movingRoot))
                {
                    error = "steps[" + i + "].endPose 不能是 movingRoot 本身或其子级（id=" + step.id +
                            "），否则目标位姿会跟着物体移动。";
                    return false;
                }

                if (step.via != null)
                {
                    for (int k = 0; k < step.via.Length; k++)
                    {
                        Transform via = step.via[k];
                        if (via == null)
                        {
                            error = "steps[" + i + "].via[" + k + "] 为空（id=" + step.id + "）。";
                            return false;
                        }

                        if (via == step.movingRoot || via.IsChildOf(step.movingRoot))
                        {
                            error = "steps[" + i + "].via[" + k + "] 不能是 movingRoot 本身或其子级（id=" + step.id + "）。";
                            return false;
                        }
                    }
                }

                for (int j = 0; j < i; j++)
                {
                    if (steps[j] != null && steps[j].id == step.id)
                    {
                        error = "steps[" + i + "].id=" + step.id + " 与 steps[" + j + "] 重复。";
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool IsOperationalTarget(TargetId id)
        {
            switch (id)
            {
                case TargetId.Hood:
                case TargetId.Engine:
                case TargetId.Harness:
                case TargetId.Ignition1:
                case TargetId.Rail:
                case TargetId.Injector1:
                    return true;
                default:
                    return false;
            }
        }

        private void CacheInitialPoses()
        {
            var snapshots = new List<PoseSnapshot>();

            for (int i = 0; i < steps.Length; i++)
            {
                Transform moving = steps[i].movingRoot;
                bool alreadyCached = false;
                for (int j = 0; j < snapshots.Count; j++)
                {
                    if (snapshots[j].target == moving)
                    {
                        alreadyCached = true;
                        break;
                    }
                }

                if (alreadyCached)
                {
                    continue;
                }

                int depth = 0;
                for (Transform parent = moving.parent; parent != null; parent = parent.parent)
                {
                    depth++;
                }

                snapshots.Add(new PoseSnapshot
                {
                    target = moving,
                    parent = moving.parent,
                    localPosition = moving.localPosition,
                    localRotation = moving.localRotation,
                    localScale = moving.localScale,
                    depth = depth
                });
            }

            // 父根先于子件恢复，保证子件的局部姿态写在正确的父级上。
            snapshots.Sort((a, b) => a.depth.CompareTo(b.depth));
            _initialPoses = snapshots.ToArray();
        }

        private void RestoreInitialPoses()
        {
            for (int i = 0; i < _initialPoses.Length; i++)
            {
                PoseSnapshot snapshot = _initialPoses[i];
                Transform target = snapshot.target;
                if (target == null)
                {
                    continue;
                }

                if (target.parent != snapshot.parent)
                {
                    target.SetParent(snapshot.parent, false);
                }

                target.localPosition = snapshot.localPosition;
                target.localRotation = snapshot.localRotation;
                target.localScale = snapshot.localScale;
            }
        }

        private void StopMoveRoutine()
        {
            if (_moveRoutine != null)
            {
                StopCoroutine(_moveRoutine);
                _moveRoutine = null;
            }
        }

        private IEnumerator MoveStep(StepSpec step, int stepIndex, int round)
        {
            Transform moving = step.movingRoot;
            Transform[] via = step.via ?? Array.Empty<Transform>();
            int segmentCount = via.Length + 1;
            float segmentSeconds = Mathf.Max(0.0001f, step.seconds) / segmentCount;

            for (int segment = 0; segment < segmentCount; segment++)
            {
                Transform target = segment < via.Length ? via[segment] : step.endPose;
                Vector3 startPosition = moving.position;
                Quaternion startRotation = moving.rotation;
                Vector3 targetPosition = target.position;
                Quaternion targetRotation = target.rotation;
                float elapsed = 0f;

                while (elapsed < segmentSeconds)
                {
                    if (round != _round)
                    {
                        yield break;
                    }

                    yield return null;

                    if (round != _round)
                    {
                        yield break;
                    }

                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / segmentSeconds);
                    float eased = Mathf.SmoothStep(0f, 1f, t);

                    // 只改世界位置和旋转，保留原父级与缩放；零位移纯旋转也会正常走完。
                    moving.position = Vector3.Lerp(startPosition, targetPosition, eased);
                    moving.rotation = Quaternion.Slerp(startRotation, targetRotation, eased);
                }

                if (round != _round)
                {
                    yield break;
                }

                // 每段末尾精确落位，不依赖反复 Lerp 无限接近。
                moving.SetPositionAndRotation(targetPosition, targetRotation);
            }

            if (round != _round)
            {
                yield break;
            }

            // 本协程已抵达：先清掉句柄，再写进度与发布，避免回调中的 ResetAll/重入误清后续句柄。
            _moveRoutine = null;
            int nextIndex = stepIndex + 1;
            _index = nextIndex;

            if (nextIndex < steps.Length)
            {
                StepSpec next = steps[nextIndex];
                RequestHitRoots(nextIndex);
                Publish(next.id, step.id, nextIndex + 1, steps.Length, false, false, next.cue, next.tint);
            }
            else
            {
                RequestHitRoots(-1);
                Publish(TargetId.None, step.id, steps.Length, steps.Length, false, true, null, null);
            }
        }

        private void RequestHitRoots(int activeStepIndex)
        {
            _desiredHitIndex = activeStepIndex;
            _hitStateDirty = true;
        }

        private void ApplyHitRootsNow(int activeStepIndex)
        {
            _desiredHitIndex = activeStepIndex;
            _hitStateDirty = false;

            if (steps == null)
            {
                return;
            }

            for (int i = 0; i < steps.Length; i++)
            {
                StepSpec step = steps[i];
                if (step == null || step.hitRoot == null)
                {
                    continue;
                }

                bool active = _configurationValid && i == activeStepIndex;
                if (step.hitRoot.activeSelf != active)
                {
                    step.hitRoot.SetActive(active);
                }
            }
        }

        private void PublishIdleState()
        {
            Publish(TargetId.None, TargetId.None, 0, 0, false, false, null, null);
        }

        private void Publish(
            TargetId id,
            TargetId last,
            int step,
            int total,
            bool busy,
            bool done,
            Transform cue,
            Renderer[] tint)
        {
            Current = new GuideState
            {
                Id = id,
                Last = last,
                Step = step,
                Total = total,
                Busy = busy,
                Done = done,
                Cue = cue,
                Tint = tint ?? Array.Empty<Renderer>()
            };

            Action<GuideState> handler = Changed;
            if (handler != null)
            {
                handler(Current);
            }
        }
    }
}
