using System;
using DG.Tweening;
using UnityEngine;
using YuHy.GameSdk;

namespace WayOut
{
    /// <summary>Phía màn hình chứa native của <see cref="NativeSideShift"/>.</summary>
    public enum NativeSide
    {
        Right,
        Left,
    }

    /// <summary>
    /// Trượt một khung UI (panel popup) sang ngang để chừa chỗ cho native hình vuông ở bên phải, phía trên vùng banner.
    /// Với <see cref="NativeSide.Left"/> native nằm bên trái và khung giữ mép phải, chỉ thu nhỏ khi cần.
    /// <see cref="Play"/> chờ <c>delay</c> + RemoteConfig <c>delay_native</c>, trượt và thu khung vào vùng trống rồi gọi
    /// <see cref="NativeAds.ShowInRect(string, Rect)"/>; nếu không có native thì khung trượt về. Native bị đóng khi khung còn mở
    /// cũng làm khung trượt về vị trí và scale gốc. Parent của khung phải phủ toàn màn hình. Gọi <see cref="Dispose"/> trong
    /// <c>OnDestroy</c> của owner.
    /// Ví dụ: <c>_shift = new NativeSideShift(panel, gameObject); _shift.Play(placement, 0.1f);</c>
    /// </summary>
    public sealed class NativeSideShift : IDisposable
    {
        private const string DelayKey = "delay_native";
        private const float NearSquareRatio = 1.3f;
        private const float NearSquareScale = 0.7f;
        private const float DefaultDpi = 160f;
        private const float BannerHeightRatio = 0.15f;
        private const float BannerMinDp = 50f;
        private const float BannerMaxDp = 90f;

        private readonly RectTransform _target;
        private readonly GameObject _link;
        private readonly Action _handleNativeClosed;

        private Vector2 _basePos;
        private float _slideDuration = 0.35f;
        private Ease _slideEase = Ease.OutCubic;
        private float _sidePadding = 24f;
        private float _baseScale = 1f;
        private NativeSide _side = NativeSide.Right;
        private RectTransform _slot;
        private Rect _slotNormalized;
        private Sequence _anim;
        private bool _shifted;

        /// <summary>Khung đang bị dịch và native của nó vẫn trên màn hình.</summary>
        public bool IsShifted => _shifted;

        /// <summary>Tạo shifter cho <paramref name="target"/>; vị trí hiện tại của nó thành vị trí gốc. Tween gắn với <paramref name="link"/>.</summary>
        public NativeSideShift(RectTransform target, GameObject link)
        {
            _target = target;
            _link = link;
            _basePos = target != null ? target.anchoredPosition : Vector2.zero;
            _handleNativeClosed = HandleNativeClosed;
            NativeAds.OnClosed += _handleNativeClosed;
        }

        /// <summary>Đặt thời gian trượt, ease và padding quanh khung và ô native.</summary>
        public NativeSideShift Configure(float slideDuration, Ease slideEase, float sidePadding)
        {
            _slideDuration = Mathf.Max(0f, slideDuration);
            _slideEase = slideEase;
            _sidePadding = Mathf.Max(0f, sidePadding);
            return this;
        }

        /// <summary>Chọn phía hiển thị native (mặc định bên phải).</summary>
        public NativeSideShift SetSide(NativeSide side)
        {
            _side = side;
            return this;
        }

        /// <summary>Thời gian chờ thêm (giây) trước khi trượt và hiện native, lấy từ RemoteConfig <c>delay_native</c>.</summary>
        public static float ShowDelay => Mathf.Max(0f, RemoteConfig.GetFloat(DelayKey, 0f));

        /// <summary>
        /// Chờ <paramref name="delay"/> + <see cref="ShowDelay"/> giây, trượt khung đi và hiện native với <paramref name="placement"/>.
        /// <paramref name="baseScale"/> là scale của khung khi không có native. Không làm gì nếu placement rỗng hoặc native chưa sẵn sàng.
        /// </summary>
        public void Play(string placement, float delay, float baseScale = 1f)
        {
            Kill();
            _shifted = false;
            _baseScale = baseScale;

            if (_target == null || string.IsNullOrEmpty(placement) || !NativeAds.IsReady()) return;

            float totalDelay = Mathf.Max(0f, delay) + ShowDelay;
            _anim = DOTween.Sequence().SetUpdate(true).SetLink(_link);
            if (totalDelay > 0f) _anim.AppendInterval(totalDelay);
            _anim.AppendCallback(() => SlideIn(placement));
        }

        /// <summary>Dừng tween và đưa khung về vị trí gốc với scale <paramref name="scale"/>. Không ẩn native.</summary>
        public void ResetTarget(float scale = 1f)
        {
            Kill();
            _shifted = false;
            if (_target == null) return;

            _target.anchoredPosition = _basePos;
            _target.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Dừng trượt và ngừng theo dõi native (gọi khi khung bắt đầu đóng); khung giữ nguyên chỗ. Native cũng bị ẩn khi
        /// <see cref="NativeAds.ShouldCloseWithPopup"/>, ngược lại native ở lại cho người chơi tự đóng.
        /// </summary>
        public void Stop()
        {
            bool closeNative = _shifted && NativeAds.ShouldCloseWithPopup;
            Kill();
            _shifted = false;
            if (closeNative) NativeAds.Hide();
        }

        /// <summary>Gỡ đăng ký <see cref="NativeAds.OnClosed"/> và dừng tween.</summary>
        public void Dispose()
        {
            NativeAds.OnClosed -= _handleNativeClosed;
            Kill();
        }

        private void Kill()
        {
            _anim?.Kill();
            _anim = null;
        }

        private void SlideIn(string placement)
        {
            _anim = null;
            if (!IsAlive() || !NativeAds.IsReady()) return;
            if (!TryLayout(out float targetX, out float fitScale)) return;

            _anim = DOTween.Sequence().SetUpdate(true).SetLink(_link);
            _anim.Append(_target.DOAnchorPosX(targetX, _slideDuration).SetEase(_slideEase));
            _anim.Join(_target.DOScale(fitScale, _slideDuration).SetEase(_slideEase));
            _anim.OnComplete(() => ShowNative(placement));
        }

        private void ShowNative(string placement)
        {
            _anim = null;
            if (!IsAlive()) return;

            Canvas.ForceUpdateCanvases();
            _shifted = NativeAds.ShowInRect(placement, _slotNormalized);
            if (!_shifted) SlideBack();
        }

        private void HandleNativeClosed()
        {
            if (!_shifted) return;

            _shifted = false;
            if (!IsAlive()) return;

            SlideBack();
        }

        private void SlideBack()
        {
            Kill();
            if (_target == null) return;

            _anim = DOTween.Sequence().SetUpdate(true).SetLink(_link);
            _anim.Join(_target.DOAnchorPos(_basePos, _slideDuration).SetEase(_slideEase));
            _anim.Join(_target.DOScale(_baseScale, _slideDuration).SetEase(_slideEase));
        }

        private bool IsAlive() => _target != null && _link != null && _link.activeInHierarchy;

        private bool TryLayout(out float targetX, out float fitScale)
        {
            targetX = _basePos.x;
            fitScale = _baseScale;

            if (!(_target.parent is RectTransform area)) return false;

            Canvas.ForceUpdateCanvases();
            Rect bounds = area.rect;
            float shortSide = Mathf.Min(bounds.width, bounds.height);
            float longSide = Mathf.Max(bounds.width, bounds.height);
            if (shortSide <= 0f || Screen.height <= 0) return false;

            float bannerHeight = GetBannerHeightPixels() * bounds.height / Screen.height;
            float bandMin = bounds.yMin + bannerHeight + _sidePadding;
            float bandMax = bounds.yMax - _sidePadding;
            float maxSide = longSide / shortSide < NearSquareRatio ? shortSide * NearSquareScale : shortSide;
            float side = Mathf.Min(maxSide, bandMax - bandMin);
            if (side <= 0f) return false;

            float slotXMin = _side == NativeSide.Left ? bounds.xMin + _sidePadding : bounds.xMax - _sidePadding - side;
            float slotYMin = (bandMin + bandMax - side) * 0.5f;
            Rect slotLocal = new Rect(slotXMin, slotYMin, side, side);

            float baseLocalX = _target.localPosition.x - (_target.anchoredPosition.x - _basePos.x);
            float baseCenterX = baseLocalX + (0.5f - _target.pivot.x) * _target.rect.width * _baseScale;
            float width = _target.rect.width;

            if (_side == NativeSide.Left)
            {
                float available = baseCenterX + width * _baseScale * 0.5f - slotLocal.xMax - _sidePadding;
                if (available <= 0f || width <= 0f) return false;

                PlaceSlot(area, slotLocal);

                fitScale = Mathf.Min(_baseScale, Mathf.Clamp01(available / width));
                targetX = _basePos.x + width * (_baseScale - fitScale) * 0.5f - (0.5f - _target.pivot.x) * width * (fitScale - _baseScale);
                return true;
            }

            float freeMin = bounds.xMin;
            float freeMax = slotXMin;
            float freeWidth = freeMax - freeMin;
            if (freeWidth <= _sidePadding * 2f || width <= 0f) return false;

            PlaceSlot(area, slotLocal);

            float freeCenterX = (freeMin + freeMax) * 0.5f;
            fitScale = Mathf.Min(_baseScale, Mathf.Clamp01((freeWidth - _sidePadding * 2f) / width));
            targetX = _basePos.x + (freeCenterX - baseCenterX) - (0.5f - _target.pivot.x) * width * (fitScale - _baseScale);
            return true;
        }

        private void PlaceSlot(RectTransform area, Rect slotLocal)
        {
            Rect bounds = area.rect;
            Vector2 min = new Vector2((slotLocal.xMin - bounds.xMin) / bounds.width, (slotLocal.yMin - bounds.yMin) / bounds.height);
            Vector2 max = new Vector2((slotLocal.xMax - bounds.xMin) / bounds.width, (slotLocal.yMax - bounds.yMin) / bounds.height);
            _slotNormalized = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            if (_slot == null)
            {
                _slot = new GameObject("NativeSlot", typeof(RectTransform)).transform as RectTransform;
                _slot.SetParent(area, false);
            }

            _slot.anchorMin = min;
            _slot.anchorMax = max;
            _slot.pivot = new Vector2(0.5f, 0.5f);
            _slot.offsetMin = Vector2.zero;
            _slot.offsetMax = Vector2.zero;
        }

        private static float GetBannerHeightPixels()
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : DefaultDpi;
            float density = dpi / DefaultDpi;
            float bannerDp = Mathf.Clamp(Screen.height / density * BannerHeightRatio, BannerMinDp, BannerMaxDp);
            return bannerDp * density;
        }
    }
}
