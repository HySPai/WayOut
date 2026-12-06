using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace YuHy.GameSdk.Editor
{
    internal sealed class SdkModule
    {
        public string Title;
        public string Define;
        public string TypeName;
        public string InstallUrl;
        public string Note;
    }

    internal static class GameSdkModules
    {
        public static readonly SdkModule[] All =
        {
            new SdkModule
            {
                Title = "AppLovin MAX", Define = "GSDK_MAX", TypeName = "MaxSdk",
                InstallUrl = "https://developers.applovin.com/en/max/unity/overview/integration",
                Note = "Mediation chính. Ad unit id điền ở tab Config > Max Ad Units. SDK key đặt trong AppLovin > Integration Manager.",
            },
            new SdkModule
            {
                Title = "Google AdMob", Define = "GSDK_ADMOB", TypeName = "GoogleMobileAds.Api.MobileAds",
                InstallUrl = "https://developers.google.com/admob/unity/quick-start",
                Note = "Gọi AdMob trực tiếp (thường dùng cho App Open / banner). App ID đặt trong Assets > Google Mobile Ads > Settings.",
            },
            new SdkModule
            {
                Title = "Firebase Analytics", Define = "GSDK_FIREBASE_ANALYTICS", TypeName = "Firebase.Analytics.FirebaseAnalytics",
                InstallUrl = "https://firebase.google.com/download/unity",
                Note = "Cần google-services.json / GoogleService-Info.plist trong Assets.",
            },
            new SdkModule
            {
                Title = "Firebase Remote Config", Define = "GSDK_FIREBASE_REMOTE_CONFIG", TypeName = "Firebase.RemoteConfig.FirebaseRemoteConfig",
                InstallUrl = "https://firebase.google.com/download/unity",
                Note = "Thay cho server config riêng. Giá trị mặc định khai báo ở tab Remote Config.",
            },
            new SdkModule
            {
                Title = "Firebase Crashlytics", Define = "GSDK_FIREBASE_CRASHLYTICS", TypeName = "Firebase.Crashlytics.Crashlytics",
                InstallUrl = "https://firebase.google.com/download/unity",
                Note = "Báo crash + log cảnh báo/lỗi của GLog thành breadcrumb.",
            },
            new SdkModule
            {
                Title = "Adjust", Define = "GSDK_ADJUST", TypeName = "AdjustSdk.Adjust",
                InstallUrl = "https://github.com/adjust/unity_sdk/releases",
                Note = "Attribution + ad revenue. App token và event token điền ở tab Config > Adjust (dùng Adjust SDK v5).",
            },
        };

        public static readonly NamedBuildTarget[] Targets =
        {
            NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone,
        };

        private static readonly Dictionary<string, bool> PresenceCache = new Dictionary<string, bool>();

        public static void ClearCache() => PresenceCache.Clear();

        public static bool IsSdkPresent(SdkModule module)
        {
            if (PresenceCache.TryGetValue(module.TypeName, out bool cached)) return cached;
            bool found = false;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    if (assembly.GetType(module.TypeName, false) == null) continue;
                    found = true;
                    break;
                }
                catch
                {
                }
            }
            PresenceCache[module.TypeName] = found;
            return found;
        }

        public static string[] GetDefines(NamedBuildTarget target) =>
            PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToArray();

        public static bool IsEnabled(SdkModule module) =>
            GetDefines(NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget)))
                .Contains(module.Define);

        public static void Apply(IDictionary<string, bool> wanted)
        {
            bool changed = false;
            foreach (NamedBuildTarget target in Targets)
            {
                var defines = GetDefines(target).ToList();
                bool targetChanged = false;
                foreach (KeyValuePair<string, bool> pair in wanted)
                {
                    bool has = defines.Contains(pair.Key);
                    if (pair.Value && !has) { defines.Add(pair.Key); targetChanged = true; }
                    if (!pair.Value && has) { defines.Remove(pair.Key); targetChanged = true; }
                }
                if (!targetChanged) continue;
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
                changed = true;
            }
            if (changed) AssetDatabase.SaveAssets();
        }
    }
}
