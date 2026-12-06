#if GSDK_ADJUST
using System.Collections.Generic;
using System.Globalization;
using AdjustSdk;

namespace YuHy.GameSdk
{
    internal sealed class AdjustAnalyticsSink : IAnalyticsSink
    {
        private readonly GameSdkConfig config;
        private readonly bool started;

        public AdjustAnalyticsSink(GameSdkConfig config)
        {
            this.config = config;
            string appToken = config.adjustAppToken.Current;
            if (string.IsNullOrEmpty(appToken))
            {
                GLog.Warning("Adjust app token is empty for this platform, Adjust disabled.");
                return;
            }

            var adjustConfig = new AdjustConfig(appToken, config.adjustSandbox ? AdjustEnvironment.Sandbox : AdjustEnvironment.Production)
            {
                LogLevel = config.adjustSandbox ? AdjustLogLevel.Verbose : AdjustLogLevel.Warn,
                IsSendingInBackgroundEnabled = true,
            };
            Adjust.InitSdk(adjustConfig);
            started = true;
            GLog.Info("Adjust started (" + (config.adjustSandbox ? "sandbox" : "production") + ").");
        }

        public string Name => "Adjust";

        public void LogEvent(string eventName, IReadOnlyList<AnalyticsParam> parameters)
        {
            if (!started) return;
            string token = config.AdjustTokenFor(eventName);
            if (string.IsNullOrEmpty(token)) return;
            var adjustEvent = new AdjustEvent(token);
            foreach (AnalyticsParam p in parameters)
                adjustEvent.AddCallbackParameter(p.Name, System.Convert.ToString(p.Value, CultureInfo.InvariantCulture));
            Adjust.TrackEvent(adjustEvent);
        }

        public void LogAdRevenue(AdRevenue revenue)
        {
            if (!started) return;
            var adRevenue = new AdjustAdRevenue(revenue.Network == AdNetwork.Max ? "applovin_max_sdk" : "admob_sdk")
            {
                AdRevenueNetwork = revenue.AdSource,
                AdRevenueUnit = revenue.AdUnitId,
                AdRevenuePlacement = revenue.Placement,
            };
            adRevenue.SetRevenue(revenue.Value, string.IsNullOrEmpty(revenue.Currency) ? "USD" : revenue.Currency);
            Adjust.TrackAdRevenue(adRevenue);
        }

        public void SetUserProperty(string name, string value)
        {
        }

        public void SetUserId(string userId)
        {
        }
    }
}
#endif
