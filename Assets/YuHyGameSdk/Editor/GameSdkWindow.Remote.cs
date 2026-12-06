using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private static readonly string[] BoolOptions = { "true", "false" };
        private string remoteSearch = "";

        private void DrawRemoteConfig()
        {
            PageTitle("Remote Config", "Giá trị mặc định dùng khi chưa fetch được Firebase. Editor override chỉ có hiệu lực khi chạy trong Editor.");

            SerializedProperty list = Prop(nameof(GameSdkConfig.remoteDefaults));

            EditorGUILayout.BeginHorizontal();
            remoteSearch = GsdkGui.SearchField(remoteSearch, GUILayout.MinWidth(160f));
            GUILayout.Space(8f);
            if (GsdkGui.PrimaryButton("+ Thêm key", GUILayout.Width(90f))) AddRemoteKey(list, "new_key", RemoteValueType.String, "");
            if (GUILayout.Button("+ Key ads (gsdk_*)", GUILayout.Width(130f))) AddAdsKeys(list);
            if (GUILayout.Button("Export JSON...", GUILayout.Width(100f))) ExportTemplate();
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(8f);

            DrawRemoteTable(list);

            GsdkGui.BeginCard("Fetch");
            Field(nameof(GameSdkConfig.remoteFetchIntervalMinutes), "Fetch interval (phút)");
            Field(nameof(GameSdkConfig.remoteFetchTimeoutSeconds), "Timeout (giây)");
            Field(nameof(GameSdkConfig.remoteRealtimeUpdates), "Realtime updates");
            GUILayout.Label("Development build luôn fetch ngay (interval = 0). Export JSON rồi vào Firebase Console > Remote Config > ⋮ > Publish from a file để đẩy giá trị mặc định lên.", GsdkGui.Subtle);
            GsdkGui.EndCard();

            if (Application.isPlaying) DrawRemoteLive();
        }

        private void DrawRemoteTable(SerializedProperty list)
        {
            GsdkGui.BeginCard();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(18f);
            GUILayout.Label("Key", GsdkGui.Subtle, GUILayout.MinWidth(110f));
            GUILayout.Label("Kiểu", GsdkGui.Subtle, GUILayout.Width(70f));
            GUILayout.Label("Mặc định", GsdkGui.Subtle, GUILayout.MinWidth(90f));
            GUILayout.Label("Override", GsdkGui.Subtle, GUILayout.Width(52f));
            GUILayout.Label("Giá trị Editor", GsdkGui.Subtle, GUILayout.MinWidth(90f));
            GUILayout.Space(26f);
            EditorGUILayout.EndHorizontal();
            GsdkGui.Separator(4f);

            if (list.arraySize == 0)
            {
                GUILayout.Label("Chưa có key nào. Bấm \"+ Thêm key\".", GsdkGui.Centered, GUILayout.Height(40f));
                GsdkGui.EndCard();
                return;
            }

            Dictionary<string, int> keyCounts = new Dictionary<string, int>();
            for (int i = 0; i < list.arraySize; i++)
            {
                string key = list.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(RemoteDefault.key)).stringValue?.Trim() ?? "";
                keyCounts[key] = keyCounts.TryGetValue(key, out int count) ? count + 1 : 1;
            }

            int shown = 0;
            int deleteIndex = -1;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                SerializedProperty key = entry.FindPropertyRelative(nameof(RemoteDefault.key));
                SerializedProperty type = entry.FindPropertyRelative(nameof(RemoteDefault.type));
                SerializedProperty value = entry.FindPropertyRelative(nameof(RemoteDefault.value));
                SerializedProperty overrideOn = entry.FindPropertyRelative(nameof(RemoteDefault.editorOverride));
                SerializedProperty overrideValue = entry.FindPropertyRelative(nameof(RemoteDefault.editorValue));
                if (!GsdkGui.Matches(remoteSearch, key.stringValue, value.stringValue)) continue;

                var valueType = (RemoteValueType)type.enumValueIndex;
                string problem = Validate(key.stringValue, valueType, value.stringValue, keyCounts);
                if (problem == null && overrideOn.boolValue) problem = Validate(key.stringValue, valueType, overrideValue.stringValue, keyCounts);

                Rect row = EditorGUILayout.BeginHorizontal(GUILayout.MinHeight(22f));
                GsdkGui.RowBackground(row, shown++);
                Rect dotRect = GUILayoutUtility.GetRect(14f, 20f, GUILayout.Width(14f));
                GsdkGui.DotAt(new Rect(dotRect.x + 2f, dotRect.y + 6f, 9f, 9f), problem == null ? (overrideOn.boolValue ? GsdkGui.Purple : GsdkGui.Green) : GsdkGui.Orange);
                if (problem != null) GUI.Label(dotRect, new GUIContent("", problem));
                GUILayout.Space(4f);

                key.stringValue = EditorGUILayout.TextField(key.stringValue, GUILayout.MinWidth(110f));
                EditorGUILayout.PropertyField(type, GUIContent.none, GUILayout.Width(70f));
                ValueField(value, valueType, true);
                overrideOn.boolValue = EditorGUILayout.Toggle(overrideOn.boolValue, GUILayout.Width(52f));
                ValueField(overrideValue, valueType, overrideOn.boolValue);
                if (GUILayout.Button("✕", EditorStyles.miniButton, GUILayout.Width(22f))) deleteIndex = i;
                EditorGUILayout.EndHorizontal();

                if (problem != null)
                {
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(20f);
                    GUILayout.Label(problem, new GUIStyle(GsdkGui.Subtle) { normal = { textColor = GsdkGui.Orange } });
                    EditorGUILayout.EndHorizontal();
                }
            }

            if (shown == 0) GUILayout.Label($"Không có key nào khớp \"{remoteSearch}\".", GsdkGui.Centered, GUILayout.Height(36f));
            if (deleteIndex >= 0)
            {
                list.DeleteArrayElementAtIndex(deleteIndex);
                GUI.FocusControl(null);
            }
            GsdkGui.EndCard();
        }

        private static void ValueField(SerializedProperty property, RemoteValueType type, bool enabled)
        {
            using (new EditorGUI.DisabledScope(!enabled))
            {
                if (type == RemoteValueType.Bool)
                {
                    string current = (property.stringValue ?? "").Trim().ToLowerInvariant();
                    int index = current == "false" || current == "0" ? 1 : 0;
                    int selected = EditorGUILayout.Popup(index, BoolOptions, GUILayout.MinWidth(90f));
                    if (enabled && (selected != index || (current != "true" && current != "false"))) property.stringValue = BoolOptions[selected];
                }
                else
                {
                    property.stringValue = EditorGUILayout.TextField(property.stringValue, GUILayout.MinWidth(90f));
                }
            }
        }

        private static string Validate(string key, RemoteValueType type, string value, Dictionary<string, int> keyCounts)
        {
            string trimmed = key?.Trim() ?? "";
            if (trimmed.Length == 0) return "Key đang trống.";
            if (keyCounts.TryGetValue(trimmed, out int count) && count > 1) return "Key bị trùng.";
            value ??= "";
            switch (type)
            {
                case RemoteValueType.Number:
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) return "Không phải số (dùng dấu chấm cho số thập phân).";
                    break;
                case RemoteValueType.Json:
                    string json = value.Trim();
                    if (!(json.StartsWith("{") && json.EndsWith("}")) && !(json.StartsWith("[") && json.EndsWith("]"))) return "JSON phải bắt đầu bằng { hoặc [.";
                    break;
            }
            return null;
        }

        private static void AddRemoteKey(SerializedProperty list, string key, RemoteValueType type, string value)
        {
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            SerializedProperty entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative(nameof(RemoteDefault.key)).stringValue = key;
            entry.FindPropertyRelative(nameof(RemoteDefault.type)).enumValueIndex = (int)type;
            entry.FindPropertyRelative(nameof(RemoteDefault.value)).stringValue = value;
            entry.FindPropertyRelative(nameof(RemoteDefault.editorOverride)).boolValue = false;
            entry.FindPropertyRelative(nameof(RemoteDefault.editorValue)).stringValue = "";
        }

        private void AddAdsKeys(SerializedProperty list)
        {
            var existing = new HashSet<string>(config.remoteDefaults.Where(d => d != null).Select(d => d.key?.Trim()));
            var keys = new (string Key, RemoteValueType Type, string Value)[]
            {
                (RemoteKeys.AdsEnabled, RemoteValueType.Bool, "true"),
                (RemoteKeys.BannerEnabled, RemoteValueType.Bool, "true"),
                (RemoteKeys.InterstitialFirstDelay, RemoteValueType.Number, Number(config.interstitialFirstDelay)),
                (RemoteKeys.InterstitialInterval, RemoteValueType.Number, Number(config.interstitialInterval)),
                (RemoteKeys.InterstitialAfterRewarded, RemoteValueType.Number, Number(config.interstitialAfterRewarded)),
                (RemoteKeys.AppOpenOnResume, RemoteValueType.Bool, config.appOpenOnResume ? "true" : "false"),
                (RemoteKeys.AppOpenMinBackground, RemoteValueType.Number, Number(config.appOpenMinBackgroundSeconds)),
                (RemoteKeys.AppOpenCooldown, RemoteValueType.Number, Number(config.appOpenCooldown)),
            };
            int added = 0;
            foreach ((string key, RemoteValueType type, string value) in keys)
            {
                if (existing.Contains(key)) continue;
                AddRemoteKey(list, key, type, value);
                added++;
            }
            ShowNotification(new GUIContent(added == 0 ? "Đã có đủ key ads" : $"Đã thêm {added} key"), 1f);
        }

        private static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private void ExportTemplate()
        {
            configObject.ApplyModifiedProperties();
            string path = EditorUtility.SaveFilePanel("Export Remote Config template", "", "remote_config_template.json", "json");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path, GameSdkConfigUtility.BuildFirebaseTemplate(config));
            EditorUtility.RevealInFinder(path);
        }

        private static void DrawRemoteLive()
        {
            GsdkGui.BeginCard("Giá trị đang chạy", RemoteConfig.IsFetched ? "Đã nhận giá trị từ Firebase." : "Đang dùng giá trị mặc định.");
            int index = 0;
            foreach (KeyValuePair<string, string> pair in RemoteConfig.All.OrderBy(p => p.Key))
            {
                string source = RemoteConfig.SourceOf(pair.Key);
                Color color = source == RemoteConfig.SourceRemote ? GsdkGui.Green : source == RemoteConfig.SourceEditor ? GsdkGui.Purple : GsdkGui.Gray;
                Rect row = EditorGUILayout.BeginHorizontal();
                GsdkGui.RowBackground(row, index++);
                GUILayout.Label(pair.Key, GUILayout.Width(200f));
                EditorGUILayout.SelectableLabel(pair.Value, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                GsdkGui.PillLabel(source.ToUpperInvariant(), color, GUILayout.Width(64f));
                EditorGUILayout.EndHorizontal();
            }
            GsdkGui.EndCard();
        }
    }
}
