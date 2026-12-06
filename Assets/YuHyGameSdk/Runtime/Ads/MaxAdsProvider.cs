#if GSDK_MAX
using System;

namespace YuHy.GameSdk
{
    internal sealed class MaxAdsProvider : AdsProviderBase
    {
        private AdFormat showingFormat;
        private bool rewardEarned;
        private bool bannerCreated;

        public override AdNetwork Network => AdNetwork.Max;

        protected override void OnInitialize(Action done)
        {
            Subscribe();
            Action<MaxSdkBase.SdkConfiguration> onInitialized = null;
            onInitialized = configuration =>
            {
                MaxSdkCallbacks.OnSdkInitializedEvent -= onInitialized;
                if (!configuration.IsSuccessfullyInitialized) GLog.Warning("MAX reported an unsuccessful initialization.");
                MaxSdk.SetMuted(Config.muteAds);
                done();
            };
            MaxSdkCallbacks.OnSdkInitializedEvent += onInitialized;
            MaxSdk.SetVerboseLogging(Config.maxVerboseLogging);
            MaxSdk.InitializeSdk();
        }

        private void Subscribe()
        {
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (id, info) => OnLoaded(AdFormat.Interstitial, id);
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (id, error) => OnLoadFailed(AdFormat.Interstitial, id, error);
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (id, info) => OnDisplayed(AdFormat.Interstitial, id);
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (id, error, info) => OnDisplayFailed(AdFormat.Interstitial, id, error);
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (id, info) => OnHidden(AdFormat.Interstitial, id);
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += (id, info) => OnRevenue(AdFormat.Interstitial, id, info);

            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (id, info) => OnLoaded(AdFormat.Rewarded, id);
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (id, error) => OnLoadFailed(AdFormat.Rewarded, id, error);
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += (id, info) => OnDisplayed(AdFormat.Rewarded, id);
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (id, error, info) => OnDisplayFailed(AdFormat.Rewarded, id, error);
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (id, reward, info) =>
            {
                if (id == UnitId(AdFormat.Rewarded)) rewardEarned = true;
            };
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (id, info) => OnHidden(AdFormat.Rewarded, id);
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += (id, info) => OnRevenue(AdFormat.Rewarded, id, info);

            MaxSdkCallbacks.AppOpen.OnAdLoadedEvent += (id, info) => OnLoaded(AdFormat.AppOpen, id);
            MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent += (id, error) => OnLoadFailed(AdFormat.AppOpen, id, error);
            MaxSdkCallbacks.AppOpen.OnAdDisplayedEvent += (id, info) => OnDisplayed(AdFormat.AppOpen, id);
            MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += (id, error, info) => OnDisplayFailed(AdFormat.AppOpen, id, error);
            MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += (id, info) => OnHidden(AdFormat.AppOpen, id);
            MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += (id, info) => OnRevenue(AdFormat.AppOpen, id, info);

            MaxSdkCallbacks.Banner.OnAdLoadedEvent += (id, info) => OnLoaded(AdFormat.Banner, id);
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += (id, error) =>
            {
                if (id == UnitId(AdFormat.Banner)) GLog.Verbose("MAX banner load failed: " + error?.Message);
            };
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += (id, info) => OnRevenue(AdFormat.Banner, id, info);
        }

        public override void Load(AdFormat format)
        {
            if (!Handles(format)) return;
            string id = UnitId(format);
            switch (format)
            {
                case AdFormat.Interstitial:
                    if (!MaxSdk.IsInterstitialReady(id)) MaxSdk.LoadInterstitial(id);
                    break;
                case AdFormat.Rewarded:
                    if (!MaxSdk.IsRewardedAdReady(id)) MaxSdk.LoadRewardedAd(id);
                    break;
                case AdFormat.AppOpen:
                    if (!MaxSdk.IsAppOpenAdReady(id)) MaxSdk.LoadAppOpenAd(id);
                    break;
                case AdFormat.Banner:
                    EnsureBanner();
                    break;
            }
        }

        public override bool IsReady(AdFormat format)
        {
            if (!Handles(format)) return false;
            string id = UnitId(format);
            switch (format)
            {
                case AdFormat.Interstitial: return MaxSdk.IsInterstitialReady(id);
                case AdFormat.Rewarded: return MaxSdk.IsRewardedAdReady(id);
                case AdFormat.AppOpen: return MaxSdk.IsAppOpenAdReady(id);
                case AdFormat.Banner: return bannerCreated;
                default: return false;
            }
        }

        protected override void ShowFullscreen(AdFormat format, string placement)
        {
            showingFormat = format;
            rewardEarned = false;
            string id = UnitId(format);
            switch (format)
            {
                case AdFormat.Interstitial: MaxSdk.ShowInterstitial(id, placement); break;
                case AdFormat.Rewarded: MaxSdk.ShowRewardedAd(id, placement); break;
                case AdFormat.AppOpen: MaxSdk.ShowAppOpenAd(id, placement); break;
            }
        }

        public override void ShowBanner()
        {
            if (!Handles(AdFormat.Banner)) return;
            EnsureBanner();
            MaxSdk.ShowBanner(UnitId(AdFormat.Banner));
        }

        public override void HideBanner()
        {
            if (bannerCreated) MaxSdk.HideBanner(UnitId(AdFormat.Banner));
        }

        public override void OpenDebugger() => MaxSdk.ShowMediationDebugger();

        private void EnsureBanner()
        {
            if (bannerCreated) return;
            string id = UnitId(AdFormat.Banner);
            var position = Config.bannerPosition == BannerPosition.Top
                ? MaxSdkBase.AdViewPosition.TopCenter
                : MaxSdkBase.AdViewPosition.BottomCenter;
            MaxSdk.CreateBanner(id, new MaxSdkBase.AdViewConfiguration(position));
            MaxSdk.SetBannerBackgroundColor(id, Config.bannerBackground);
            bannerCreated = true;
        }

        private bool Matches(AdFormat format, string adUnitId) => Handles(format) && adUnitId == UnitId(format);

        private void OnLoaded(AdFormat format, string adUnitId)
        {
            if (Matches(format, adUnitId)) NotifyLoaded(format);
        }

        private void OnLoadFailed(AdFormat format, string adUnitId, MaxSdkBase.ErrorInfo error)
        {
            if (Matches(format, adUnitId)) NotifyLoadFailed(format, error?.Message ?? "unknown");
        }

        private void OnDisplayed(AdFormat format, string adUnitId)
        {
            if (Matches(format, adUnitId)) NotifyOpened(format);
        }

        private void OnDisplayFailed(AdFormat format, string adUnitId, MaxSdkBase.ErrorInfo error)
        {
            if (Matches(format, adUnitId)) FinishShow(format, AdShowResult.Failed(error?.Message ?? "display_failed"));
        }

        private void OnHidden(AdFormat format, string adUnitId)
        {
            if (!Matches(format, adUnitId)) return;
            bool rewarded = format == AdFormat.Rewarded && rewardEarned;
            rewardEarned = false;
            FinishShow(format, new AdShowResult { Shown = true, Rewarded = rewarded });
        }

        private void OnRevenue(AdFormat format, string adUnitId, MaxSdkBase.AdInfo info)
        {
            if (!Matches(format, adUnitId) || info == null) return;
            NotifyRevenue(new AdRevenue
            {
                Network = AdNetwork.Max,
                Format = format,
                AdUnitId = adUnitId,
                AdSource = info.NetworkName,
                Placement = info.Placement,
                Value = info.Revenue,
                Currency = "USD",
                Precision = info.RevenuePrecision,
            });
        }
    }
}
#endif
