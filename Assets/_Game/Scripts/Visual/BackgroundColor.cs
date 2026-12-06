using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Tô màu nền theo màu người chơi chọn trong ColorController và cập nhật khi màu thay đổi.
    /// </summary>
    public sealed class BackgroundColor : MonoBehaviour
    {
        [AutoRef] [SerializeField] private SpriteRenderer background;

        private bool _subscribed;

        private void OnEnable() => Subscribe();

        private void Start() => Subscribe();

        private void OnDisable()
        {
            if (_subscribed && ColorController.HasInstance) ColorController.Instance.Changed -= Apply;
            _subscribed = false;
        }

        private void Subscribe()
        {
            if (!ColorController.HasInstance) return;
            if (!_subscribed)
            {
                ColorController.Instance.Changed += Apply;
                _subscribed = true;
            }

            Apply();
        }

        private void Apply()
        {
            if (background != null) background.color = ColorController.Instance.BackgroundColor;
        }
    }
}
