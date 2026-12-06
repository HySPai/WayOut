#if GSDK_ADMOB
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;

namespace YuHy.GameSdk
{
    internal sealed class AdmobAdsProvider : AdsProviderBase
    {
        private static readonly TimeSpan AppOpenLifetime = TimeSpan.FromHours(4);

        private readonly HashSet<AdFormat> loading = new HashSet<AdFormat>();
        private InterstitialAd interstitial;
        private RewardedAd rewarded;
        private AppOpenAd appOpen;
        private DateTime appOpenLoadedAt;
        private BannerView banner;
        private bool bannerWanted;
        private bool rewardEarned;

        public override AdNetwork Network => AdNetwork.Admob;

        protected override void OnInitialize(Action done)
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.Initialize(_ => done());
        }

        public override void Load(AdFormat format)
        {
            if (!Handles(format) || loading.Contains(format)) return;
            string id = UnitId(format);
            switch (format)
            {
                case AdFormat.Interstitial:
                    if (interstitial != null && interstitial.CanShowAd()) return;
                    loading.Add(format);
                    InterstitialAd.Load(id, new AdRequest(), (ad, error) => MainThread.Run(() =>
                    {
                        loading.Remove(format);
                        if (error != null || ad == null) { NotifyLoadFailed(format, error?.GetMessage() ?? "null ad"); return; }
                        interstitial?.Destroy();
                        interstitial = ad;
                        HookFullscreen(ad, format);
                        NotifyLoaded(format);
                    }));
                    break;

                case AdFormat.Rewarded:
                    if (rewarded != null && rewarded.CanShowAd()) return;
                    loading.Add(format);
                    RewardedAd.Load(id, new AdRequest(), (ad, error) => MainThread.Run(() =>
                    {
                        loading.Remove(format);
                        if (error != null || ad == null) { NotifyLoadFailed(format, error?.GetMessage() ?? "null ad"); return; }
                        rewarded?.Destroy();
                        rewarded = ad;
                        HookFullscreen(ad, format);
                        NotifyLoaded(format);
                    }));
                    break;

                case AdFormat.AppOpen:
                    if (AppOpenUsable()) return;
                    loading.Add(format);
                    AppOpenAd.Load(id, new AdRequest(), (ad, error) => MainThread.Run(() =>
                    {
                        loading.Remove(format);
                        if (error != null || ad == null) { NotifyLoadFailed(format, error?.GetMessage() ?? "null ad"); return; }
                        appOpen?.Destroy();
                        appOpen = ad;
                        appOpenLoadedAt = DateTime.UtcNow;
                        HookFullscreen(ad, format);
                        NotifyLoaded(format);
                    }));
                    break;

                case AdFormat.Banner:
                    EnsureBanner();
                    banner.LoadAd(new AdRequest());
                    break;
            }
        }

        public override bool IsReady(AdFormat format)
        {
            switch (format)
            {
                case AdFormat.Interstitial: return interstitial != null && interstitial.CanShowAd();
                case AdFormat.Rewarded: return rewarded != null && rewarded.CanShowAd();
                case AdFormat.AppOpen: return AppOpenUsable();
                case AdFormat.Banner: return banner != null;
                default: return false;
            }
        }

        protected override void ShowFullscreen(AdFormat format, string placement)
        {
            rewardEarned = false;
            switch (format)
            {
                case AdFormat.Interstitial: interstitial.Show(); break;
                case AdFormat.Rewarded: rewarded.Show(_ => rewardEarned = true); break;
                case AdFormat.AppOpen: appOpen.Show(); break;
            }
        }

        public override void ShowBanner()
        {
            if (!Handles(AdFormat.Banner)) return;
            bannerWanted = true;
            if (banner == null) Load(AdFormat.Banner);
            else banner.Show();
        }

        public override void HideBanner()
        {
            bannerWanted = false;
            banner?.Hide();
        }

        public override void OpenDebugger() =>
            MobileAds.OpenAdInspector(error =>
            {
                if (error != null) GLog.Warning("AdMob ad inspector: " + error.GetMessage());
            });

        private bool AppOpenUsable() =>
            appOpen != null && appOpen.CanShowAd() && DateTime.UtcNow - appOpenLoadedAt < AppOpenLifetime;

        private void EnsureBanner()
        {
            if (banner != null) return;
            AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            AdPosition position = Config.bannerPosition == BannerPosition.Top ? AdPosition.Top : AdPosition.Bottom;
            banner = new BannerView(UnitId(AdFormat.Banner), size, position);
            banner.OnBannerAdLoaded += () =>
            {
                NotifyLoaded(AdFormat.Banner);
                if (bannerWanted) banner.Show();
                else banner.Hide();
            };
            banner.OnBannerAdLoadFailed += error => NotifyLoadFailed(AdFormat.Banner, error?.GetMessage() ?? "unknown");
            banner.OnAdPaid += value => Revenue(AdFormat.Banner, value, banner.GetResponseInfo());
        }

        private void HookFullscreen(InterstitialAd ad, AdFormat format)
        {
            ad.OnAdFullScreenContentOpened += () => NotifyOpened(format);
            ad.OnAdFullScreenContentClosed += () => FinishShow(format, new AdShowResult { Shown = true });
            ad.OnAdFullScreenContentFailed += error => FinishShow(format, AdShowResult.Failed(error?.GetMessage() ?? "failed"));
            ad.OnAdPaid += value => Revenue(format, value, ad.GetResponseInfo());
        }

        private void HookFullscreen(RewardedAd ad, AdFormat format)
        {
            ad.OnAdFullScreenContentOpened += () => NotifyOpened(format);
            ad.OnAdFullScreenContentClosed += () => FinishShow(format, new AdShowResult { Shown = true, Rewarded = rewardEarned });
            ad.OnAdFullScreenContentFailed += error => FinishShow(format, AdShowResult.Failed(error?.GetMessage() ?? "failed"));
            ad.OnAdPaid += value => Revenue(format, value, ad.GetResponseInfo());
        }

        private void HookFullscreen(AppOpenAd ad, AdFormat format)
        {
            ad.OnAdFullScreenContentOpened += () => NotifyOpened(format);
            ad.OnAdFullScreenContentClosed += () => FinishShow(format, new AdShowResult { Shown = true });
            ad.OnAdFullScreenContentFailed += error => FinishShow(format, AdShowResult.Failed(error?.GetMessage() ?? "failed"));
            ad.OnAdPaid += value => Revenue(format, value, ad.GetResponseInfo());
        }

        private void Revenue(AdFormat format, AdValue value, ResponseInfo info)
        {
            if (value == null) return;
            NotifyRevenue(new AdRevenue
            {
                Network = AdNetwork.Admob,
                Format = format,
                AdUnitId = UnitId(format),
                AdSource = info?.GetLoadedAdapterResponseInfo()?.AdSourceName ?? "admob",
                Value = value.Value / 1000000.0,
                Currency = value.CurrencyCode,
                Precision = value.Precision.ToString(),
            });
        }
    }
}
#endif
