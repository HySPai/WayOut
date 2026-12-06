using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WayOut
{
    /// <summary>
    /// Joystick nổi cho nửa trái màn hình, chỉ dùng trục ngang. Gắn lên Image trong suốt phủ vùng chạm.
    /// Ẩn (alpha 0) cho tới khi chạm; hiện tại vị trí ngón tay, núm bám theo ngón trong bán kính, kéo quá bán kính thì đế đi theo.
    /// Giá trị -1..1 (sau dead zone) được đẩy vào <see cref="PlayerMovement.SetMoveAxis"/>; tự nhả khi player reset input,
    /// khi bị tắt (đổi panel) hoặc khi app pause/mất focus. Chỉ theo một pointerId, ngón thứ hai trong vùng bị bỏ qua.
    /// Ví dụ đọc giá trị: <c>float x = touchJoystick.Axis;</c>
    /// </summary>
    public sealed class TouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [Header("Visual")]
        [SerializeField, AutoRef(AutoRefScope.Children)] private CanvasGroup visual;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform knob;

        [Header("Tuning")]
        [SerializeField, Min(1f)] private float radius = 100f;
        [SerializeField, Range(0f, 0.9f)] private float deadZone = 0.2f;
        [SerializeField] private bool digital;
        [SerializeField, Range(0f, 1f)] private float activeAlpha = 1f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.08f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.15f;

        private RectTransform _area;
        private PlayerMovement _player;
        private Tween _fade;
        private Tween _knobReturn;
        private int _pointerId = NoPointer;
        private float _axis;

        /// <summary>
        /// Trục ngang hiện tại, -1..1, đã áp dead zone.
        /// </summary>
        public float Axis => _axis;

        /// <summary>
        /// Có ngón tay đang giữ joystick hay không.
        /// </summary>
        public bool IsHeld => _pointerId != NoPointer;

        private void Awake()
        {
            _area = (RectTransform)joystickBase.parent;
            HideInstant();
        }

        private void Start()
        {
            if (!GameController.HasInstance) return;
            _player = GameController.Instance.Player;
            _player.MoveInputReset += ForceRelease;
        }

        private void OnDisable() => Release(true);

        private void OnDestroy()
        {
            if (_player != null) _player.MoveInputReset -= ForceRelease;
            KillTweens();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Release(true);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Release(true);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer || eventData.button != PointerEventData.InputButton.Left) return;
            if (!TryGetLocalPoint(eventData, out Vector2 point)) return;

            _pointerId = eventData.pointerId;
            _knobReturn?.Kill();
            joystickBase.localPosition = point;
            knob.localPosition = Vector3.zero;
            SetAxis(0f);
            Fade(activeAlpha, fadeInSeconds);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            if (!TryGetLocalPoint(eventData, out Vector2 point)) return;

            Vector2 center = joystickBase.localPosition;
            Vector2 offset = point - center;
            float distance = offset.magnitude;
            if (distance > radius)
            {
                center += offset * ((distance - radius) / distance);
                joystickBase.localPosition = center;
                offset = point - center;
            }

            knob.localPosition = offset;
            SetAxis(ToAxis(offset.x / radius));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) Release(false);
        }

        /// <summary>
        /// Nhả joystick: trục về 0, mờ dần. Ngón đang giữ phải chạm lại mới điều khiển tiếp.
        /// Ví dụ: <c>player.MoveInputReset += touchJoystick.ForceRelease;</c>
        /// </summary>
        public void ForceRelease() => Release(false);

        private void Release(bool instant)
        {
            _pointerId = NoPointer;
            SetAxis(0f);
            if (instant)
            {
                HideInstant();
                return;
            }

            Fade(0f, fadeOutSeconds);
            _knobReturn?.Kill();
            _knobReturn = knob.DOLocalMove(Vector3.zero, fadeOutSeconds).SetUpdate(true).SetLink(gameObject);
        }

        private float ToAxis(float raw)
        {
            float magnitude = Mathf.Abs(raw);
            if (magnitude <= deadZone) return 0f;
            if (digital) return Mathf.Sign(raw);
            return Mathf.Sign(raw) * Mathf.Clamp01((magnitude - deadZone) / (1f - deadZone));
        }

        private void SetAxis(float value)
        {
            if (Mathf.Approximately(value, _axis)) return;
            _axis = value;
            if (_player != null) _player.SetMoveAxis(value);
        }

        private bool TryGetLocalPoint(PointerEventData eventData, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, eventData.pressEventCamera, out point);

        private void Fade(float alpha, float seconds)
        {
            _fade?.Kill();
            _fade = visual.DOFade(alpha, seconds).SetUpdate(true).SetLink(gameObject);
        }

        private void HideInstant()
        {
            KillTweens();
            visual.alpha = 0f;
            visual.interactable = false;
            visual.blocksRaycasts = false;
            knob.localPosition = Vector3.zero;
        }

        private void KillTweens()
        {
            _fade?.Kill();
            _fade = null;
            _knobReturn?.Kill();
            _knobReturn = null;
        }
    }
}
