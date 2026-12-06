using UnityEngine;

namespace YuHy.GameSdk
{
    internal static class SdkImGui
    {
        public static readonly Color Background = new Color(0.07f, 0.08f, 0.1f, 0.94f);
        public static readonly Color Surface = new Color(0.13f, 0.14f, 0.18f, 1f);
        public static readonly Color SurfaceHover = new Color(0.18f, 0.19f, 0.24f, 1f);
        public static readonly Color Accent = new Color(0.27f, 0.6f, 1f, 1f);
        public static readonly Color Green = new Color(0.32f, 0.82f, 0.48f, 1f);
        public static readonly Color Red = new Color(0.95f, 0.38f, 0.38f, 1f);
        public static readonly Color Orange = new Color(0.98f, 0.66f, 0.25f, 1f);
        public static readonly Color TextDim = new Color(0.62f, 0.65f, 0.72f, 1f);

        private static GUIStyle label;
        private static GUIStyle dim;
        private static GUIStyle title;
        private static GUIStyle centered;
        private static GUIStyle button;
        private static GUIStyle mono;
        private static int builtFor;

        public static float Scale { get; private set; } = 1f;

        public static void Begin(float referenceShortSide = 540f)
        {
            Scale = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / referenceShortSide);
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            if (builtFor != Screen.height) Build();
        }

        public static void End() => GUI.matrix = Matrix4x4.identity;

        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;

        public static GUIStyle Label => label;
        public static GUIStyle Dim => dim;
        public static GUIStyle Title => title;
        public static GUIStyle Centered => centered;
        public static GUIStyle Mono => mono;

        private static void Build()
        {
            builtFor = Screen.height;
            label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = Color.white }, padding = new RectOffset(2, 2, 2, 2) };
            dim = new GUIStyle(label) { normal = { textColor = TextDim } };
            title = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = false };
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            button = new GUIStyle(centered) { fontSize = 13 };
            mono = new GUIStyle(label) { fontSize = 11, normal = { textColor = new Color(0.85f, 0.88f, 0.95f) } };
        }

        public static void Fill(Rect rect, Color color, float radius = 0f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        public static bool Button(Rect rect, string text, Color color)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, hover ? Color.Lerp(color, Color.white, 0.12f) : color, 8f);
            GUI.Label(rect, text, button);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public static bool LayoutButton(string text, Color? color = null, float height = 34f)
        {
            Rect rect = GUILayoutUtility.GetRect(new GUIContent(text), button, GUILayout.Height(height), GUILayout.ExpandWidth(true));
            rect.xMin += 2f;
            rect.xMax -= 2f;
            rect.yMin += 2f;
            rect.yMax -= 2f;
            return Button(rect, text, color ?? Surface);
        }

        public static int Tabs(int selected, string[] names, float height = 32f)
        {
            Rect strip = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            Fill(strip, Surface, 8f);
            float width = strip.width / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var cell = new Rect(strip.x + i * width + 3f, strip.y + 3f, width - 6f, strip.height - 6f);
                if (i == selected) Fill(cell, Accent, 6f);
                else if (cell.Contains(Event.current.mousePosition)) Fill(cell, SurfaceHover, 6f);
                GUI.Label(cell, names[i], button);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) selected = i;
            }
            return selected;
        }

        public static void Row(string key, string value, Color? valueColor = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(key, dim, GUILayout.Width(150f));
            if (valueColor.HasValue)
            {
                var style = new GUIStyle(label) { normal = { textColor = valueColor.Value } };
                GUILayout.Label(value, style);
            }
            else
            {
                GUILayout.Label(value, label);
            }
            GUILayout.EndHorizontal();
        }

        public static void Flag(string key, bool value, string whenTrue = "Yes", string whenFalse = "No") =>
            Row(key, value ? whenTrue : whenFalse, value ? Green : Red);

        public static void Section(string text)
        {
            GUILayout.Space(8f);
            GUILayout.Label(text.ToUpperInvariant(), new GUIStyle(dim) { fontSize = 11, fontStyle = FontStyle.Bold });
        }

        public static void BeginCard()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true));
            cardTop = rect.y;
            GUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 8, 8) });
        }

        public static void EndCard()
        {
            GUILayout.EndVertical();
            Rect last = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint)
            {
                var rect = new Rect(last.x, cardTop, last.width, last.yMax - cardTop);
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.04f), 0f, 8f);
            }
            GUILayout.Space(6f);
        }

        private static float cardTop;
    }
}
