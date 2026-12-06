using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace YuHy.GameSdk.Editor
{
    internal enum HealthLevel { Ok, Info, Warning, Error }

    internal sealed class HealthItem
    {
        public HealthLevel Level;
        public string Message;
        public string ActionLabel;
        public Action Action;
    }

    internal static class GameSdkHealth
    {
        private static List<HealthItem> cached = new List<HealthItem>();
        private static double nextRefresh;

        public static List<HealthItem> Items
        {
            get
            {
                if (EditorApplication.timeSinceStartup >= nextRefresh) Refresh();
                return cached;
            }
        }

        public static int ProblemCount => Items.Count(i => i.Level >= HealthLevel.Warning);

        public static void Invalidate() => nextRefresh = 0;

        public static void Refresh()
        {
            nextRefresh = EditorApplication.timeSinceStartup + 3.0;
            var items = new List<HealthItem>();
            GameSdkConfig config = GameSdkConfigUtility.GetOrCreate();

            CheckModules(items);
            if (config.adsEnabled) CheckAds(config, items);
            else items.Add(Info("Ads đang tắt trong config (Ads > Ads Enabled).", "Ads", () => GameSdkWindow.Open(GameSdkWindow.Tab.Ads)));

            if (config.showPrivacyPopup && string.IsNullOrWhiteSpace(config.privacyPolicyUrl))
                items.Add(Warn("Popup Privacy đang bật nhưng chưa có Privacy Policy URL.", "Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.Config)));

            bool firebase = Enabled("GSDK_FIREBASE_ANALYTICS") || Enabled("GSDK_FIREBASE_REMOTE_CONFIG") || Enabled("GSDK_FIREBASE_CRASHLYTICS");
            if (firebase)
            {
                if (!FileInAssets("google-services.json"))
                    items.Add(Warn("Firebase đã bật nhưng chưa thấy google-services.json trong Assets (Android).", "Firebase Console", () => UnityEngine.Application.OpenURL("https://console.firebase.google.com/")));
                if (!FileInAssets("GoogleService-Info.plist"))
                    items.Add(Info("Chưa có GoogleService-Info.plist (chỉ cần khi build iOS)."));
            }

            if (Enabled("GSDK_ADJUST"))
            {
                if (!config.adjustAppToken.IsSet && string.IsNullOrWhiteSpace(config.adjustAppToken.android) && string.IsNullOrWhiteSpace(config.adjustAppToken.ios))
                    items.Add(Warn("Adjust đã bật nhưng App Token còn trống.", "Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.Config)));
                else if (config.adjustSandbox)
                    items.Add(Info("Adjust đang ở chế độ Sandbox. Nhớ tắt khi build phát hành.", "Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.Config)));
            }

            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS && string.IsNullOrWhiteSpace(config.iosAppStoreId))
                items.Add(Info("Build target iOS: điền iOS App Store Id để nút Rate mở đúng trang app.", "Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.Config)));

            if (config.debugPanel == DebugPanelMode.Always)
                items.Add(Warn("Debug panel đang bật cho cả bản release (Debug Panel = Always).", "Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.Config)));

            var duplicates = config.remoteDefaults.Where(d => d != null && !string.IsNullOrWhiteSpace(d.key))
                .GroupBy(d => d.key.Trim()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicates.Count > 0)
                items.Add(Error("Remote Config bị trùng key: " + string.Join(", ", duplicates), "Remote Config", () => GameSdkWindow.Open(GameSdkWindow.Tab.RemoteConfig)));

            if (GameSdkVersion.HasUpdate)
                items.Add(Info($"Có version mới {GameSdkVersion.Latest.Tag}.", "Update", () => GameSdkWindow.Open(GameSdkWindow.Tab.Update)));

            if (items.All(i => i.Level < HealthLevel.Warning))
                items.Insert(0, new HealthItem { Level = HealthLevel.Ok, Message = "Không phát hiện vấn đề cấu hình nào." });

            cached = items.OrderByDescending(i => i.Level).ToList();
        }

        private static void CheckModules(List<HealthItem> items)
        {
            foreach (SdkModule module in GameSdkModules.All)
                if (Enabled(module.Define) && !GameSdkModules.IsSdkPresent(module))
                    items.Add(Error($"{module.Title} đang bật nhưng SDK không có trong project.", "Modules", () => GameSdkWindow.Open(GameSdkWindow.Tab.Modules)));
        }

        private static void CheckAds(GameSdkConfig config, List<HealthItem> items)
        {
            foreach (AdFormat format in (AdFormat[])Enum.GetValues(typeof(AdFormat)))
            {
                AdNetwork network = config.NetworkFor(format);
                if (network == AdNetwork.None) continue;

                string define = network == AdNetwork.Max ? "GSDK_MAX" : "GSDK_ADMOB";
                if (!Enabled(define))
                {
                    items.Add(Warn($"{format} dùng {network} nhưng module {define} chưa bật.", "Modules", () => GameSdkWindow.Open(GameSdkWindow.Tab.Modules)));
                    continue;
                }

                AdUnitSet units = network == AdNetwork.Max ? config.maxAdUnits : config.admobAdUnits;
                PlatformString id = UnitOf(units, format);
                var missing = new List<string>();
                if (string.IsNullOrWhiteSpace(id.android)) missing.Add("Android");
                if (string.IsNullOrWhiteSpace(id.ios)) missing.Add("iOS");
                if (missing.Count == 2)
                    items.Add(Warn($"{format} ({network}) chưa có ad unit id.", "Ads", () => GameSdkWindow.Open(GameSdkWindow.Tab.Ads)));
                else if (missing.Count == 1)
                    items.Add(Info($"{format} ({network}) chưa có ad unit id cho {missing[0]}.", "Ads", () => GameSdkWindow.Open(GameSdkWindow.Tab.Ads)));
            }

            if (config.useFakeAdsInEditor)
                items.Add(Info("Editor đang dùng quảng cáo giả (Use Fake Ads In Editor)."));
        }

        public static PlatformString UnitOf(AdUnitSet units, AdFormat format)
        {
            switch (format)
            {
                case AdFormat.Banner: return units.banner;
                case AdFormat.Interstitial: return units.interstitial;
                case AdFormat.Rewarded: return units.rewarded;
                default: return units.appOpen;
            }
        }

        private static bool Enabled(string define) => GameSdkModules.All.Any(m => m.Define == define && GameSdkModules.IsEnabled(m));

        private static bool FileInAssets(string fileName)
        {
            try
            {
                return Directory.EnumerateFiles("Assets", fileName, SearchOption.AllDirectories).Any();
            }
            catch
            {
                return false;
            }
        }

        private static HealthItem Info(string message, string label = null, Action action = null) =>
            new HealthItem { Level = HealthLevel.Info, Message = message, ActionLabel = label, Action = action };

        private static HealthItem Warn(string message, string label = null, Action action = null) =>
            new HealthItem { Level = HealthLevel.Warning, Message = message, ActionLabel = label, Action = action };

        private static HealthItem Error(string message, string label = null, Action action = null) =>
            new HealthItem { Level = HealthLevel.Error, Message = message, ActionLabel = label, Action = action };
    }
}
