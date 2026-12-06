using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Nguồn quảng cáo native có thể thay thế. Gắn bản thật bằng <c>NativeAds.Provider = new MyProvider();</c>.
    /// </summary>
    public interface INativeAdProvider
    {
        /// <summary>Provider có khả năng hiển thị quảng cáo hay không.</summary>
        bool IsAvailable { get; }

        /// <summary>Hiển thị quảng cáo trong vùng chuẩn hoá (0..1) của màn hình. Trả về true nếu có quảng cáo hiển thị.</summary>
        bool Show(string placement, Rect normalizedRect);

        /// <summary>Ẩn quảng cáo của placement. Khi người chơi tự đóng quảng cáo, provider gọi <c>NativeAds.NotifyClosed()</c>.</summary>
        void Hide(string placement);
    }
}
