using System;
using UnityEngine;
#if GSDK_ADMOB
using GoogleMobileAds.Ump.Api;
#endif

namespace YuHy.GameSdk
{
    public static class Privacy
    {
        private const string AcceptedKey = "gsdk_privacy_accepted";

        public static bool IsAccepted => PlayerPrefs.GetInt(AcceptedKey, 0) == 1;

        public static void OpenPrivacyPolicy()
        {
            GameSdkConfig config = GameSdk.Config;
            if (config == null || string.IsNullOrWhiteSpace(config.privacyPolicyUrl)) return;
            Ads.SuppressNextAppOpen();
            Application.OpenURL(config.privacyPolicyUrl);
        }

        public static void OpenTerms()
        {
            GameSdkConfig config = GameSdk.Config;
            if (config == null || string.IsNullOrWhiteSpace(config.termsOfServiceUrl)) return;
            Ads.SuppressNextAppOpen();
            Application.OpenURL(config.termsOfServiceUrl);
        }

        internal static void MarkAccepted()
        {
            PlayerPrefs.SetInt(AcceptedKey, 1);
            PlayerPrefs.Save();
            Analytics.Log("privacy_accepted");
        }
    }

    internal static class PrivacyFlow
    {
        public static async Awaitable RunAsync(GameSdkConfig config)
        {
            if (!config.showPrivacyPopup || Privacy.IsAccepted) return;
            var done = new AwaitableCompletionSource();
            bool hasPolicy = !string.IsNullOrWhiteSpace(config.privacyPolicyUrl);
            SdkPopup.Show(config.privacyTitle, config.privacyMessage,
                hasPolicy ? new SdkPopupButton(config.privacyPolicyButton, Privacy.OpenPrivacyPolicy, false, true) : null,
                new SdkPopupButton(config.privacyAcceptButton, () =>
                {
                    Privacy.MarkAccepted();
                    done.TrySetResult();
                }, true));
            await done.Awaitable;
        }
    }

    internal static class ConsentFlow
    {
        public static async Awaitable RunAsync(GameSdkConfig config)
        {
#if GSDK_ADMOB
            if (!config.useGoogleUmpConsent) return;
            var done = new AwaitableCompletionSource();
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
                {
                    if (updateError != null)
                    {
                        GLog.Warning("UMP consent update failed: " + updateError.Message);
                        MainThread.Run(() => done.TrySetResult());
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        if (formError != null) GLog.Warning("UMP consent form: " + formError.Message);
                        MainThread.Run(() => done.TrySetResult());
                    });
                });
            }
            catch (Exception e)
            {
                GLog.Exception(e);
                done.TrySetResult();
            }
            await done.Awaitable;
#else
            await Awaitable.NextFrameAsync();
#endif
        }
    }

    internal static class NoInternetGuard
    {
        public static async void Start(GameSdkConfig config)
        {
            if (!config.requireInternet) return;
            SdkPopup popup = null;
            try
            {
                while (GameSdkRunner.IsAlive)
                {
                    bool offline = Application.internetReachability == NetworkReachability.NotReachable;
                    if (offline && (popup == null || !popup.IsOpen))
                    {
                        Analytics.Log("no_internet_shown");
                        popup = SdkPopup.Show(config.noInternetTitle, config.noInternetMessage,
                            new SdkPopupButton(config.noInternetRetryButton, null, true, true));
                    }
                    else if (!offline && popup != null && popup.IsOpen)
                    {
                        popup.Close();
                        popup = null;
                    }
                    await GameSdkRunner.DelayRealtime(Mathf.Max(0.5f, config.internetCheckInterval));
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    public static class Rate
    {
        private const string RatedKey = "gsdk_rated";
        private const string PromptsKey = "gsdk_rate_prompts";

        public static bool HasRated => PlayerPrefs.GetInt(RatedKey, 0) == 1;
        public static int PromptCount => PlayerPrefs.GetInt(PromptsKey, 0);

        public static bool CanAsk
        {
            get
            {
                GameSdkConfig config = GameSdk.Config;
                return config != null && !HasRated && GameSdk.SessionCount >= config.rateMinSessions && PromptCount < config.rateMaxPrompts;
            }
        }

        public static bool TryAsk(Action onClosed = null)
        {
            if (!CanAsk) return false;
            Ask(onClosed);
            return true;
        }

        public static void Ask(Action onClosed = null)
        {
            GameSdkConfig config = GameSdk.Config ?? GameSdk.LoadConfig();
            PlayerPrefs.SetInt(PromptsKey, PromptCount + 1);
            PlayerPrefs.Save();
            Analytics.Log("rate_prompt", ("count", PromptCount));
            SdkPopup.Show(config.rateTitle, config.rateMessage,
                new SdkPopupButton(config.rateLaterButton, () =>
                {
                    Analytics.Log("rate_later");
                    onClosed?.Invoke();
                }),
                new SdkPopupButton(config.rateYesButton, () =>
                {
                    OpenStore();
                    onClosed?.Invoke();
                }, true));
        }

        public static void OpenStore()
        {
            PlayerPrefs.SetInt(RatedKey, 1);
            PlayerPrefs.Save();
            Analytics.Log("rate_open_store");
            Ads.SuppressNextAppOpen();
            Application.OpenURL(StoreUrl);
        }

        public static string StoreUrl
        {
            get
            {
#if UNITY_IOS
                string id = GameSdk.Config != null ? GameSdk.Config.iosAppStoreId : "";
                return "itms-apps://itunes.apple.com/app/id" + id + "?action=write-review";
#else
                return "market://details?id=" + Application.identifier;
#endif
            }
        }
    }
}
