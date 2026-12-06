using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WayOut
{
    /// <summary>
    /// Thu nhỏ target khi nhấn giữ và trả về khi thả hoặc kéo ra ngoài, rồi phóng lại khi kéo vào trong lúc vẫn giữ.
    /// Chạy bằng thời gian unscaled nên vẫn hoạt động khi game pause.
    /// </summary>
    public sealed class UIClickEffect : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("Reference")]
        [SerializeField, AutoRef] private Transform target;

        [Header("Config")]
        [SerializeField] private Vector2 scaleValue = new(1f, 0.9f);
        [SerializeField, Min(0.1f)] private float scaleSpeed = 1f;

        private bool _isDown;
        private Tween _tween;

        private void Awake()
        {
            if (target == null) target = transform;
        }

        private void OnDestroy()
        {
            _tween?.Kill();
        }

        private void OnDisable()
        {
            _isDown = false;
            _tween?.Kill();
            _tween = null;
            if (target != null) target.localScale = Vector3.one * scaleValue.x;
        }

        private void InitTween()
        {
            if (_tween != null && _tween.IsActive()) return;

            float duration = Mathf.Abs(scaleValue.x - scaleValue.y) / scaleSpeed;

            _tween = target.DOScale(scaleValue.y, duration)
                .ChangeStartValue(Vector3.one * scaleValue.x)
                .SetAutoKill(false)
                .SetUpdate(true);

            _tween.Restart();
            _tween.Pause();
        }

        private void ScaleUp()
        {
            InitTween();
            _tween.PlayForward();
        }

        private void ScaleDown()
        {
            InitTween();
            _tween.PlayBackwards();
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            _isDown = true;
            ScaleUp();
        }

        void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
        {
            if (_isDown) ScaleDown();
        }

        void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
        {
            if (_isDown) ScaleUp();
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            _isDown = false;
            ScaleDown();
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
        }
    }
}
