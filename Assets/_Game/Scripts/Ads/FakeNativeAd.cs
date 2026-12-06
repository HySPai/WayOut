using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WayOut
{
    /// <summary>
    /// Native giả cho Editor/development build. Đặt trên một host luôn active trong canvas phủ toàn màn hình;
    /// chỉ <c>panel</c> được bật/tắt. Có nút X như native thật: đóng sẽ gọi <see cref="NativeAds.NotifyClosed"/>.
    /// </summary>
    public sealed class FakeNativeAd : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        /// <summary>Instance đang sống trong scene, null nếu không có.</summary>
        public static FakeNativeAd Instance { get; private set; }

        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text placementText;
        [SerializeField] private Button closeButton;

        /// <summary>Panel giả đang hiển thị.</summary>
        public bool IsShowing => panel != null && panel.gameObject.activeSelf;

        private void Awake()
        {
            Instance = this;
            if (panel != null) panel.gameObject.SetActive(false);
            if (closeButton != null) closeButton.onClick.AddListener(HandleClose);
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleClose);
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Hiện panel giả phủ <paramref name="normalizedRect"/> (tỉ lệ 0..1 của host, gốc dưới-trái) kèm tên placement.
        /// Ví dụ: <c>FakeNativeAd.Instance.Show("pause", new Rect(0.55f, 0.2f, 0.42f, 0.75f));</c>
        /// </summary>
        public void Show(string placement, Rect normalizedRect)
        {
            if (placementText != null) placementText.SetText(placement);
            if (panel == null) return;

            panel.anchorMin = normalizedRect.min;
            panel.anchorMax = normalizedRect.max;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            panel.gameObject.SetActive(true);
        }

        /// <summary>Ẩn panel giả (không raise <see cref="NativeAds.OnClosed"/>).</summary>
        public void Hide()
        {
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void HandleClose()
        {
            Hide();
            NativeAds.NotifyClosed();
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (panel == null)
            {
                Transform child = transform.Find("Panel");
                if (child != null) panel = child as RectTransform;
            }

            if (placementText == null)
            {
                Transform child = transform.Find("Panel/Placement");
                if (child != null) placementText = child.GetComponent<TMP_Text>();
            }

            if (closeButton == null)
            {
                Transform child = transform.Find("Panel/Close");
                if (child != null) closeButton = child.GetComponent<Button>();
            }
        }
#endif
    }
}
