using System;
using System.Collections.Generic;
using UnityEngine;

namespace YuHy.GameSdk
{
    public struct AdShowResult
    {
        public bool Shown;
        public bool Rewarded;
        public string Error;

        public static AdShowResult Failed(string error) => new AdShowResult { Error = error };
    }

    public interface IAdsProvider
    {
        AdNetwork Network { get; }
        bool IsInitialized { get; }
        event Action<AdRevenue> RevenuePaid;
        event Action<AdFormat> Opened;
        void Initialize(GameSdkConfig config, IEnumerable<AdFormat> formats, Action onInitialized);
        bool Handles(AdFormat format);
        void Load(AdFormat format);
        bool IsReady(AdFormat format);
        void Show(AdFormat format, string placement, Action<AdShowResult> onFinished);
        void ShowBanner();
        void HideBanner();
        void OpenDebugger();
    }

    public abstract class AdsProviderBase : IAdsProvider
    {
        private readonly Dictionary<AdFormat, int> failedAttempts = new Dictionary<AdFormat, int>();
        private readonly HashSet<AdFormat> formats = new HashSet<AdFormat>();
        private Action<AdShowResult> pendingShow;

        protected GameSdkConfig Config { get; private set; }

        public abstract AdNetwork Network { get; }
        public bool IsInitialized { get; private set; }

        public event Action<AdRevenue> RevenuePaid;
        public event Action<AdFormat> Opened;

        public void Initialize(GameSdkConfig config, IEnumerable<AdFormat> handledFormats, Action onInitialized)
        {
            Config = config;
            formats.UnionWith(handledFormats);
            OnInitialize(() => MainThread.Run(() =>
            {
                IsInitialized = true;
                GLog.Info($"{Network} ads initialized ({string.Join(", ", formats)}).");
                foreach (AdFormat format in formats)
                    if (format != AdFormat.Banner) Load(format);
                onInitialized?.Invoke();
            }));
        }

        public bool Handles(AdFormat format) => formats.Contains(format);

        public abstract void Load(AdFormat format);
        public abstract bool IsReady(AdFormat format);
        public abstract void ShowBanner();
        public abstract void HideBanner();
        public virtual void OpenDebugger() => GLog.Info($"{Network} has no debugger.");

        public void Show(AdFormat format, string placement, Action<AdShowResult> onFinished)
        {
            if (!IsInitialized || !Handles(format) || !IsReady(format))
            {
                onFinished?.Invoke(AdShowResult.Failed("not_ready"));
                if (IsInitialized && Handles(format)) Load(format);
                return;
            }
            if (pendingShow != null)
            {
                onFinished?.Invoke(AdShowResult.Failed("busy"));
                return;
            }
            pendingShow = onFinished;
            try
            {
                ShowFullscreen(format, placement);
            }
            catch (Exception e)
            {
                GLog.Exception(e);
                FinishShow(format, AdShowResult.Failed(e.Message));
            }
        }

        protected abstract void OnInitialize(Action done);
        protected abstract void ShowFullscreen(AdFormat format, string placement);

        protected string UnitId(AdFormat format) =>
            Network == AdNetwork.Max ? Config.maxAdUnits.Get(format) : Network == AdNetwork.Admob ? Config.admobAdUnits.Get(format) : "";

        protected void FinishShow(AdFormat format, AdShowResult result)
        {
            MainThread.Run(() =>
            {
                Action<AdShowResult> callback = pendingShow;
                pendingShow = null;
                if (!result.Shown) GLog.Warning($"{Network} {format} show failed: {result.Error}");
                callback?.Invoke(result);
                if (format != AdFormat.Banner) Load(format);
            });
        }

        protected void NotifyLoaded(AdFormat format)
        {
            failedAttempts[format] = 0;
            GLog.Verbose($"{Network} {format} loaded.");
        }

        protected void NotifyLoadFailed(AdFormat format, string error)
        {
            failedAttempts.TryGetValue(format, out int attempts);
            attempts++;
            failedAttempts[format] = attempts;
            float delay = Mathf.Min(Mathf.Pow(2f, Mathf.Min(attempts, 10)), Mathf.Max(2f, Config.maxLoadRetryDelay));
            GLog.Verbose($"{Network} {format} load failed ({error}), retry in {delay:0}s.");
            RetryLoad(format, delay);
        }

        protected void NotifyOpened(AdFormat format) => MainThread.Run(() => Opened?.Invoke(format));

        protected void NotifyRevenue(AdRevenue revenue) => MainThread.Run(() => RevenuePaid?.Invoke(revenue));

        private async void RetryLoad(AdFormat format, float delay)
        {
            try
            {
                await GameSdkRunner.DelayRealtime(delay);
                Load(format);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    public sealed class AdsPacing
    {
        private float startTime;
        private float lastInterstitialTime = float.NegativeInfinity;
        private float lastRewardedTime = float.NegativeInfinity;
        private float lastAppOpenTime = float.NegativeInfinity;

        public float FirstDelay { get; set; }
        public float Interval { get; set; }
        public float AfterRewarded { get; set; }
        public float AppOpenCooldown { get; set; }

        public AdsPacing(float now) => startTime = now;

        public bool CanShowInterstitial(float now, out string reason)
        {
            if (now - startTime < FirstDelay) { reason = "first_delay"; return false; }
            if (now - lastInterstitialTime < Interval) { reason = "interval"; return false; }
            if (now - lastAppOpenTime < Interval) { reason = "after_app_open"; return false; }
            if (now - lastRewardedTime < AfterRewarded) { reason = "after_rewarded"; return false; }
            reason = null;
            return true;
        }

        public bool CanShowAppOpen(float now) =>
            now - lastAppOpenTime >= AppOpenCooldown && now - lastInterstitialTime >= AppOpenCooldown;

        public float SecondsUntilInterstitial(float now) =>
            Mathf.Max(0f, Mathf.Max(startTime + FirstDelay, lastInterstitialTime + Interval, lastAppOpenTime + Interval, lastRewardedTime + AfterRewarded) - now);

        public void MarkInterstitial(float now) => lastInterstitialTime = now;
        public void MarkRewarded(float now) => lastRewardedTime = now;
        public void MarkAppOpen(float now) => lastAppOpenTime = now;
    }
}
