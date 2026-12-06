using System;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal static class GsdkGui
    {
        public static readonly Color Accent = new Color(0.27f, 0.6f, 1f);
        public static readonly Color Green = new Color(0.3f, 0.78f, 0.45f);
        public static readonly Color Orange = new Color(0.96f, 0.62f, 0.2f);
        public static readonly Color Red = new Color(0.93f, 0.34f, 0.34f);
        public static readonly Color Gray = new Color(0.55f, 0.56f, 0.6f);
        public static readonly Color Purple = new Color(0.62f, 0.45f, 0.95f);

        private static GUIStyle title;
        private static GUIStyle cardTitle;
        private static GUIStyle subtle;
        private static GUIStyle wrap;
        private static GUIStyle pill;
        private static GUIStyle card;
        private static GUIStyle navItem;
        private static GUIStyle code;
        private static GUIStyle bigValue;
        private static GUIStyle centered;

        public static bool Pro => EditorGUIUtility.isProSkin;

        public static Color WindowBg => Pro ? new Color(0.19f, 0.19f, 0.19f) : new Color(0.78f, 0.78f, 0.78f);
        public static Color HeaderBg => Pro ? new Color(0.14f, 0.14f, 0.15f) : new Color(0.69f, 0.69f, 0.7f);
        public static Color SidebarBg => Pro ? new Color(0.16f, 0.16f, 0.17f) : new Color(0.72f, 0.72f, 0.73f);
        public static Color CardBg => Pro ? new Color(0.235f, 0.235f, 0.24f) : new Color(0.86f, 0.86f, 0.87f);
        public static Color RowAlt => Pro ? new Color(1f, 1f, 1f, 0.035f) : new Color(0f, 0f, 0f, 0.04f);
        public static Color Line => Pro ? new Color(1f, 1f, 1f, 0.07f) : new Color(0f, 0f, 0f, 0.1f);
        public static Color TextDim => Pro ? new Color(0.62f, 0.62f, 0.64f) : new Color(0.32f, 0.32f, 0.34f);

        public static GUIStyle Title => title ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        public static GUIStyle CardTitle => cardTitle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };
        public static GUIStyle Subtle => subtle ??= new GUIStyle(EditorStyles.miniLabel) { wordWrap = true, normal = { textColor = TextDim } };
        public static GUIStyle Wrap => wrap ??= new GUIStyle(EditorStyles.label) { wordWrap = true, richText = true };
        public static GUIStyle Centered => centered ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = TextDim } };
        public static GUIStyle BigValue => bigValue ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, alignment = TextAnchor.MiddleLeft };

        public static GUIStyle Pill => pill ??= new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(7, 7, 1, 1),
            normal = { textColor = Color.white },
        };

        public static GUIStyle Card => card ??= new GUIStyle
        {
            padding = new RectOffset(12, 12, 10, 12),
            margin = new RectOffset(0, 0, 0, 8),
        };

        public static GUIStyle NavItem => navItem ??= new GUIStyle(EditorStyles.label)
        {
            fontSize = 12,
            fixedHeight = 30f,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 8, 0, 0),
        };

        public static GUIStyle Code => code ??= new GUIStyle(EditorStyles.textArea)
        {
            wordWrap = false,
            fontSize = 11,
            padding = new RectOffset(8, 8, 6, 6),
        };

        public static void RoundRect(Rect rect, Color color, float radius = 4f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        public static void Outline(Rect rect, Color color, float radius = 4f, float width = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }

        public static Rect BeginCard(string titleText = null, string subtitle = null)
        {
            Rect rect = EditorGUILayout.BeginVertical(Card);
            RoundRect(rect, CardBg, 6f);
            if (!string.IsNullOrEmpty(titleText))
            {
                EditorGUILayout.LabelField(titleText, CardTitle);
                if (!string.IsNullOrEmpty(subtitle)) EditorGUILayout.LabelField(subtitle, Subtle);
                EditorGUILayout.Space(4f);
            }
            return rect;
        }

        public static void EndCard() => EditorGUILayout.EndVertical();

        public static bool BeginFoldoutCard(string key, string titleText, string subtitle = null, bool defaultOpen = true)
        {
            Rect rect = EditorGUILayout.BeginVertical(Card);
            RoundRect(rect, CardBg, 6f);
            string prefKey = "YuHyGameSdk.Fold." + key;
            bool open = EditorPrefs.GetBool(prefKey, defaultOpen);
            Rect header = GUILayoutUtility.GetRect(new GUIContent(titleText), CardTitle, GUILayout.ExpandWidth(true));
            Rect arrow = new Rect(header.x, header.y, 14f, header.height);
            GUI.Label(arrow, open ? "▾" : "▸", CardTitle);
            GUI.Label(new Rect(header.x + 14f, header.y, header.width - 14f, header.height), titleText, CardTitle);
            if (Event.current.type == EventType.MouseDown && header.Contains(Event.current.mousePosition))
            {
                open = !open;
                EditorPrefs.SetBool(prefKey, open);
                Event.current.Use();
            }
            if (open && !string.IsNullOrEmpty(subtitle)) EditorGUILayout.LabelField(subtitle, Subtle);
            if (open) EditorGUILayout.Space(4f);
            return open;
        }

        public static void PillLabel(string text, Color color, params GUILayoutOption[] options)
        {
            var content = new GUIContent(text);
            Rect rect = GUILayoutUtility.GetRect(content, Pill, options);
            rect.y += 1f;
            rect.height = Mathf.Min(rect.height, 16f);
            RoundRect(rect, color, 8f);
            GUI.Label(rect, content, Pill);
        }

        public static void PillAt(Rect rect, string text, Color color)
        {
            RoundRect(rect, color, rect.height * 0.5f);
            GUI.Label(rect, text, Pill);
        }

        public static void Dot(Color color, float size = 9f)
        {
            Rect rect = GUILayoutUtility.GetRect(size + 6f, EditorGUIUtility.singleLineHeight, GUILayout.Width(size + 6f));
            DotAt(new Rect(rect.x + 2f, rect.y + (rect.height - size) * 0.5f, size, size), color);
        }

        public static void DotAt(Rect rect, Color color) => RoundRect(rect, color, rect.width * 0.5f);

        public static bool PrimaryButton(string text, params GUILayoutOption[] options) => TintedButton(text, Accent, options);

        public static bool TintedButton(string text, Color tint, params GUILayoutOption[] options)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = Pro ? tint * 1.35f : tint;
            bool clicked = GUILayout.Button(text, options);
            GUI.backgroundColor = previous;
            return clicked;
        }

        public static void KeyValue(string key, string value, Color? valueColor = null)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(key, Subtle, GUILayout.Width(150f));
            if (valueColor.HasValue)
            {
                var style = new GUIStyle(EditorStyles.label) { normal = { textColor = valueColor.Value } };
                EditorGUILayout.SelectableLabel(value, style, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
            else
            {
                EditorGUILayout.SelectableLabel(value, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
            EditorGUILayout.EndHorizontal();
        }

        public static void Separator(float space = 6f)
        {
            EditorGUILayout.Space(space * 0.5f);
            Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(rect, Line);
            EditorGUILayout.Space(space * 0.5f);
        }

        public static void Tile(string label, string value, Color accent)
        {
            Rect rect = EditorGUILayout.BeginVertical(GUILayout.MinWidth(90f), GUILayout.Height(54f));
            RoundRect(rect, CardBg, 6f);
            RoundRect(new Rect(rect.x, rect.y + 8f, 3f, rect.height - 16f), accent, 1.5f);
            GUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(12f);
            EditorGUILayout.LabelField(value, BigValue, GUILayout.Height(22f));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(12f);
            EditorGUILayout.LabelField(label, Subtle);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4f);
            EditorGUILayout.EndVertical();
        }

        public static void RowBackground(Rect rect, int index)
        {
            if (index % 2 == 1 && Event.current.type == EventType.Repaint) EditorGUI.DrawRect(rect, RowAlt);
        }

        public static string SearchField(string value, params GUILayoutOption[] options)
        {
            EditorGUILayout.BeginHorizontal();
            string result = EditorGUILayout.TextField(value ?? "", EditorStyles.toolbarSearchField, options);
            if (!string.IsNullOrEmpty(result) && GUILayout.Button("✕", EditorStyles.miniButton, GUILayout.Width(22f)))
            {
                result = "";
                GUI.FocusControl(null);
            }
            EditorGUILayout.EndHorizontal();
            return result;
        }

        public static Color LevelColor(HealthLevel level)
        {
            switch (level)
            {
                case HealthLevel.Ok: return Green;
                case HealthLevel.Info: return Accent;
                case HealthLevel.Warning: return Orange;
                default: return Red;
            }
        }

        public static void CopyButton(string text, string label = "Copy")
        {
            if (!GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Width(52f))) return;
            EditorGUIUtility.systemCopyBuffer = text;
            EditorWindow.focusedWindow?.ShowNotification(new GUIContent("Copied"), 0.6f);
        }

        public static bool Matches(string search, params string[] values)
        {
            if (string.IsNullOrWhiteSpace(search)) return true;
            foreach (string value in values)
                if (!string.IsNullOrEmpty(value) && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
