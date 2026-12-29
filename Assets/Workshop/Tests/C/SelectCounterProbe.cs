using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace WorkshopVR.Tests
{
    /// <summary>
    /// C1 方块测试专用探针：只监听 XRSimpleInteractable.selectEntered。
    /// 每次选中事件计数加一并切换颜色；不监听 Hover、不在 Update 轮询输入，
    /// 也不调用任何流程脚本。正式场景不要挂这个测试组件。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class SelectCounterProbe : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_Color");

        [Header("监听来源")]
        [SerializeField] private XRSimpleInteractable interactable;

        [Header("计数反馈")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color evenColor = new Color(0.10f, 0.42f, 0.90f, 1f);
        [SerializeField] private Color oddColor = new Color(0.95f, 0.55f, 0.10f, 1f);
        [SerializeField] private TextMesh countLabel;
        [SerializeField] private string labelFormat = "Count: {0}";
        [SerializeField] private bool logEachSelection = true;

        private MaterialPropertyBlock _block;

        /// <summary>已收到的 selectEntered 次数。</summary>
        public int Count { get; private set; }

        private void Reset()
        {
            interactable = GetComponent<XRSimpleInteractable>();
        }

        private void Awake()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
        }

        private void OnEnable()
        {
            if (interactable == null)
            {
                Debug.LogWarning("[SelectCounterProbe] 缺少 XRSimpleInteractable，无法计数。", this);
                return;
            }

            interactable.selectEntered.AddListener(OnSelectEntered);
            RefreshFeedback();
        }

        private void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelectEntered);
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            Count++;
            RefreshFeedback();

            if (logEachSelection)
                Debug.Log($"[SelectCounterProbe] {name} selectEntered -> Count={Count}");
        }

        private void RefreshFeedback()
        {
            if (targetRenderer != null)
            {
                if (_block == null)
                    _block = new MaterialPropertyBlock();

                targetRenderer.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, (Count & 1) == 0 ? evenColor : oddColor);
                targetRenderer.SetPropertyBlock(_block);
            }

            if (countLabel != null)
                countLabel.text = string.Format(labelFormat, Count);
        }
    }
}
