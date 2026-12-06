#if GSDK_FIREBASE_ANALYTICS
using System.Collections.Generic;
using Firebase.Analytics;

namespace YuHy.GameSdk
{
    internal sealed class FirebaseAnalyticsSink : IAnalyticsSink
    {
        private readonly GameSdkConfig config;

        public FirebaseAnalyticsSink(GameSdkConfig config)
        {
            this.config = config;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
        }

        public string Name => "Firebase";

        public void LogEvent(string eventName, IReadOnlyList<AnalyticsParam> parameters)
        {
            if (parameters.Count == 0)
            {
                FirebaseAnalytics.LogEvent(eventName);
                return;
            }
            var converted = new Parameter[parameters.Count];
            for (int i = 0; i < parameters.Count; i++) converted[i] = Convert(parameters[i]);
            FirebaseAnalytics.LogEvent(eventName, converted);
        }

        public void LogAdRevenue(AdRevenue revenue)
        {
            if (revenue.Network == AdNetwork.Admob && !config.firebaseLogAdmobRevenue) return;
            FirebaseAnalytics.LogEvent("ad_impression",
                new Parameter("ad_platform", revenue.Network == AdNetwork.Max ? "AppLovin" : "Google AdMob"),
                new Parameter("ad_source", revenue.AdSource ?? ""),
                new Parameter("ad_format", revenue.Format.ToString()),
                new Parameter("ad_unit_name", revenue.AdUnitId ?? ""),
                new Parameter("placement", revenue.Placement ?? ""),
                new Parameter("currency", string.IsNullOrEmpty(revenue.Currency) ? "USD" : revenue.Currency),
                new Parameter("value", revenue.Value));
        }

        public void SetUserProperty(string name, string value) => FirebaseAnalytics.SetUserProperty(name, value);

        public void SetUserId(string userId) => FirebaseAnalytics.SetUserId(userId);

        private static Parameter Convert(AnalyticsParam p)
        {
            switch (p.Value)
            {
                case long l: return new Parameter(p.Name, l);
                case double d: return new Parameter(p.Name, d);
                default: return new Parameter(p.Name, p.Value?.ToString() ?? "");
            }
        }
    }
}
#endif
