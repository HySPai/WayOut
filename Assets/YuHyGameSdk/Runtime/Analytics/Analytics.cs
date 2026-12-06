using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace YuHy.GameSdk
{
    public readonly struct AnalyticsParam
    {
        public readonly string Name;
        public readonly object Value;

        public AnalyticsParam(string name, object value)
        {
            Name = name;
            Value = value;
        }

        public override string ToString() => Name + "=" + Convert.ToString(Value, CultureInfo.InvariantCulture);
    }

    public struct AdRevenue
    {
        public AdNetwork Network;
        public AdFormat Format;
        public string AdUnitId;
        public string AdSource;
        public string Placement;
        public double Value;
        public string Currency;
        public string Precision;
    }

    public interface IAnalyticsSink
    {
        string Name { get; }
        void LogEvent(string eventName, IReadOnlyList<AnalyticsParam> parameters);
        void LogAdRevenue(AdRevenue revenue);
        void SetUserProperty(string name, string value);
        void SetUserId(string userId);
    }

    public static class Analytics
    {
        private const string TotalRevenueKey = "gsdk_total_ad_revenue";
        private const int MaxNameLength = 40;
        private const int MaxStringValueLength = 100;

        private static readonly List<IAnalyticsSink> Sinks = new List<IAnalyticsSink>();
        private static readonly List<Action> Pending = new List<Action>();
        private static bool ready;

        public static event Action<string, IReadOnlyList<AnalyticsParam>> EventLogged;

        public static bool IsReady => ready;

        public static double TotalAdRevenue => SafePrefs.GetDouble(TotalRevenueKey, 0d);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Sinks.Clear();
            Pending.Clear();
            ready = false;
            EventLogged = null;
        }

        public static void AddSink(IAnalyticsSink sink)
        {
            if (sink == null || Sinks.Contains(sink)) return;
            Sinks.Add(sink);
            GLog.Verbose("Analytics sink added: " + sink.Name);
        }

        internal static void MarkReady()
        {
            if (ready) return;
            ready = true;
            Action[] queued = Pending.ToArray();
            Pending.Clear();
            foreach (Action action in queued) action();
        }

        public static void Log(string eventName, params (string name, object value)[] parameters)
        {
            var list = new List<AnalyticsParam>(parameters?.Length ?? 0);
            if (parameters != null)
                foreach (var p in parameters) list.Add(new AnalyticsParam(p.name, p.value));
            Log(eventName, list);
        }

        public static void Log(string eventName, IReadOnlyList<AnalyticsParam> parameters)
        {
            string name = SanitizeName(eventName);
            if (string.IsNullOrEmpty(name)) return;
            var clean = new List<AnalyticsParam>(parameters?.Count ?? 0);
            if (parameters != null)
                foreach (AnalyticsParam p in parameters)
                {
                    string key = SanitizeName(p.Name);
                    if (!string.IsNullOrEmpty(key)) clean.Add(new AnalyticsParam(key, NormalizeValue(p.Value)));
                }

            Dispatch(() =>
            {
                foreach (IAnalyticsSink sink in Sinks) Safe(sink, s => s.LogEvent(name, clean));
                EventLogged?.Invoke(name, clean);
            });
        }

        public static void LogLevelStart(int level, string mode = null) =>
            Log("level_start", ("level", level), ("mode", mode ?? "default"));

        public static void LogLevelComplete(int level, float seconds, string mode = null) =>
            Log("level_complete", ("level", level), ("duration", Mathf.RoundToInt(seconds)), ("mode", mode ?? "default"));

        public static void LogLevelFail(int level, float seconds, string reason = null, string mode = null) =>
            Log("level_fail", ("level", level), ("duration", Mathf.RoundToInt(seconds)), ("reason", reason ?? "none"), ("mode", mode ?? "default"));

        public static void LogAdRevenue(AdRevenue revenue)
        {
            if (revenue.Value <= 0d) return;
            Dispatch(() =>
            {
                foreach (IAnalyticsSink sink in Sinks) Safe(sink, s => s.LogAdRevenue(revenue));
                TrackRevenueMilestones(revenue);
            });
        }

        public static void SetUserProperty(string name, string value)
        {
            string key = SanitizeName(name);
            if (string.IsNullOrEmpty(key)) return;
            Dispatch(() =>
            {
                foreach (IAnalyticsSink sink in Sinks) Safe(sink, s => s.SetUserProperty(key, value));
            });
        }

        public static void SetUserId(string userId)
        {
            Dispatch(() =>
            {
                foreach (IAnalyticsSink sink in Sinks) Safe(sink, s => s.SetUserId(userId));
            });
            CrashReporter.SetUserId(userId);
        }

        private static void TrackRevenueMilestones(AdRevenue revenue)
        {
            double before = TotalAdRevenue;
            double after = before + revenue.Value;
            SafePrefs.SetDouble(TotalRevenueKey, after);
            GameSdkConfig config = GameSdk.Config;
            if (config == null || config.adRevenueMilestones == null) return;
            foreach (double milestone in config.adRevenueMilestones)
                if (before < milestone && after >= milestone)
                    Log("ad_revenue_milestone", ("value", milestone), ("currency", "USD"));
        }

        private static void Dispatch(Action action)
        {
            MainThread.Run(() =>
            {
                if (ready) action();
                else Pending.Add(action);
            });
        }

        private static void Safe(IAnalyticsSink sink, Action<IAnalyticsSink> call)
        {
            try
            {
                call(sink);
            }
            catch (Exception e)
            {
                GLog.Warning($"Analytics sink {sink.Name} failed: {e.Message}");
            }
        }

        public static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var builder = new StringBuilder(raw.Length);
            foreach (char c in raw.Trim().ToLowerInvariant())
                builder.Append((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' ? c : '_');
            if (builder.Length > 0 && !(builder[0] >= 'a' && builder[0] <= 'z')) builder.Insert(0, 'e');
            if (builder.Length > MaxNameLength) builder.Length = MaxNameLength;
            return builder.ToString();
        }

        private static object NormalizeValue(object value)
        {
            switch (value)
            {
                case null: return "";
                case bool b: return b ? 1L : 0L;
                case byte or sbyte or short or ushort or int or uint or long: return Convert.ToInt64(value, CultureInfo.InvariantCulture);
                case ulong u: return (long)Math.Min(u, long.MaxValue);
                case float or double or decimal: return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                case Enum e: return e.ToString();
                default:
                    string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                    return text.Length > MaxStringValueLength ? text.Substring(0, MaxStringValueLength) : text;
            }
        }
    }

    internal sealed class ConsoleAnalyticsSink : IAnalyticsSink
    {
        public string Name => "Console";

        public void LogEvent(string eventName, IReadOnlyList<AnalyticsParam> parameters)
        {
            var parts = new List<string>(parameters.Count);
            foreach (AnalyticsParam p in parameters) parts.Add(p.ToString());
            GLog.Info($"Event {eventName} {{{string.Join(", ", parts)}}}");
        }

        public void LogAdRevenue(AdRevenue r) =>
            GLog.Info($"Ad revenue {r.Network}/{r.Format} {r.Value.ToString("0.######", CultureInfo.InvariantCulture)} {r.Currency} source={r.AdSource} placement={r.Placement}");

        public void SetUserProperty(string name, string value) => GLog.Verbose($"User property {name}={value}");

        public void SetUserId(string userId) => GLog.Verbose("User id " + userId);
    }
}
