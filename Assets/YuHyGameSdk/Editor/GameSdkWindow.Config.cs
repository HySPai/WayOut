using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private static readonly (string Key, string Title, string Subtitle, string[] Fields)[] ConfigGroups =
        {
            ("general", "Chung", "Khởi tạo, log và debug panel.", new[]
            {
                nameof(GameSdkConfig.autoInitialize), nameof(GameSdkConfig.gameName), nameof(GameSdkConfig.logLevel), nameof(GameSdkConfig.debugPanel),
            }),
            ("privacy", "Privacy & Store", "Popup đồng ý lần đầu mở game, link chính sách, trang đánh giá.", new[]
            {
                nameof(GameSdkConfig.showPrivacyPopup), nameof(GameSdkConfig.privacyPolicyUrl), nameof(GameSdkConfig.termsOfServiceUrl),
                nameof(GameSdkConfig.iosAppStoreId), nameof(GameSdkConfig.rateMinSessions), nameof(GameSdkConfig.rateMaxPrompts),
            }),
            ("internet", "Internet", "Chặn chơi khi mất mạng.", new[]
            {
                nameof(GameSdkConfig.requireInternet), nameof(GameSdkConfig.internetCheckInterval),
            }),
            ("analytics", "Analytics", "Firebase Analytics và mốc doanh thu quảng cáo.", new[]
            {
                nameof(GameSdkConfig.logEventsToConsole), nameof(GameSdkConfig.firebaseLogAdmobRevenue), nameof(GameSdkConfig.adRevenueMilestones),
            }),
            ("adjust", "Adjust", "App token theo nền tảng; event token map theo tên event của Analytics.Log.", new[]
            {
                nameof(GameSdkConfig.adjustAppToken), nameof(GameSdkConfig.adjustSandbox), nameof(GameSdkConfig.adjustEvents),
            }),
            ("crash", "Crashlytics", null, new[]
            {
                nameof(GameSdkConfig.crashlyticsUncaughtAsFatal),
            }),
            ("theme", "UI Theme", "Màu và font cho popup của SDK.", new[]
            {
                nameof(GameSdkConfig.uiPrimaryColor), nameof(GameSdkConfig.uiSecondaryColor), nameof(GameSdkConfig.uiPanelColor),
                nameof(GameSdkConfig.uiTextColor), nameof(GameSdkConfig.uiFont), nameof(GameSdkConfig.uiAnimate),
            }),
            ("texts", "Texts", "Chữ hiển thị trên popup (đổi sang tiếng Việt nếu muốn).", new[]
            {
                nameof(GameSdkConfig.privacyTitle), nameof(GameSdkConfig.privacyMessage), nameof(GameSdkConfig.privacyPolicyButton), nameof(GameSdkConfig.privacyAcceptButton),
                nameof(GameSdkConfig.rateTitle), nameof(GameSdkConfig.rateMessage), nameof(GameSdkConfig.rateYesButton), nameof(GameSdkConfig.rateLaterButton),
                nameof(GameSdkConfig.noInternetTitle), nameof(GameSdkConfig.noInternetMessage), nameof(GameSdkConfig.noInternetRetryButton),
            }),
        };

        private string configSearch = "";

        private void DrawConfig()
        {
            PageTitle("Config", AssetDatabase.GetAssetPath(config));
            configSearch = GsdkGui.SearchField(configSearch);
            GUILayout.Space(8f);

            bool searching = !string.IsNullOrWhiteSpace(configSearch);
            bool any = false;
            foreach ((string key, string title, string subtitle, string[] fields) in ConfigGroups)
            {
                string[] visible = fields.Where(f => FieldMatches(f, title)).ToArray();
                if (visible.Length == 0) continue;
                any = true;

                bool open = searching ? DrawSearchCard(title) : GsdkGui.BeginFoldoutCard("config." + key, title, subtitle);
                if (open)
                {
                    foreach (string field in visible) Field(field);
                    if (key == "theme" && !searching) DrawThemePreview();
                }
                GsdkGui.EndCard();
            }

            if (!any) GUILayout.Label($"Không có mục nào khớp \"{configSearch}\".", GsdkGui.Centered, GUILayout.Height(60f));
        }

        private static bool DrawSearchCard(string title)
        {
            GsdkGui.BeginCard(title);
            return true;
        }

        private bool FieldMatches(string field, string groupTitle)
        {
            if (string.IsNullOrWhiteSpace(configSearch)) return true;
            SerializedProperty property = Prop(field);
            return property != null && GsdkGui.Matches(configSearch, property.displayName, field, groupTitle);
        }

        private void DrawThemePreview()
        {
            GUILayout.Space(8f);
            GUILayout.Label("Xem trước", GsdkGui.Subtle);
            Rect area = GUILayoutUtility.GetRect(10f, 150f, GUILayout.ExpandWidth(true));
            GsdkGui.RoundRect(area, new Color(0f, 0f, 0f, 0.35f), 6f);

            float width = Mathf.Min(300f, area.width - 40f);
            var panel = new Rect(area.center.x - width * 0.5f, area.y + 14f, width, area.height - 28f);
            GsdkGui.RoundRect(new Rect(panel.x, panel.y + 4f, panel.width, panel.height), new Color(0f, 0f, 0f, 0.35f), 10f);
            GsdkGui.RoundRect(panel, config.uiPanelColor, 10f);

            var titleStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 13, normal = { textColor = config.uiTextColor } };
            var bodyStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 10, normal = { textColor = config.uiTextColor * new Color(1f, 1f, 1f, 0.8f) } };
            if (config.uiFont != null)
            {
                titleStyle.font = config.uiFont;
                bodyStyle.font = config.uiFont;
            }
            GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 20f), config.rateTitle, titleStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 32f, panel.width - 28f, 44f), config.rateMessage, bodyStyle);

            float buttonWidth = (panel.width - 42f) * 0.5f;
            var later = new Rect(panel.x + 14f, panel.yMax - 40f, buttonWidth, 26f);
            var yes = new Rect(later.xMax + 14f, later.y, buttonWidth, 26f);
            var buttonStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = config.uiTextColor } };
            GsdkGui.RoundRect(later, config.uiSecondaryColor, 7f);
            GsdkGui.RoundRect(yes, config.uiPrimaryColor, 7f);
            GUI.Label(later, config.rateLaterButton, buttonStyle);
            GUI.Label(yes, config.rateYesButton, buttonStyle);
        }
    }
}
