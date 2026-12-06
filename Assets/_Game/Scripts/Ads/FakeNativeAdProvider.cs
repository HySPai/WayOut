using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Provider giả cho Editor/development build: hiển thị <see cref="FakeNativeAd"/> trong scene. Không sẵn sàng khi scene không có FakeNativeAd.
    /// </summary>
    public sealed class FakeNativeAdProvider : INativeAdProvider
    {
        public bool IsAvailable => FakeNativeAd.Instance != null;

        public bool Show(string placement, Rect normalizedRect)
        {
            FakeNativeAd fake = FakeNativeAd.Instance;
            if (fake == null) return false;
            fake.Show(placement, normalizedRect);
            return true;
        }

        public void Hide(string placement)
        {
            FakeNativeAd fake = FakeNativeAd.Instance;
            if (fake != null) fake.Hide();
        }
    }
}
