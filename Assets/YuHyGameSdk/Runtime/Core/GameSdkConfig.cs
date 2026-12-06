using System;
using System.Collections.Generic;
using UnityEngine;

namespace YuHy.GameSdk
{
    public enum SdkLogLevel { Verbose, Info, Warning, Error, None }
    public enum AdNetwork { None, Max, Admob }
    public enum AdFormat { Banner, Interstitial, Rewarded, AppOpen }
    public enum BannerPosition { Bottom, Top }
    public enum DebugPanelMode { Off, DevelopmentBuildOnly, Always }
    public enum RemoteValueType { String, Number, Bool, Json }

    [Serializable]
    public struct PlatformString
    {
        public string android;
        public string ios;

        public string Current
        {
            get
            {
#if UNITY_IOS
                return ios?.Trim() ?? "";
#else
                return android?.Trim() ?? "";
#endif
            }
        }

        public bool IsSet => !string.IsNullOrEmpty(Current);
    }

    [Serializable]
    public sealed class AdUnitSet
    {
        public PlatformString banner;
        public PlatformString interstitial;
        public PlatformString rewarded;
        public PlatformString appOpen;

        public string Get(AdFormat format)
        {
            switch (format)
            {
                case AdFormat.Banner: return banner.Current;
                case AdFormat.Interstitial: return interstitial.Current;
                case AdFormat.Rewarded: return rewarded.Current;
                case AdFormat.AppOpen: return appOpen.Current;
                default: return "";
            }
        }
    }

    [Serializable]
    public sealed class AdjustEventToken
    {
        public string eventName;
        public PlatformString token;
    }

    [Serializable]
    public sealed class RemoteDefault
    {
        public string key;
        public RemoteValueType type;
        [TextArea(1, 6)] public string value;
        public bool editorOverride;
        [TextArea(1, 6)] public string editorValue;
    }

    [CreateAssetMenu(fileName = "GameSdkConfig", menuName = "YuHy GameSdk/Config")]
    public sealed class GameSdkConfig : ScriptableObject
    {
        public const string ResourcePath = "GameSdkConfig";

        [Header("General")]
        public bool autoInitialize = true;
        public string gameName = "My Game";
        public SdkLogLevel logLevel = SdkLogLevel.Info;
        public DebugPanelMode debugPanel = DebugPanelMode.DevelopmentBuildOnly;

        [Header("Privacy & Store")]
        public bool showPrivacyPopup = true;
        public string privacyPolicyUrl = "";
        public string termsOfServiceUrl = "";
        public bool useGoogleUmpConsent;
        public string iosAppStoreId = "";

        [Header("Internet")]
        public bool requireInternet;
        public float internetCheckInterval = 3f;

        [Header("Ads")]
        public bool adsEnabled = true;
        public bool useFakeAdsInEditor = true;
        public AdNetwork bannerNetwork = AdNetwork.Max;
        public AdNetwork interstitialNetwork = AdNetwork.Max;
        public AdNetwork rewardedNetwork = AdNetwork.Max;
        public AdNetwork appOpenNetwork = AdNetwork.Max;
        public AdUnitSet maxAdUnits = new AdUnitSet();
        public AdUnitSet admobAdUnits = new AdUnitSet();
        public bool maxVerboseLogging;
        public bool muteAds;

        [Header("Banner")]
        public bool showBannerOnStart;
        public BannerPosition bannerPosition = BannerPosition.Bottom;
        public Color bannerBackground = new Color(0f, 0f, 0f, 0f);

        [Header("Ads Pacing (Remote Config can override)")]
        public float interstitialFirstDelay = 30f;
        public float interstitialInterval = 30f;
        public float interstitialAfterRewarded = 20f;
        public bool appOpenOnResume = true;
        public float appOpenMinBackgroundSeconds = 5f;
        public float appOpenCooldown = 20f;
        public bool pauseAudioDuringAds = true;
        public bool pauseTimeDuringAds;
        public float maxLoadRetryDelay = 64f;

        [Header("Analytics")]
        public bool logEventsToConsole = true;
        public bool firebaseLogAdmobRevenue;
        public List<double> adRevenueMilestones = new List<double> { 0.01, 0.05, 0.1, 0.5, 1 };

        [Header("Adjust")]
        public PlatformString adjustAppToken;
        public bool adjustSandbox = true;
        public List<AdjustEventToken> adjustEvents = new List<AdjustEventToken>();

        [Header("Crashlytics")]
        public bool crashlyticsUncaughtAsFatal = true;

        [Header("Remote Config")]
        public float remoteFetchIntervalMinutes = 60f;
        public float remoteFetchTimeoutSeconds = 8f;
        public bool remoteRealtimeUpdates = true;
        public List<RemoteDefault> remoteDefaults = new List<RemoteDefault>();

        [Header("UI Theme")]
        public Color uiPrimaryColor = new Color(0.16f, 0.55f, 0.98f);
        public Color uiSecondaryColor = new Color(0.27f, 0.29f, 0.35f);
        public Color uiPanelColor = new Color(0.11f, 0.12f, 0.16f, 0.98f);
        public Color uiTextColor = Color.white;
        public Font uiFont;
        public bool uiAnimate = true;

        [Header("Texts")]
        public string privacyTitle = "Privacy";
        [TextArea(2, 6)] public string privacyMessage = "We use advertising and analytics services to keep this game free. By tapping Accept you agree to our Privacy Policy.";
        public string privacyPolicyButton = "Privacy Policy";
        public string privacyAcceptButton = "Accept";
        public string rateTitle = "Enjoying the game?";
        [TextArea(2, 6)] public string rateMessage = "Please take a moment to rate us. It really helps!";
        public string rateYesButton = "Rate 5 ★";
        public string rateLaterButton = "Later";
        public int rateMinSessions = 3;
        public int rateMaxPrompts = 3;
        public string noInternetTitle = "No Internet";
        [TextArea(2, 6)] public string noInternetMessage = "Please check your internet connection and try again.";
        public string noInternetRetryButton = "Retry";

        public AdNetwork NetworkFor(AdFormat format)
        {
            switch (format)
            {
                case AdFormat.Banner: return bannerNetwork;
                case AdFormat.Interstitial: return interstitialNetwork;
                case AdFormat.Rewarded: return rewardedNetwork;
                case AdFormat.AppOpen: return appOpenNetwork;
                default: return AdNetwork.None;
            }
        }

        public string AdUnitFor(AdFormat format)
        {
            switch (NetworkFor(format))
            {
                case AdNetwork.Max: return maxAdUnits.Get(format);
                case AdNetwork.Admob: return admobAdUnits.Get(format);
                default: return "";
            }
        }

        public string AdjustTokenFor(string eventName)
        {
            foreach (AdjustEventToken entry in adjustEvents)
                if (entry != null && entry.eventName == eventName && entry.token.IsSet) return entry.token.Current;
            return null;
        }
    }
}
