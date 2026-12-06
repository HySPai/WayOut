using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private static readonly (AdFormat Format, string NetworkField, string UnitField)[] AdRows =
        {
            (AdFormat.Banner, nameof(GameSdkConfig.bannerNetwork), "banner"),
            (AdFormat.Interstitial, nameof(GameSdkConfig.interstitialNetwork), "interstitial"),
            (AdFormat.Rewarded, nameof(GameSdkConfig.rewardedNetwork), "rewarded"),
            (AdFormat.AppOpen, nameof(GameSdkConfig.appOpenNetwork), "appOpen"),
        };

        private void DrawAds()
        {
            PageTitle("Ads", "Chọn network cho từng loại quảng cáo và điền ad unit id theo nền tảng.");

            GsdkGui.BeginCard("Chung");
            Field(nameof(GameSdkConfig.adsEnabled), "Bật quảng cáo");
            Field(nameof(GameSdkConfig.useFakeAdsInEditor), "Quảng cáo giả trong Editor");
            Field(nameof(GameSdkConfig.muteAds), "Tắt tiếng quảng cáo");
            Field(nameof(GameSdkConfig.maxVerboseLogging), "MAX verbose log");
            Field(nameof(GameSdkConfig.useGoogleUmpConsent), "Google UMP consent (AdMob)");
            GsdkGui.EndCard();

            using (new EditorGUI.DisabledScope(!config.adsEnabled))
            {
                DrawAdUnitTable();

                if (GsdkGui.BeginFoldoutCard("ads.allunits", "Tất cả ad unit", "Sửa đầy đủ cả bộ MAX và AdMob (kể cả network không đang chọn).", false))
                {
                    Field(nameof(GameSdkConfig.maxAdUnits), "AppLovin MAX");
                    Field(nameof(GameSdkConfig.admobAdUnits), "Google AdMob");
                }
                GsdkGui.EndCard();

                GsdkGui.BeginCard("Banner");
                Field(nameof(GameSdkConfig.showBannerOnStart), "Hiện banner khi khởi động");
                Field(nameof(GameSdkConfig.bannerPosition), "Vị trí");
                Field(nameof(GameSdkConfig.bannerBackground), "Màu nền (MAX)");
                GsdkGui.EndCard();

                GsdkGui.BeginCard("Nhịp quảng cáo", "Giá trị mặc định; key Remote Config bên phải sẽ đè nếu có trên Firebase.");
                PacingField(nameof(GameSdkConfig.interstitialFirstDelay), "Interstitial đầu tiên sau (s)", RemoteKeys.InterstitialFirstDelay);
                PacingField(nameof(GameSdkConfig.interstitialInterval), "Giữa 2 interstitial (s)", RemoteKeys.InterstitialInterval);
                PacingField(nameof(GameSdkConfig.interstitialAfterRewarded), "Sau rewarded (s)", RemoteKeys.InterstitialAfterRewarded);
                GsdkGui.Separator();
                PacingField(nameof(GameSdkConfig.appOpenOnResume), "App Open khi quay lại game", RemoteKeys.AppOpenOnResume);
                PacingField(nameof(GameSdkConfig.appOpenMinBackgroundSeconds), "Ở nền tối thiểu (s)", RemoteKeys.AppOpenMinBackground);
                PacingField(nameof(GameSdkConfig.appOpenCooldown), "Giữa 2 App Open (s)", RemoteKeys.AppOpenCooldown);
                GsdkGui.Separator();
                Field(nameof(GameSdkConfig.pauseAudioDuringAds), "Dừng âm thanh khi chiếu ad");
                Field(nameof(GameSdkConfig.pauseTimeDuringAds), "Time.timeScale = 0 khi chiếu ad");
                Field(nameof(GameSdkConfig.maxLoadRetryDelay), "Retry load tối đa (s)");
                GsdkGui.EndCard();
            }
        }

        private void DrawAdUnitTable()
        {
            GsdkGui.BeginCard("Ad units", "Id hiển thị theo network đang chọn của từng dòng.");

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(18f);
            GUILayout.Label("Loại", GsdkGui.Subtle, GUILayout.Width(92f));
            GUILayout.Label("Network", GsdkGui.Subtle, GUILayout.Width(84f));
            GUILayout.Label("Android", GsdkGui.Subtle, GUILayout.MinWidth(80f));
            GUILayout.Label("iOS", GsdkGui.Subtle, GUILayout.MinWidth(80f));
            EditorGUILayout.EndHorizontal();
            GsdkGui.Separator(4f);

            for (int i = 0; i < AdRows.Length; i++)
            {
                (AdFormat format, string networkField, string unitField) = AdRows[i];
                SerializedProperty networkProp = Prop(networkField);
                var network = (AdNetwork)networkProp.enumValueIndex;
                SerializedProperty unit = network == AdNetwork.Max ? Prop(nameof(GameSdkConfig.maxAdUnits)).FindPropertyRelative(unitField)
                    : network == AdNetwork.Admob ? Prop(nameof(GameSdkConfig.admobAdUnits)).FindPropertyRelative(unitField) : null;

                Rect row = EditorGUILayout.BeginHorizontal(GUILayout.Height(22f));
                GsdkGui.RowBackground(row, i);
                bool androidSet = unit != null && !string.IsNullOrWhiteSpace(unit.FindPropertyRelative("android").stringValue);
                bool iosSet = unit != null && !string.IsNullOrWhiteSpace(unit.FindPropertyRelative("ios").stringValue);
                Color dot = network == AdNetwork.None ? GsdkGui.Gray : androidSet && iosSet ? GsdkGui.Green : androidSet || iosSet ? GsdkGui.Accent : GsdkGui.Orange;
                EditorGUILayout.BeginVertical(GUILayout.Width(14f));
                GUILayout.Space(4f);
                GsdkGui.Dot(dot);
                EditorGUILayout.EndVertical();
                GUILayout.Label(format.ToString(), GUILayout.Width(92f));
                EditorGUILayout.PropertyField(networkProp, GUIContent.none, GUILayout.Width(84f));
                if (unit == null)
                {
                    GUILayout.Label("— không dùng —", GsdkGui.Subtle, GUILayout.MinWidth(160f));
                }
                else
                {
                    EditorGUILayout.PropertyField(unit.FindPropertyRelative("android"), GUIContent.none, GUILayout.MinWidth(80f));
                    EditorGUILayout.PropertyField(unit.FindPropertyRelative("ios"), GUIContent.none, GUILayout.MinWidth(80f));
                }
                EditorGUILayout.EndHorizontal();
            }
            GsdkGui.EndCard();
        }

        private void PacingField(string field, string label, string remoteKey)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(Prop(field), new GUIContent(label));
            GUILayout.Label(remoteKey, GsdkGui.Subtle, GUILayout.Width(190f));
            EditorGUILayout.EndHorizontal();
        }
    }
}
