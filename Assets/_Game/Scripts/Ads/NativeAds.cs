using System;
using UnityEngine;
using YuHy.GameSdk;

namespace WayOut
{
    /// <summary>
    /// Facade quảng cáo native với provider thay thế được. Mặc định: provider giả trong Editor/development build, provider rỗng ở bản release.
    /// </summary>
    /// <example>
    /// <code>
    /// NativeAds.Provider = new MyAdMobNativeProvider();
    /// bool shown = NativeAds.ShowInRect("pause", slotRect, canvasRect);
    /// </code>
    /// </example>
    public static class NativeAds
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        private static INativeAdProvider _provider;
        private static Func<bool> _adsAllowed;
        private static string _current;

        /// <summary>Raised khi người chơi đóng native đang hiển thị (provider gọi <see cref="NotifyClosed"/>).</summary>
        public static event Action OnClosed;

        /// <summary>True: native bị ẩn cùng popup khi popup đóng. False: native ở lại cho người chơi tự đóng.</summary>
        public static bool ShouldCloseWithPopup = true;

        /// <summary>Placement của native đang hiển thị, null nếu không có.</summary>
        public static string CurrentPlacement => _current;

        /// <summary>Provider hiện tại.</summary>
        public static INativeAdProvider Provider
        {
            get => _provider ?? (_provider = CreateDefaultProvider());
            set => _provider = value;
        }

        /// <summary>Điều kiện cho phép hiển thị quảng cáo. Mặc định: <c>Ads.AdsEnabled &amp;&amp; !Ads.RemoveAds</c>.</summary>
        public static Func<bool> AdsAllowed
        {
            get => _adsAllowed ?? DefaultAdsAllowed;
            set => _adsAllowed = value;
        }

        /// <summary>Trả provider, điều kiện, placement hiện tại và <see cref="ShouldCloseWithPopup"/> về mặc định. Không gỡ subscriber của <see cref="OnClosed"/>.</summary>
        public static void ResetToDefaults()
        {
            _provider = null;
            _adsAllowed = null;
            _current = null;
            ShouldCloseWithPopup = true;
        }

        /// <summary>Có thể hiển thị native ngay lúc này: quảng cáo được phép và provider sẵn sàng.</summary>
        public static bool IsReady() => AdsAllowed() && Provider.IsAvailable;

        /// <summary>Hiển thị native trong vùng của slot, quy đổi theo area (thường là root canvas). Trả về false nếu không có quảng cáo.</summary>
        public static bool ShowInRect(string placement, RectTransform slot, RectTransform area)
        {
            return ShowInRect(placement, NormalizedRect(slot, area));
        }

        /// <summary>Hiển thị native trong vùng chuẩn hoá cho trước. Trả về false nếu bị tắt quảng cáo, provider không sẵn sàng hoặc vùng rỗng.</summary>
        public static bool ShowInRect(string placement, Rect normalizedRect)
        {
            if (!AdsAllowed()) return false;
            INativeAdProvider provider = Provider;
            if (!provider.IsAvailable) return false;
            if (normalizedRect.width <= 0f || normalizedRect.height <= 0f) return false;
            if (!provider.Show(placement, normalizedRect)) return false;
            _current = placement;
            return true;
        }

        /// <summary>Ẩn native của placement.</summary>
        public static void Hide(string placement)
        {
            Provider.Hide(placement);
            if (_current == placement) _current = null;
        }

        /// <summary>Ẩn native đang hiển thị (placement hiển thị gần nhất). Không raise <see cref="OnClosed"/>.</summary>
        public static void Hide()
        {
            if (_current == null) return;
            string placement = _current;
            _current = null;
            Provider.Hide(placement);
        }

        /// <summary>Provider gọi khi người chơi tự đóng native: xoá placement hiện tại và raise <see cref="OnClosed"/>.</summary>
        public static void NotifyClosed()
        {
            _current = null;
            OnClosed?.Invoke();
        }

        /// <summary>Quy đổi vùng của slot sang toạ độ chuẩn hoá (0..1) trong area. Trả về Rect.zero nếu đầu vào không hợp lệ.</summary>
        public static Rect NormalizedRect(RectTransform slot, RectTransform area)
        {
            if (slot == null || area == null) return Rect.zero;

            slot.GetWorldCorners(Corners);
            Vector3 min = area.InverseTransformPoint(Corners[0]);
            Vector3 max = area.InverseTransformPoint(Corners[2]);
            return NormalizedRect(Rect.MinMaxRect(min.x, min.y, max.x, max.y), area.rect);
        }

        /// <summary>Chuẩn hoá <paramref name="slotInArea"/> theo <paramref name="area"/> (cùng hệ toạ độ). Trả về Rect.zero nếu area rỗng.</summary>
        public static Rect NormalizedRect(Rect slotInArea, Rect area)
        {
            if (area.width <= 0f || area.height <= 0f) return Rect.zero;

            return Rect.MinMaxRect(
                (slotInArea.xMin - area.xMin) / area.width,
                (slotInArea.yMin - area.yMin) / area.height,
                (slotInArea.xMax - area.xMin) / area.width,
                (slotInArea.yMax - area.yMin) / area.height);
        }

        private static bool DefaultAdsAllowed() => Ads.AdsEnabled && !Ads.RemoveAds;

        private static INativeAdProvider CreateDefaultProvider()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return new FakeNativeAdProvider();
#else
            return new NoOpNativeAdProvider();
#endif
        }
    }
}
