using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private void DrawOverview()
        {
            PageTitle("Overview", "Tình trạng SDK trong project này.");

            int enabledModules = GameSdkModules.All.Count(GameSdkModules.IsEnabled);
            int adFormats = Values<AdFormat>().Count(f => config.NetworkFor(f) != AdNetwork.None);
            EditorGUILayout.BeginHorizontal();
            GsdkGui.Tile("Version", DisplayVersion(), GsdkGui.Accent);
            GUILayout.Space(8f);
            GsdkGui.Tile("Modules bật", $"{enabledModules}/{GameSdkModules.All.Length}", enabledModules > 0 ? GsdkGui.Green : GsdkGui.Gray);
            GUILayout.Space(8f);
            GsdkGui.Tile("Loại quảng cáo", config.adsEnabled ? adFormats.ToString() : "Tắt", config.adsEnabled ? GsdkGui.Orange : GsdkGui.Gray);
            GUILayout.Space(8f);
            GsdkGui.Tile("Remote keys", config.remoteDefaults.Count.ToString(), GsdkGui.Purple);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(10f);

            DrawHealth();
            if (Application.isPlaying) DrawLiveStatus();
            DrawEnvironment();
        }

        private void DrawHealth()
        {
            GsdkGui.BeginCard();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Kiểm tra cấu hình", GsdkGui.CardTitle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Quét lại", EditorStyles.miniButton, GUILayout.Width(64f)))
            {
                GameSdkModules.ClearCache();
                GameSdkHealth.Refresh();
            }
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4f);

            List<HealthItem> items = GameSdkHealth.Items;
            for (int i = 0; i < items.Count; i++)
            {
                HealthItem item = items[i];
                Rect row = EditorGUILayout.BeginHorizontal(GUILayout.MinHeight(24f));
                GsdkGui.RowBackground(row, i);
                GUILayout.Space(4f);
                EditorGUILayout.BeginVertical(GUILayout.Width(14f));
                GUILayout.Space(5f);
                GsdkGui.Dot(GsdkGui.LevelColor(item.Level));
                EditorGUILayout.EndVertical();
                GUILayout.Label(item.Message, GsdkGui.Wrap);
                if (item.Action != null && !string.IsNullOrEmpty(item.ActionLabel))
                {
                    EditorGUILayout.BeginVertical(GUILayout.Width(110f));
                    GUILayout.Space(3f);
                    if (GUILayout.Button(item.ActionLabel + " →", EditorStyles.miniButton)) item.Action();
                    EditorGUILayout.EndVertical();
                }
                GUILayout.Space(4f);
                EditorGUILayout.EndHorizontal();
            }
            GsdkGui.EndCard();
        }

        private void DrawLiveStatus()
        {
            GsdkGui.BeginCard("Đang chạy", "Trạng thái runtime trong Play Mode.");
            EditorGUILayout.BeginHorizontal();
            GsdkGui.PillLabel(GameSdk.IsReady ? "SDK READY" : "SDK INIT...", GameSdk.IsReady ? GsdkGui.Green : GsdkGui.Orange);
            GUILayout.Space(4f);
            GsdkGui.PillLabel(Ads.IsInitialized ? "ADS READY" : "ADS INIT...", Ads.IsInitialized ? GsdkGui.Green : GsdkGui.Gray);
            GUILayout.Space(4f);
            GsdkGui.PillLabel(RemoteConfig.IsFetched ? "REMOTE FETCHED" : "REMOTE DEFAULTS", RemoteConfig.IsFetched ? GsdkGui.Green : GsdkGui.Gray);
            if (Ads.RemoveAds)
            {
                GUILayout.Space(4f);
                GsdkGui.PillLabel("REMOVE ADS", GsdkGui.Purple);
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6f);

            foreach (AdFormat format in Values<AdFormat>())
            {
                IAdsProvider provider = Ads.ProviderFor(format);
                EditorGUILayout.BeginHorizontal();
                GsdkGui.Dot(provider == null ? GsdkGui.Gray : Ads.IsReady(format) ? GsdkGui.Green : GsdkGui.Orange);
                GUILayout.Label(format.ToString(), GUILayout.Width(100f));
                GUILayout.Label(provider == null ? "—" : provider.Network == AdNetwork.None ? "Fake (Editor)" : provider.Network.ToString(), GsdkGui.Subtle);
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.Label($"Interstitial kế tiếp sau: {Ads.SecondsUntilInterstitial:0}s", GsdkGui.Subtle);

            GUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GsdkGui.PrimaryButton("Interstitial")) Ads.ShowInterstitial("manager");
            if (GsdkGui.PrimaryButton("Rewarded")) Ads.ShowRewarded("manager", ok => GLog.Info("Manager rewarded: " + ok));
            if (GUILayout.Button("App Open")) Ads.TryShowAppOpen("manager");
            if (GUILayout.Button(Ads.IsBannerVisible ? "Ẩn banner" : "Hiện banner"))
            {
                if (Ads.IsBannerVisible) Ads.HideBanner();
                else Ads.ShowBanner();
            }
            if (GUILayout.Button("Debug panel")) DebugPanel.Toggle();
            EditorGUILayout.EndHorizontal();
            GsdkGui.EndCard();
        }

        private void DrawEnvironment()
        {
            GsdkGui.BeginCard("Environment", "Gửi kèm khi báo lỗi.");
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            NamedBuildTarget named = NamedBuildTarget.FromBuildTargetGroup(group);
            List<string> defines = GameSdkModules.GetDefines(named).Where(d => d.StartsWith("GSDK_")).ToList();
            string install = GameSdkVersion.IsPackageInstalled ? "UPM package → " + GameSdkVersion.InstallFolder : "Source trong " + GameSdkVersion.InstallFolder;
            GsdkGui.KeyValue("Unity", Application.unityVersion);
            GsdkGui.KeyValue("Build target", EditorUserBuildSettings.activeBuildTarget.ToString());
            GsdkGui.KeyValue("Scripting backend", PlayerSettings.GetScriptingBackend(named).ToString());
            GsdkGui.KeyValue("Bundle id", PlayerSettings.applicationIdentifier);
            GsdkGui.KeyValue("Cài đặt", install);
            GsdkGui.KeyValue("Defines", defines.Count == 0 ? "(chưa bật module nào)" : string.Join(", ", defines));
            GUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GsdkGui.CopyButton(
                $"YuHy Game SDK {DisplayVersion()}\nUnity {Application.unityVersion}\nTarget {EditorUserBuildSettings.activeBuildTarget} ({PlayerSettings.GetScriptingBackend(named)})\n{install}\nDefines: {string.Join(", ", defines)}",
                "Copy");
            EditorGUILayout.EndHorizontal();
            GsdkGui.EndCard();
        }
    }
}
