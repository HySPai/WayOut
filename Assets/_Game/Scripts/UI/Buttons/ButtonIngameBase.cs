using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WayOut
{
    /// <summary>
    /// Nút UI dùng chung: tiếng click qua <see cref="AudioController"/>, badge thông báo (số hoặc dấu cảnh báo),
    /// sprite on/off và khoá, hiệu ứng lắc, pulse và thu nhỏ khi nhấn (<see cref="UIClickEffect"/>).
    /// Tiếng click phát cho mọi lần click, kể cả nút chỉ gán persistent onClick trong Inspector mà không gọi <see cref="InitActionButton"/>.
    /// Ví dụ: <c>playButton.InitActionButton(StartGame);</c>
    /// </summary>
    [RequireComponent(typeof(UIClickEffect))]
    public class ButtonIngameBase : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        [SerializeField, AutoRef] protected Button button;
        [SerializeField] protected TMP_Text textButton;
        [SerializeField, AutoRef] protected RectTransform rectTransform;
        [SerializeField, AutoRef] protected Image imageBackground;
        [SerializeField] protected RectTransform centerPointBtn;

        [SerializeField] protected Sprite spriteOn;
        [SerializeField] protected Sprite spriteOff;

        [SerializeField] protected TMP_FontAsset fontNormal;
        [SerializeField] protected TMP_FontAsset fontLock;

        [Header("Notification")]
        [SerializeField] protected GameObject notification;
        [SerializeField] protected TMP_Text textNotification;
        [SerializeField] protected Image notificationImage;
        [SerializeField] protected Sprite notificationAlertSprite;
        [SerializeField] protected Sprite notificationCountSprite;
        [SerializeField, Min(1)] protected int notificationMax = 9;
        [SerializeField] protected string notificationOverflowFormat = "{0}+";
        [SerializeField] protected string notificationAlertText = "!";
        [SerializeField, Min(0f)] protected float notificationPunchScale = 0.25f;
        [SerializeField, Min(0.05f)] protected float notificationPunchSeconds = 0.25f;

        [Header("Audio")]
        [SerializeField] protected bool playClickSfx = true;
        [SerializeField] protected AudioSfxID clickSfx = AudioSfxID.UiClick;

        [Header("Shake")]
        [SerializeField] protected Transform shakeTarget;
        [SerializeField, Min(0.1f)] protected float shakeInterval = 1f;
        [SerializeField, Min(0.05f)] protected float shakeDuration = 0.5f;
        [SerializeField, Min(1f)] protected float shakeAngle = 20f;
        [SerializeField, Min(1)] protected int shakeCycles = 4;

        [Header("Pulse")]
        [SerializeField] protected bool pulseOnEnable;
        [SerializeField] protected Transform pulseTarget;
        [SerializeField, Min(1f)] protected float pulseScale = 1.08f;
        [SerializeField, Min(0.05f)] protected float pulseDuration = 0.6f;

        protected Action _cachedAction;

        private const int AlertKey = -1;
        private int _notificationKey = int.MinValue;
        private bool _clickListenerAdded;

        private Tween _pulseTween;
        private Transform _pulsingTarget;
        private Vector3 _pulseBaseScale = Vector3.one;
        private bool _pulseHeld;

        private Sequence _shakeSequence;
        private Transform _shakingTarget;
        private Quaternion _shakeBaseRotation;

        /// <summary>Đang chạy hiệu ứng lắc.</summary>
        public bool IsShaking => _shakeSequence != null && _shakeSequence.IsActive();

        /// <summary>Đang chạy hiệu ứng pulse.</summary>
        public bool IsPulsing => _pulseTween != null && _pulseTween.IsActive();

        /// <summary>Pulse tự bật lại mỗi khi nút được enable.</summary>
        public bool PulseOnEnable => pulseOnEnable;

        /// <summary>Pulse áp dụng lên chính transform của nút (không có pulse target riêng).</summary>
        public bool PulsesSelf => pulseTarget == null || pulseTarget == transform;

        /// <summary>Text nhãn của nút.</summary>
        public TMP_Text GetTextButton => textButton;

        /// <summary>RectTransform của nút.</summary>
        public RectTransform GetButtonRectPos => rectTransform;

        /// <summary>Image nền của nút.</summary>
        public Image GetImageButton => imageBackground;

        /// <summary>Điểm tâm của nút, mặc định là RectTransform của nút nếu không gán riêng.</summary>
        public RectTransform GetCenterPointBtn => centerPointBtn == null ? rectTransform : centerPointBtn;

        /// <summary>Badge thông báo đang hiển thị.</summary>
        public bool IsNotificationActive => notification != null && notification.activeSelf;

        /// <summary>Nút đang nhận click. Ví dụ: <c>if (btn.IsInteractable) btn.SetPulse(true);</c></summary>
        public bool IsInteractable => button.interactable;

        /// <summary>Button gốc, chỉ dùng khi cần navigation hoặc event thô. Ví dụ: <c>Navigation nav = btn.Button.navigation;</c></summary>
        public Button Button => button;

        /// <summary>
        /// Gán action chạy khi click. Xoá các runtime listener khác trên onClick (persistent call trong Inspector vẫn giữ)
        /// và giữ duy nhất một listener phát tiếng click rồi chạy action.
        /// </summary>
        public virtual void InitActionButton(Action actionInput)
        {
            _cachedAction = actionInput;
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            _clickListenerAdded = false;
            EnsureClickListener();
        }

        /// <summary>Đặt nội dung text nhãn của nút. Truyền chuỗi đã qua localization.</summary>
        public void InitButtonText(string buttonText, bool ignoreActiveState = false)
        {
            if (textButton == null) return;
            textButton.SetText(buttonText);
        }

        /// <summary>Đổi SFX phát khi click và bật lại tiếng click.</summary>
        public void SetClickSfx(AudioSfxID id)
        {
            clickSfx = id;
            playClickSfx = true;
        }

        /// <summary>Tắt tiếng click của nút này.</summary>
        public void MuteClickSfx() => playClickSfx = false;

        /// <summary>Bật/tắt khả năng tương tác của nút.</summary>
        public void EnableButtonInteract(bool enable) => button.interactable = enable;

        /// <summary>Bật/tắt khả năng tương tác của nút.</summary>
        public void SetInteractableButton(bool interactableValue) => button.interactable = interactableValue;

        /// <summary>Bật/tắt GameObject của nút, bỏ qua nếu đã đúng trạng thái.</summary>
        public void ActiveButton(bool active)
        {
            if (gameObject.activeSelf == active) return;
            gameObject.SetActive(active);
        }

        /// <summary>Hiện/ẩn badge thông báo. Khi hiện lên sẽ punch scale.</summary>
        public void SetNotification(bool active)
        {
            if (notification == null || notification.activeSelf == active) return;
            notification.SetActive(active);
            if (!active) _notificationKey = int.MinValue;
            else PopNotification();
        }

        /// <summary>
        /// Hiện badge với số <paramref name="count"/> (vượt <c>notificationMax</c> thì hiện dạng "9+"), hoặc ẩn khi count nhỏ hơn hoặc bằng 0.
        /// Ví dụ: <c>shopButton.SetNotificationCount(newSkinCount);</c>
        /// </summary>
        public void SetNotificationCount(int count)
        {
            if (count <= 0)
            {
                SetNotification(false);
                return;
            }

            bool wasActive = IsNotificationActive;
            int shown = Mathf.Min(count, notificationMax + 1);
            bool changed = shown != _notificationKey;
            if (changed && textNotification != null)
            {
                if (count > notificationMax) textNotification.SetText(string.Format(notificationOverflowFormat, notificationMax));
                else textNotification.SetText("{0}", count);
            }

            SetNotificationSprite(notificationCountSprite);
            SetNotificationTextVisible(true);

            _notificationKey = shown;
            SetNotification(true);
            if (changed && wasActive) PopNotification();
        }

        /// <summary>
        /// Hiện badge dạng dấu cảnh báo (không có số), hoặc ẩn. Có alert sprite thì dấu nằm trong sprite và text bị ẩn;
        /// không có thì text hiện <c>notificationAlertText</c>.
        /// Ví dụ: <c>dailyButton.SetNotificationAlert(isDailyAvailable);</c>
        /// </summary>
        public void SetNotificationAlert(bool active)
        {
            if (!active)
            {
                SetNotification(false);
                return;
            }

            bool changed = _notificationKey != AlertKey;
            if (changed)
            {
                bool markInSprite = notificationAlertSprite != null && notificationImage != null;
                SetNotificationSprite(notificationAlertSprite);
                SetNotificationTextVisible(!markInSprite);
                if (!markInSprite && textNotification != null) textNotification.SetText(notificationAlertText);
            }

            _notificationKey = AlertKey;
            SetNotification(true);
        }

        /// <summary>Hiện badge thông báo.</summary>
        public void ShowNotification() => SetNotification(true);

        /// <summary>Ẩn badge thông báo.</summary>
        public void HideNotification() => SetNotification(false);

        /// <summary>Đổi sprite nền: true dùng sprite on, false dùng sprite off.</summary>
        public void SetBackgroundSelected(bool selected)
        {
            if (imageBackground != null) imageBackground.sprite = selected ? spriteOn : spriteOff;
        }

        /// <summary>
        /// Giữ nguyên ngữ nghĩa của bản gốc: truyền true thì nút tương tác được, dùng sprite on và font thường;
        /// truyền false thì không tương tác được, dùng sprite off và font khoá.
        /// </summary>
        public void SetLockState(bool locked)
        {
            button.interactable = locked;

            if (imageBackground != null) imageBackground.sprite = locked ? spriteOn : spriteOff;

            if (textButton == null) return;

            if (locked && fontNormal != null) textButton.font = fontNormal;
            else if (!locked && fontLock != null) textButton.font = fontLock;
        }

        /// <summary>Phát tiếng click của nút, giống tiếng của một lần click bình thường.</summary>
        public void PlayClickSfx()
        {
            if (!playClickSfx || clickSfx == AudioSfxID.None) return;
            if (AudioController.HasInstance) AudioController.Instance.PlaySfx(clickSfx);
        }

        /// <summary>Bật/tắt hiệu ứng lắc lặp lại.</summary>
        public void SetShake(bool active)
        {
            if (active) StartShake();
            else StopShake();
        }

        /// <summary>Bắt đầu lắc lặp lại: chờ <c>shakeInterval</c> rồi lắc <c>shakeCycles</c> lần quanh trục Z.</summary>
        public void StartShake()
        {
            if (IsShaking) return;

            _shakingTarget = shakeTarget != null ? shakeTarget : transform;
            _shakeBaseRotation = _shakingTarget.localRotation;

            float step = shakeDuration / (shakeCycles * 2f);
            Vector3 baseEuler = _shakeBaseRotation.eulerAngles;
            Vector3 leftEuler = baseEuler + new Vector3(0f, 0f, shakeAngle);
            Vector3 rightEuler = baseEuler + new Vector3(0f, 0f, -shakeAngle);

            _shakeSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1).SetLink(gameObject);
            _shakeSequence.AppendInterval(shakeInterval);

            for (int i = 0; i < shakeCycles; i++)
            {
                _shakeSequence.Append(_shakingTarget.DOLocalRotate(leftEuler, step).SetEase(Ease.InOutSine));
                _shakeSequence.Append(_shakingTarget.DOLocalRotate(rightEuler, step).SetEase(Ease.InOutSine));
            }

            _shakeSequence.Append(_shakingTarget.DOLocalRotate(baseEuler, step * 0.5f).SetEase(Ease.InOutSine));
        }

        /// <summary>Dừng lắc và trả rotation về ban đầu.</summary>
        public void StopShake()
        {
            if (_shakeSequence == null) return;

            _shakeSequence.Kill();
            _shakeSequence = null;

            if (_shakingTarget != null) _shakingTarget.localRotation = _shakeBaseRotation;
        }

        /// <summary>Bật/tắt pulse và ghi nhớ để tự bật lại khi nút được enable.</summary>
        public void SetPulse(bool active)
        {
            pulseOnEnable = active;
            if (active) StartPulse();
            else StopPulse();
        }

        /// <summary>Bắt đầu pulse scale lặp yoyo. Không chạy khi nút đang inactive.</summary>
        public void StartPulse()
        {
            if (IsPulsing || !isActiveAndEnabled) return;

            Transform target = pulseTarget != null ? pulseTarget : transform;
            if (target != _pulsingTarget)
            {
                _pulsingTarget = target;
                _pulseBaseScale = target.localScale;
            }

            _pulsingTarget.localScale = _pulseBaseScale;
            _pulseTween = _pulsingTarget.DOScale(_pulseBaseScale * pulseScale, pulseDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        /// <summary>Dừng pulse và trả scale về ban đầu.</summary>
        public void StopPulse()
        {
            if (_pulseTween == null) return;

            _pulseTween.Kill();
            _pulseTween = null;

            if (_pulsingTarget != null) _pulsingTarget.localScale = _pulseBaseScale;
        }

        /// <summary>Listener runtime của onClick: phát tiếng click rồi chạy action đã gán.</summary>
        protected virtual void OnClickInternal()
        {
            PlayClickSfx();
            _cachedAction?.Invoke();
        }

        /// <summary>Xử lý pointer down: tạm dừng pulse trong lúc giữ.</summary>
        protected virtual void OnPointerDownInternal(PointerEventData eventData)
        {
            if (!IsPulsing) return;

            _pulseHeld = true;
            StopPulse();
        }

        /// <summary>Xử lý pointer up: bật lại pulse nếu đã tạm dừng lúc nhấn.</summary>
        protected virtual void OnPointerUpInternal(PointerEventData eventData)
        {
            if (!_pulseHeld) return;

            _pulseHeld = false;
            if (pulseOnEnable) StartPulse();
        }

        protected virtual void Awake()
        {
            EnsureClickListener();
        }

        protected virtual void OnEnable()
        {
            if (pulseOnEnable) StartPulse();
        }

        protected virtual void OnDisable()
        {
            _pulseHeld = false;
            StopPulse();
        }

        protected virtual void OnDestroy()
        {
            _cachedAction = null;

            _pulseTween?.Kill();
            _pulseTween = null;

            _shakeSequence?.Kill();
            _shakeSequence = null;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData) => OnPointerDownInternal(eventData);

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData) => OnPointerUpInternal(eventData);

        private void EnsureClickListener()
        {
            if (_clickListenerAdded || button == null) return;
            button.onClick.AddListener(OnClickInternal);
            _clickListenerAdded = true;
        }

        private void SetNotificationSprite(Sprite sprite)
        {
            if (notificationImage != null && sprite != null) notificationImage.sprite = sprite;
        }

        private void SetNotificationTextVisible(bool visible)
        {
            if (textNotification != null && textNotification.gameObject.activeSelf != visible) textNotification.gameObject.SetActive(visible);
        }

        private void PopNotification()
        {
            if (notification == null || notificationPunchScale <= 0f) return;

            Transform target = notification.transform;
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * notificationPunchScale, notificationPunchSeconds, 1, 0f)
                .SetUpdate(true)
                .SetLink(notification);
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (notification != null)
            {
                if (notificationImage == null) notificationImage = notification.GetComponent<Image>();
                if (textNotification == null) textNotification = notification.GetComponentInChildren<TMP_Text>(true);
            }

            if (textButton == null)
            {
                foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
                {
                    if (notification != null && text.transform.IsChildOf(notification.transform)) continue;
                    textButton = text;
                    break;
                }
            }
        }
#endif
    }
}
