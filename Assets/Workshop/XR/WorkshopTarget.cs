using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace WorkshopVR
{
    /// <summary>
    /// C 的唯一正式选择入口：把本物体 XRSimpleInteractable 的 selectEntered
    /// 转成 WorkshopFlow.TrySelect(id)。本组件不决定是否接受、不移动物体、
    /// 不改文字/材质/步骤，也不启停其它对象。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class WorkshopTarget : MonoBehaviour
    {
        [Header("由 A 在场景实例上绑定")]
        public WorkshopFlow flow;

        [Tooltip("None 表示未配置；Reset 为常驻重置入口，不占流程步骤。")]
        public TargetId id = TargetId.None;

        private XRSimpleInteractable _interactable;

        /// <summary>同一物体上的 XRSimpleInteractable，仅用于确认/测试接线。</summary>
        public XRSimpleInteractable Interactable
        {
            get
            {
                if (_interactable == null)
                    _interactable = GetComponent<XRSimpleInteractable>();
                return _interactable;
            }
        }

        private void OnEnable()
        {
            if (_interactable == null)
                _interactable = GetComponent<XRSimpleInteractable>();

            if (_interactable == null)
            {
                Debug.LogWarning($"[WorkshopTarget] {name}: 缺少同物体上的 XRSimpleInteractable，未注册 selectEntered。", this);
                return;
            }

            // 成对注册：先移除再添加，避免同一实例被重复启用时叠加监听。
            // Inspector 的 Select Entered 保持为空，正式入口只走这里。
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.selectEntered.AddListener(OnSelectEntered);
        }

        private void OnDisable()
        {
            if (_interactable != null)
                _interactable.selectEntered.RemoveListener(OnSelectEntered);
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            // 不保存事件参数，不读取其它对象；只把 id 交给 D 的唯一入口。
            if (flow == null)
            {
                Debug.LogWarning($"[WorkshopTarget] {name}: flow 未绑定，忽略 id={id} 的选择。", this);
                return;
            }

            if (id == TargetId.None)
            {
                Debug.LogWarning($"[WorkshopTarget] {name}: id=None，忽略这次选择。", this);
                return;
            }

            flow.TrySelect(id);
        }
    }
}
