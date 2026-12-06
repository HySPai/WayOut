using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace WayOut
{
    /// <summary>
    /// Popup có nền mờ và panel nảy lên khi mở. Hoạt động cả khi GameObject bị SetActive trực tiếp.
    /// Khi có <c>nativePlacement</c>, sau khi mở xong panel trượt sang trái để hiện native bên phải màn hình (<see cref="NativeSideShift"/>).
    /// </summary>
    public sealed class PopupView : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private enum State
        {
            Hidden,
            Showing,
            Shown,
            Hiding
        }

        /// <summary>Tắt để mở/đóng popup tức thì (giảm chuyển động).</summary>
        public static bool AnimationsEnabled = true;

        private const float NativeSlideDuration = 0.35f;
        private const float NativeSidePadding = 24f;

        [SerializeField] private Image dim;
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup panelGroup;

        [Header("Native")]
        [SerializeField] private string nativePlacement;
        [SerializeField] private float nativeDelay = 0.1f;

        [Header("Animation")]
        [SerializeField] private float showDuration = 0.28f;
        [SerializeField] private float hideDuration = 0.14f;
        [SerializeField] private float startScale = 0.85f;

        private State _state;
        private float _dimAlpha = 1f;
        private Tween _tween;
        private NativeSideShift _shift;

        /// <summary>Raised khi animation mở hoàn tất.</summary>
        public event Action Opened;

        /// <summary>Raised khi popup bị tắt (sau animation đóng hoặc SetActive(false)).</summary>
        public event Action Closed;

        /// <summary>Popup đang mở hoặc đang mở dần (không tính đang đóng).</summary>
        public bool IsOpen => _state == State.Showing || _state == State.Shown;

        private void Awake()
        {
            if (dim != null) _dimAlpha = dim.color.a;
            if (panel != null) _shift = new NativeSideShift(panel, gameObject);
        }

        private void OnDestroy()
        {
            _shift?.Dispose();
            _shift = null;
        }

        private void OnEnable() => PlayShow();

        private void OnDisable()
        {
            KillTween();
            if (_shift != null)
            {
                _shift.Stop();
                _shift.ResetTarget(1f);
            }

            RestoreRestState();
            if (_state == State.Hidden) return;
            _state = State.Hidden;
            Closed?.Invoke();
        }

        /// <summary>Mở popup có animation.</summary>
        public void Show()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            else if (_state == State.Hiding || _state == State.Hidden) PlayShow();
        }

        /// <summary>Đóng popup có animation rồi tắt GameObject.</summary>
        public void Hide()
        {
            if (!gameObject.activeSelf || _state == State.Hiding) return;
            PlayHide();
        }

        /// <summary>Tắt popup ngay, không animation.</summary>
        public void HideImmediate()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void PlayShow()
        {
            KillTween();
            _shift?.ResetTarget(1f);
            _state = State.Showing;
            SetInteractable(true);

            if (!AnimationsEnabled)
            {
                RestoreRestState();
                CompleteShow();
                return;
            }

            if (dim != null) SetDimAlpha(0f);
            if (panel != null) panel.localScale = Vector3.one * startScale;
            if (panelGroup != null) panelGroup.alpha = 0f;

            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (dim != null) sequence.Join(dim.DOFade(_dimAlpha, showDuration * 0.7f).SetEase(Ease.OutQuad));
            if (panel != null) sequence.Join(panel.DOScale(1f, showDuration).SetEase(Ease.OutBack));
            if (panelGroup != null) sequence.Join(panelGroup.DOFade(1f, showDuration * 0.6f).SetEase(Ease.OutQuad));
            sequence.OnComplete(CompleteShow);
            _tween = sequence;
        }

        private void PlayHide()
        {
            KillTween();
            _shift?.Stop();
            _state = State.Hiding;
            SetInteractable(false);

            if (!AnimationsEnabled)
            {
                gameObject.SetActive(false);
                return;
            }

            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (dim != null) sequence.Join(dim.DOFade(0f, hideDuration).SetEase(Ease.InQuad));
            if (panel != null) sequence.Join(panel.DOScale(startScale * panel.localScale.x, hideDuration).SetEase(Ease.InQuad));
            if (panelGroup != null) sequence.Join(panelGroup.DOFade(0f, hideDuration).SetEase(Ease.InQuad));
            sequence.OnComplete(() => gameObject.SetActive(false));
            _tween = sequence;
        }

        private void CompleteShow()
        {
            _tween = null;
            _state = State.Shown;
            if (_shift != null)
            {
                _shift.Configure(AnimationsEnabled ? NativeSlideDuration : 0f, Ease.OutCubic, NativeSidePadding);
                _shift.Play(nativePlacement, nativeDelay);
            }

            Opened?.Invoke();
        }

        private void KillTween()
        {
            if (_tween == null) return;
            _tween.Kill();
            _tween = null;
        }

        private void RestoreRestState()
        {
            if (dim != null) SetDimAlpha(_dimAlpha);
            if (panel != null) panel.localScale = Vector3.one;
            if (panelGroup != null) panelGroup.alpha = 1f;
        }

        private void SetInteractable(bool value)
        {
            if (panelGroup != null) panelGroup.blocksRaycasts = value;
        }

        private void SetDimAlpha(float alpha)
        {
            Color color = dim.color;
            color.a = alpha;
            dim.color = color;
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (dim == null)
            {
                Transform child = transform.Find("Dim");
                if (child != null) dim = child.GetComponent<Image>();
            }

            if (panel == null)
            {
                Transform child = transform.Find("Panel");
                if (child != null) panel = child as RectTransform;
            }

            if (panelGroup == null && panel != null) panelGroup = panel.GetComponent<CanvasGroup>();
        }
#endif
    }
}
