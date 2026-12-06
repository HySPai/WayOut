using System.IO;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private static readonly (string Title, string Note, string Code)[] Snippets =
        {
            ("Khởi tạo", "SDK tự khởi tạo trước scene đầu tiên. Chờ khi cần chắc chắn đã sẵn sàng.",
                "using YuHy.GameSdk;\n\nawait GameSdk.WaitUntilReadyAsync();\nGameSdk.Ready += OnSdkReady;"),
            ("Quảng cáo", "Interstitial tự tôn trọng nhịp (pacing) và Remove Ads; callback luôn được gọi.",
                "Ads.ShowInterstitial(\"level_end\", () => LoadNextLevel());\nAds.ShowRewarded(\"double_coin\", ok => { if (ok) AddCoin(200); });\nAds.ShowBanner();\nAds.HideBanner();\nAds.RemoveAds = true;"),
            ("Analytics", "Tên event/param tự chuẩn hoá theo luật Firebase; event trùng tên trong Adjust Events gửi luôn sang Adjust.",
                "Analytics.Log(\"shop_buy\", (\"item\", \"sword_01\"), (\"price\", 500));\nAnalytics.LogLevelStart(level);\nAnalytics.LogLevelComplete(level, seconds);\nAnalytics.SetUserProperty(\"vip\", \"1\");"),
            ("Remote Config", "Đọc giá trị kèm fallback; nghe Updated để áp dụng khi Firebase trả về.",
                "int bossHp = RemoteConfig.GetInt(\"boss_hp\", 1000);\nvar waves = RemoteConfig.GetJson<WaveTable>(\"waves\");\nRemoteConfig.Updated += ApplyBalance;"),
            ("Tiện ích", "Popup, lưu trữ chống sửa, log và crash.",
                "Rate.TryAsk();\nPrivacy.OpenPrivacyPolicy();\nSafePrefs.SetInt(\"coin\", coin);\nGLog.Info(\"hello\");\nCrashReporter.RecordException(e);\nSdkPopup.Show(\"Title\", \"Message\", new SdkPopupButton(\"OK\", null, true));"),
        };

        private static readonly (string Label, string Url)[] Links =
        {
            ("AppLovin MAX", "https://developers.applovin.com/en/max/unity/overview/integration"),
            ("AdMob", "https://developers.google.com/admob/unity/quick-start"),
            ("Firebase", "https://firebase.google.com/docs/unity/setup"),
            ("Adjust", "https://dev.adjust.com/en/sdk/unity"),
        };

        private void DrawDocs()
        {
            PageTitle("Docs", "Debug panel: F9 trong Editor, chạm 5 lần góc trên-trái trên máy thật.");

            foreach ((string title, string note, string code) in Snippets)
            {
                GsdkGui.BeginCard();
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(title, GsdkGui.CardTitle);
                GUILayout.FlexibleSpace();
                GsdkGui.CopyButton(code);
                EditorGUILayout.EndHorizontal();
                GUILayout.Label(note, GsdkGui.Subtle);
                GUILayout.Space(4f);
                float height = GsdkGui.Code.CalcHeight(new GUIContent(code), 400f);
                EditorGUILayout.SelectableLabel(code, GsdkGui.Code, GUILayout.Height(height));
                GsdkGui.EndCard();
            }

            GsdkGui.BeginCard("Liên kết");
            EditorGUILayout.BeginHorizontal();
            string readme = GameSdkVersion.IsPackageInstalled ? Path.Combine(GameSdkVersion.Package.resolvedPath, "README.md") : null;
            using (new EditorGUI.DisabledScope(readme == null || !File.Exists(readme)))
                if (GUILayout.Button("README")) EditorUtility.OpenWithDefaultApp(readme);
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(GameSdkVersion.RepoUrl)))
                if (GUILayout.Button("Repo")) OpenRepo();
            foreach ((string label, string url) in Links)
                if (GUILayout.Button(label)) Application.OpenURL(url);
            EditorGUILayout.EndHorizontal();
            GsdkGui.EndCard();
        }
    }
}
