using NUnit.Framework;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Logic của facade <see cref="NativeAds"/>: cổng điều kiện quảng cáo, provider và toán chuẩn hoá vùng.
    /// </summary>
    /// <remarks>Story type: Logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class NativeAdsTests
    {
        private static readonly Rect ValidRect = new Rect(0.1f, 0.2f, 0.5f, 0.3f);

        private sealed class SpyProvider : INativeAdProvider
        {
            public bool Available = true;
            public int ShowCalls;
            public int HideCalls;
            public Rect LastRect;
            public string LastHidden;

            public bool IsAvailable => Available;

            public bool Show(string placement, Rect normalizedRect)
            {
                ShowCalls++;
                LastRect = normalizedRect;
                return true;
            }

            public void Hide(string placement)
            {
                HideCalls++;
                LastHidden = placement;
            }
        }

        private GameObject _area;
        private GameObject _slot;
        private int _closedCount;

        private void CountClosed() => _closedCount++;

        [SetUp]
        public void SetUp()
        {
            _closedCount = 0;
            NativeAds.OnClosed += CountClosed;
        }

        [TearDown]
        public void TearDown()
        {
            NativeAds.OnClosed -= CountClosed;
            NativeAds.ResetToDefaults();
            if (_area != null) Object.DestroyImmediate(_area);
            if (_slot != null) Object.DestroyImmediate(_slot);
        }

        [Test]
        public void ShowInRect_ReturnsFalse_WhenProviderIsNoOp()
        {
            NativeAds.Provider = new NoOpNativeAdProvider();
            NativeAds.AdsAllowed = () => true;

            bool shown = NativeAds.ShowInRect("test", ValidRect);

            Assert.IsFalse(shown);
        }

        [Test]
        public void ShowInRect_ReturnsFalseAndSkipsProvider_WhenAdsNotAllowed()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;
            NativeAds.AdsAllowed = () => false;

            bool shown = NativeAds.ShowInRect("test", ValidRect);

            Assert.IsFalse(shown);
            Assert.AreEqual(0, spy.ShowCalls);
        }

        [Test]
        public void ShowInRect_ReturnsFalse_WhenProviderUnavailable()
        {
            SpyProvider spy = new SpyProvider { Available = false };
            NativeAds.Provider = spy;
            NativeAds.AdsAllowed = () => true;

            Assert.IsFalse(NativeAds.ShowInRect("test", ValidRect));
            Assert.AreEqual(0, spy.ShowCalls);
        }

        [Test]
        public void ShowInRect_ReturnsFalse_WhenRectIsEmpty()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;
            NativeAds.AdsAllowed = () => true;

            Assert.IsFalse(NativeAds.ShowInRect("test", Rect.zero));
            Assert.AreEqual(0, spy.ShowCalls);
        }

        [Test]
        public void ShowInRect_ForwardsRectToProvider_WhenAllowed()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;
            NativeAds.AdsAllowed = () => true;

            bool shown = NativeAds.ShowInRect("test", ValidRect);

            Assert.IsTrue(shown);
            Assert.AreEqual(1, spy.ShowCalls);
            Assert.AreEqual(ValidRect, spy.LastRect);
        }

        [Test]
        public void ShowInRect_ReturnsFalse_WithFakeProviderAndNoFakeInScene()
        {
            NativeAds.Provider = new FakeNativeAdProvider();
            NativeAds.AdsAllowed = () => true;

            Assert.IsFalse(NativeAds.IsReady());
            Assert.IsFalse(NativeAds.ShowInRect("test", ValidRect));
        }

        [Test]
        public void IsReady_True_WhenAllowedAndAvailable()
        {
            NativeAds.Provider = new SpyProvider();
            NativeAds.AdsAllowed = () => true;

            Assert.IsTrue(NativeAds.IsReady());
        }

        [Test]
        public void IsReady_False_WhenAdsNotAllowed()
        {
            NativeAds.Provider = new SpyProvider();
            NativeAds.AdsAllowed = () => false;

            Assert.IsFalse(NativeAds.IsReady());
        }

        [Test]
        public void IsReady_False_WhenProviderUnavailable()
        {
            NativeAds.Provider = new SpyProvider { Available = false };
            NativeAds.AdsAllowed = () => true;

            Assert.IsFalse(NativeAds.IsReady());
        }

        [Test]
        public void ShowInRect_TracksCurrentPlacement_WhenShown()
        {
            NativeAds.Provider = new SpyProvider();
            NativeAds.AdsAllowed = () => true;

            NativeAds.ShowInRect("pause", ValidRect);

            Assert.AreEqual("pause", NativeAds.CurrentPlacement);
        }

        [Test]
        public void HideCurrent_HidesLastShownPlacement_WithoutRaisingClosed()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;
            NativeAds.AdsAllowed = () => true;
            NativeAds.ShowInRect("pause", ValidRect);

            NativeAds.Hide();

            Assert.AreEqual(1, spy.HideCalls);
            Assert.AreEqual("pause", spy.LastHidden);
            Assert.IsNull(NativeAds.CurrentPlacement);
            Assert.AreEqual(0, _closedCount);
        }

        [Test]
        public void HideCurrent_DoesNothing_WhenNothingShown()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;

            NativeAds.Hide();

            Assert.AreEqual(0, spy.HideCalls);
        }

        [Test]
        public void NotifyClosed_RaisesOnClosedAndClearsCurrent()
        {
            NativeAds.Provider = new SpyProvider();
            NativeAds.AdsAllowed = () => true;
            NativeAds.ShowInRect("pause", ValidRect);

            NativeAds.NotifyClosed();

            Assert.AreEqual(1, _closedCount);
            Assert.IsNull(NativeAds.CurrentPlacement);
        }

        [Test]
        public void ResetToDefaults_RestoresShouldCloseWithPopup()
        {
            NativeAds.ShouldCloseWithPopup = false;

            NativeAds.ResetToDefaults();

            Assert.IsTrue(NativeAds.ShouldCloseWithPopup);
        }

        [Test]
        public void Hide_ForwardsToProvider()
        {
            SpyProvider spy = new SpyProvider();
            NativeAds.Provider = spy;

            NativeAds.Hide("test");

            Assert.AreEqual(1, spy.HideCalls);
        }

        [Test]
        public void NormalizedRect_MapsRectIntoUnitSquare()
        {
            Rect area = new Rect(-200f, -100f, 400f, 200f);
            Rect slot = new Rect(-100f, -50f, 200f, 100f);

            Rect result = NativeAds.NormalizedRect(slot, area);

            Assert.AreEqual(0.25f, result.xMin, 1e-4f);
            Assert.AreEqual(0.25f, result.yMin, 1e-4f);
            Assert.AreEqual(0.75f, result.xMax, 1e-4f);
            Assert.AreEqual(0.75f, result.yMax, 1e-4f);
        }

        [Test]
        public void NormalizedRect_ReturnsZero_WhenAreaIsEmpty()
        {
            Rect result = NativeAds.NormalizedRect(new Rect(0f, 0f, 10f, 10f), Rect.zero);

            Assert.AreEqual(Rect.zero, result);
        }

        [Test]
        public void NormalizedRect_ReturnsZero_WhenTransformsAreNull()
        {
            Assert.AreEqual(Rect.zero, NativeAds.NormalizedRect(null, null));
        }

        [Test]
        public void NormalizedRect_UsesRectTransformGeometry()
        {
            _area = new GameObject("Area", typeof(RectTransform));
            RectTransform area = (RectTransform)_area.transform;
            area.sizeDelta = new Vector2(400f, 200f);
            _slot = new GameObject("Slot", typeof(RectTransform));
            RectTransform slot = (RectTransform)_slot.transform;
            slot.SetParent(area, false);
            slot.sizeDelta = new Vector2(100f, 50f);

            Rect result = NativeAds.NormalizedRect(slot, area);

            Assert.AreEqual(0.375f, result.xMin, 1e-4f);
            Assert.AreEqual(0.375f, result.yMin, 1e-4f);
            Assert.AreEqual(0.625f, result.xMax, 1e-4f);
            Assert.AreEqual(0.625f, result.yMax, 1e-4f);
        }
    }
}
