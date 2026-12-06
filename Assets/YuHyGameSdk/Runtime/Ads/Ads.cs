using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class Ads
    {
        private const string RemoveAdsKey = "gsdk_remove_ads";

        private static readonly Dictionary<AdFormat, IAdsProvider> ProviderByFormat = new Dictionary<AdFormat, IAdsProvider>();
        private static readonly List<IAdsProvider> Providers = new List<IAdsProvider>();
        private static GameSdkConfig config;
        private static AdsPacing pacing;
        private static bool bannerRequested;
        private static bool suppressNextResume;
        private static float suppressResumeUntil;
        private static DateTime pausedAtUtc;
        private static bool audioWasPaused;
        private static float timeScaleBeforeAd = 1f;

        public static bool IsInitialized { get; private set; }
        public static bool IsShowingFullscreen { get; private set; }
        public static bool IsBannerVisible { get; private set; }

        public static event Action Initialized;
        public static event Action<AdFormat> FullscreenOpened;
        public static event Action<AdFormat, AdShowResult> FullscreenClosed;
        public static event Action<AdRevenue> RevenuePaid;

        public static bool RemoveAds
        {
            get => SafePrefs.GetBool(RemoveAdsKey, false);
            set
            {
                SafePrefs.SetBool(RemoveAdsKey, value);
                SafePrefs.Save();
                if (value) HideBannerInternal();
                else if (bannerRequested) ShowBanner();
                Analytics.SetUserProperty("remove_ads", value ? "1" : "0");
            }
        }

        public static bool AdsEnabled => config != null && config.adsEnabled && RemoteConfig.GetBool(RemoteKeys.AdsEnabled, true);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ProviderByFormat.Clear();
            Providers.Clear();
            config = null;
            pacing = null;
            bannerRequested = false;
            suppressNextResume = false;
            suppressResumeUntil = 0f;
            IsInitialized = false;
            IsShowingFullscreen = false;
            IsBannerVisible = false;
            Initialized = null;
            FullscreenOpened = null;
            FullscreenClosed = null;
            RevenuePaid = null;
        }

        internal static void Initialize(GameSdkConfig sdkConfig)
        {
            config = sdkConfig;
            pacing = new AdsPacing(Time.realtimeSinceStartup);
            RefreshPacing();
            RemoteConfig.Updated += RefreshPacing;
            if (GameSdkRunner.Instance != null) GameSdkRunner.Instance.PauseChanged += OnPauseChanged;

            if (!config.adsEnabled)
            {
                GLog.Info("Ads disabled in config.");
                FinishInitialize();
                return;
            }

            var groups = new Dictionary<AdNetwork, List<AdFormat>>();
            foreach (AdFormat format in (AdFormat[])Enum.GetValues(typeof(AdFormat)))
            {
                AdNetwork network = config.NetworkFor(format);
                if (network == AdNetwork.None) continue;
                if (!UseFakeAds() && string.IsNullOrEmpty(config.AdUnitFor(format)))
                {
                    GLog.Warning($"{format}: no {network} ad unit id for this platform.");
                    continue;
                }
                AdNetwork key = UseFakeAds() ? AdNetwork.None : network;
                if (!groups.TryGetValue(key, out List<AdFormat> list)) groups[key] = list = new List<AdFormat>();
                list.Add(format);
            }

            int remaining = 0;
            foreach (KeyValuePair<AdNetwork, List<AdFormat>> group in groups)
            {
                IAdsProvider provider = CreateProvider(group.Key);
                if (provider == null) continue;
                Providers.Add(provider);
                foreach (AdFormat format in group.Value) ProviderByFormat[format] = provider;
                provider.RevenuePaid += OnRevenuePaid;
                provider.Opened += OnOpened;
                remaining++;
            }

            if (remaining == 0)
            {
                FinishInitialize();
                return;
            }

            foreach (IAdsProvider provider in Providers.ToArray())
            {
                List<AdFormat> formats = ProviderByFormat.Where(p => p.Value == provider).Select(p => p.Key).ToList();
                provider.Initialize(config, formats, () =>
                {
                    remaining--;
                    if (remaining == 0) FinishInitialize();
                });
            }
        }

        private static bool UseFakeAds()
        {
#if UNITY_EDITOR
            return config.useFakeAdsInEditor;
#else
            return false;
#endif
        }

        private static IAdsProvider CreateProvider(AdNetwork network)
        {
            switch (network)
            {
                case AdNetwork.None:
                    return new EditorFakeAdsProvider();
                case AdNetwork.Max:
#if GSDK_MAX
                    return new MaxAdsProvider();
#else
                    GLog.Error("AppLovin MAX is selected but module GSDK_MAX is off. Enable it in Tools > YuHy GameSdk > Manager > Modules.");
                    return null;
#endif
                case AdNetwork.Admob:
#if GSDK_ADMOB
                    return new AdmobAdsProvider();
#else
                    GLog.Error("AdMob is selected but module GSDK_ADMOB is off. Enable it in Tools > YuHy GameSdk > Manager > Modules.");
                    return null;
#endif
                default:
                    return null;
            }
        }

        private static void FinishInitialize()
        {
            IsInitialized = true;
            if (config.showBannerOnStart || bannerRequested) ShowBanner();
            Initialized?.Invoke();
        }

        private static void RefreshPacing()
        {
            if (pacing == null || config == null) return;
            pacing.FirstDelay = RemoteConfig.GetFloat(RemoteKeys.InterstitialFirstDelay, config.interstitialFirstDelay);
            pacing.Interval = RemoteConfig.GetFloat(RemoteKeys.InterstitialInterval, config.interstitialInterval);
            pacing.AfterRewarded = RemoteConfig.GetFloat(RemoteKeys.InterstitialAfterRewarded, config.interstitialAfterRewarded);
            pacing.AppOpenCooldown = RemoteConfig.GetFloat(RemoteKeys.AppOpenCooldown, config.appOpenCooldown);
        }

        public static IAdsProvider ProviderFor(AdFormat format) =>
            ProviderByFormat.TryGetValue(format, out IAdsProvider provider) ? provider : null;

        public static bool IsReady(AdFormat format)
        {
            IAdsProvider provider = ProviderFor(format);
            return provider != null && provider.IsInitialized && provider.IsReady(format);
        }

        public static bool IsRewardedReady => IsReady(AdFormat.Rewarded);
        public static bool IsInterstitialReady => IsReady(AdFormat.Interstitial);

        public static float SecondsUntilInterstitial => pacing?.SecondsUntilInterstitial(Time.realtimeSinceStartup) ?? 0f;

        public static bool CanShowInterstitial(out string reason)
        {
            if (!IsInitialized) { reason = "not_initialized"; return false; }
            if (!AdsEnabled) { reason = "ads_disabled"; return false; }
            if (RemoveAds) { reason = "remove_ads"; return false; }
            if (IsShowingFullscreen) { reason = "showing"; return false; }
            if (!pacing.CanShowInterstitial(Time.realtimeSinceStartup, out reason)) return false;
            if (!IsReady(AdFormat.Interstitial)) { reason = "not_ready"; return false; }
            reason = null;
            return true;
        }

        public static bool ShowInterstitial(string placement, Action onClosed = null)
        {
            if (!CanShowInterstitial(out string reason))
            {
                GLog.Verbose($"Interstitial '{placement}' skipped: {reason}");
                onClosed?.Invoke();
                return false;
            }
            ShowFullscreen(AdFormat.Interstitial, placement, result =>
            {
                if (result.Shown) pacing.MarkInterstitial(Time.realtimeSinceStartup);
                onClosed?.Invoke();
            });
            return true;
        }

        public static bool ShowRewarded(string placement, Action<bool> onResult)
        {
            if (!IsInitialized || !AdsEnabled || IsShowingFullscreen || !IsReady(AdFormat.Rewarded))
            {
                GLog.Verbose($"Rewarded '{placement}' not available.");
                Analytics.Log("ad_rewarded_unavailable", ("placement", placement));
                onResult?.Invoke(false);
                return false;
            }
            ShowFullscreen(AdFormat.Rewarded, placement, result =>
            {
                if (result.Shown) pacing.MarkRewarded(Time.realtimeSinceStartup);
                onResult?.Invoke(result.Rewarded);
            });
            return true;
        }

        public static bool TryShowAppOpen(string placement = "app_open", Action onClosed = null)
        {
            bool allowed = IsInitialized && AdsEnabled && !RemoveAds && !IsShowingFullscreen
                && pacing.CanShowAppOpen(Time.realtimeSinceStartup) && IsReady(AdFormat.AppOpen);
            if (!allowed)
            {
                onClosed?.Invoke();
                return false;
            }
            ShowFullscreen(AdFormat.AppOpen, placement, result =>
            {
                if (result.Shown) pacing.MarkAppOpen(Time.realtimeSinceStartup);
                onClosed?.Invoke();
            });
            return true;
        }

        public static void ShowBanner()
        {
            bannerRequested = true;
            if (!IsInitialized || !AdsEnabled || RemoveAds || !RemoteConfig.GetBool(RemoteKeys.BannerEnabled, true)) return;
            IAdsProvider provider = ProviderFor(AdFormat.Banner);
            if (provider == null) return;
            provider.ShowBanner();
            IsBannerVisible = true;
        }

        public static void HideBanner()
        {
            bannerRequested = false;
            HideBannerInternal();
        }

        public static void SuppressNextAppOpen() => suppressNextResume = true;

        public static void OpenDebugger()
        {
            IAdsProvider provider = Providers.FirstOrDefault();
            if (provider != null) provider.OpenDebugger();
            else GLog.Info("No ads provider initialized.");
        }

        public static void OpenDebugger(AdNetwork network)
        {
            IAdsProvider provider = Providers.FirstOrDefault(p => p.Network == network);
            if (provider != null) provider.OpenDebugger();
        }

        private static void HideBannerInternal()
        {
            IAdsProvider provider = ProviderFor(AdFormat.Banner);
            provider?.HideBanner();
            IsBannerVisible = false;
        }

        private static void ShowFullscreen(AdFormat format, string placement, Action<AdShowResult> onFinished)
        {
            IAdsProvider provider = ProviderFor(format);
            IsShowingFullscreen = true;
            BeginAdPause();
            Analytics.Log("ad_show_request", ("format", format.ToString()), ("placement", placement));
            provider.Show(format, placement, result => MainThread.Run(() =>
            {
                IsShowingFullscreen = false;
                suppressResumeUntil = Time.realtimeSinceStartup + 2f;
                EndAdPause();
                Analytics.Log(result.Shown ? "ad_show_complete" : "ad_show_failed",
                    ("format", format.ToString()), ("placement", placement), ("rewarded", result.Rewarded), ("error", result.Error ?? ""));
                FullscreenClosed?.Invoke(format, result);
                onFinished?.Invoke(result);
            }));
        }

        private static void BeginAdPause()
        {
            if (config.pauseAudioDuringAds)
            {
                audioWasPaused = AudioListener.pause;
                AudioListener.pause = true;
            }
            if (config.pauseTimeDuringAds)
            {
                timeScaleBeforeAd = Time.timeScale;
                Time.timeScale = 0f;
            }
        }

        private static void EndAdPause()
        {
            if (config.pauseAudioDuringAds) AudioListener.pause = audioWasPaused;
            if (config.pauseTimeDuringAds) Time.timeScale = timeScaleBeforeAd;
        }

        private static void OnOpened(AdFormat format) => FullscreenOpened?.Invoke(format);

        private static void OnRevenuePaid(AdRevenue revenue)
        {
            Analytics.LogAdRevenue(revenue);
            RevenuePaid?.Invoke(revenue);
        }

        private static void OnPauseChanged(bool paused)
        {
            if (paused)
            {
                pausedAtUtc = DateTime.UtcNow;
                return;
            }

            if (suppressNextResume)
            {
                suppressNextResume = false;
                return;
            }
            if (IsShowingFullscreen || Time.realtimeSinceStartup < suppressResumeUntil) return;
            if (!RemoteConfig.GetBool(RemoteKeys.AppOpenOnResume, config.appOpenOnResume)) return;
            double away = (DateTime.UtcNow - pausedAtUtc).TotalSeconds;
            if (away < RemoteConfig.GetFloat(RemoteKeys.AppOpenMinBackground, config.appOpenMinBackgroundSeconds)) return;
            TryShowAppOpen("resume");
        }
    }
}
