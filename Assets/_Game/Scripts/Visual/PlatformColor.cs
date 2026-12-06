using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Tô màu viền nền tảng theo màu người chơi chọn.
    /// Viền được tách sang parent của nền tảng nhưng vẫn ẩn/hiện và bị huỷ cùng nền tảng.
    /// </summary>
    public sealed class PlatformColor : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] headerSr;

        private bool _detached;

        private void Start()
        {
            foreach (SpriteRenderer header in headerSr)
            {
                if (header != null && header.transform != transform) header.transform.SetParent(transform.parent, true);
            }

            _detached = true;
            if (ColorController.HasInstance) ColorController.Instance.Changed += Apply;
            Apply();
        }

        private void OnEnable()
        {
            SetHeadersVisible(true);
            if (_detached) Apply();
        }

        private void OnDisable() => SetHeadersVisible(false);

        private void OnDestroy()
        {
            if (ColorController.HasInstance) ColorController.Instance.Changed -= Apply;
            if (!_detached) return;
            foreach (SpriteRenderer header in headerSr)
            {
                if (header != null && header.transform != transform) Destroy(header.gameObject);
            }
        }

        private void SetHeadersVisible(bool visible)
        {
            if (!_detached) return;
            foreach (SpriteRenderer header in headerSr)
            {
                if (header != null && header.transform != transform) header.enabled = visible;
            }
        }

        private void Apply()
        {
            if (!ColorController.HasInstance) return;
            Color color = ColorController.Instance.PlatformColor;
            foreach (SpriteRenderer header in headerSr)
            {
                if (header != null) header.color = color;
            }
        }
    }
}
