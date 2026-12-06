using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Provider rỗng dùng cho bản build cho tới khi SDK hỗ trợ native/MREC: không hiển thị gì.
    /// </summary>
    public sealed class NoOpNativeAdProvider : INativeAdProvider
    {
        public bool IsAvailable => false;

        public bool Show(string placement, Rect normalizedRect) => false;

        public void Hide(string placement)
        {
        }
    }
}
