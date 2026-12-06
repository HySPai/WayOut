using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class RemoteKeys
    {
        public const string AdsEnabled = "gsdk_ads_enabled";
        public const string BannerEnabled = "gsdk_banner_enabled";
        public const string InterstitialFirstDelay = "gsdk_inter_first_delay";
        public const string InterstitialInterval = "gsdk_inter_interval";
        public const string InterstitialAfterRewarded = "gsdk_inter_after_rewarded";
        public const string AppOpenOnResume = "gsdk_appopen_on_resume";
        public const string AppOpenMinBackground = "gsdk_appopen_min_background";
        public const string AppOpenCooldown = "gsdk_appopen_cooldown";
    }

    public static class RemoteConfig
    {
        public const string SourceDefault = "default";
        public const string SourceRemote = "remote";
        public const string SourceEditor = "editor";

        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Sources = new Dictionary<string, string>();
        private static GameSdkConfig config;

        public static event Action Updated;

        public static bool IsFetched { get; private set; }

        public static IReadOnlyDictionary<string, string> All => Values;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Values.Clear();
            Sources.Clear();
            config = null;
            IsFetched = false;
            Updated = null;
        }

        internal static void LoadDefaults(GameSdkConfig sdkConfig)
        {
            config = sdkConfig;
            Values.Clear();
            Sources.Clear();
            if (config.remoteDefaults != null)
                foreach (RemoteDefault entry in config.remoteDefaults)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.key)) continue;
                    Values[entry.key.Trim()] = entry.value ?? "";
                    Sources[entry.key.Trim()] = SourceDefault;
                }
            ApplyEditorOverrides();
        }

        internal static void ApplyRemote(IEnumerable<KeyValuePair<string, string>> remoteValues)
        {
            int count = 0;
            foreach (KeyValuePair<string, string> pair in remoteValues)
            {
                Values[pair.Key] = pair.Value ?? "";
                Sources[pair.Key] = SourceRemote;
                count++;
            }
            ApplyEditorOverrides();
            IsFetched = true;
            GLog.Info($"Remote Config applied ({count} remote value(s)).");
            Updated?.Invoke();
        }

        private static void ApplyEditorOverrides()
        {
#if UNITY_EDITOR
            if (config?.remoteDefaults == null) return;
            foreach (RemoteDefault entry in config.remoteDefaults)
            {
                if (entry == null || !entry.editorOverride || string.IsNullOrWhiteSpace(entry.key)) continue;
                Values[entry.key.Trim()] = entry.editorValue ?? "";
                Sources[entry.key.Trim()] = SourceEditor;
            }
#endif
        }

        public static bool Has(string key) => key != null && Values.ContainsKey(key);

        public static string SourceOf(string key) => key != null && Sources.TryGetValue(key, out string source) ? source : "";

        public static string GetString(string key, string fallback = "") =>
            key != null && Values.TryGetValue(key, out string value) ? value : fallback;

        public static long GetLong(string key, long fallback = 0)
        {
            string value = GetString(key, null);
            if (value == null) return fallback;
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l)) return l;
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? (long)d : fallback;
        }

        public static int GetInt(string key, int fallback = 0) => (int)Math.Clamp(GetLong(key, fallback), int.MinValue, int.MaxValue);

        public static double GetDouble(string key, double fallback = 0d)
        {
            string value = GetString(key, null);
            return value != null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : fallback;
        }

        public static float GetFloat(string key, float fallback = 0f) => (float)GetDouble(key, fallback);

        public static bool GetBool(string key, bool fallback = false)
        {
            string value = GetString(key, null);
            if (value == null) return fallback;
            switch (value.Trim().ToLowerInvariant())
            {
                case "true": case "1": case "yes": case "on": return true;
                case "false": case "0": case "no": case "off": return false;
                default: return fallback;
            }
        }

        public static T GetJson<T>(string key, T fallback = default)
        {
            string value = GetString(key, null);
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            try
            {
                return JsonUtility.FromJson<T>(value);
            }
            catch (Exception e)
            {
                GLog.Warning($"Remote Config '{key}' is not valid JSON for {typeof(T).Name}: {e.Message}");
                return fallback;
            }
        }
    }
}
