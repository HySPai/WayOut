using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow : EditorWindow
    {
        public enum Tab { Overview, Modules, Ads, Config, RemoteConfig, Update, Docs }

        private static readonly (Tab Tab, string Label)[] Navigation =
        {
            (Tab.Overview, "Overview"),
            (Tab.Modules, "Modules"),
            (Tab.Ads, "Ads"),
            (Tab.Config, "Config"),
            (Tab.RemoteConfig, "Remote Config"),
            (Tab.Update, "Update"),
            (Tab.Docs, "Docs"),
        };

        private const float SidebarWidth = 168f;
        private const float HeaderHeight = 54f;

        [SerializeField] private Tab tab;
        private Vector2 scroll;
        private SerializedObject configObject;
        private GameSdkConfig config;

        [MenuItem("Tools/YuHy GameSdk/Manager", false, 0)]
        private static void OpenMenu() => Open(Tab.Overview);

        public static void Open(Tab tab)
        {
            GameSdkWindow window = GetWindow<GameSdkWindow>();
            window.titleContent = new GUIContent("GameSdk Manager");
            window.minSize = new Vector2(720f, 480f);
            if (window.tab != tab) window.scroll = Vector2.zero;
            window.tab = tab;
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            GameSdkModules.ClearCache();
            GameSdkHealth.Invalidate();
        }

        private void OnFocus()
        {
            GameSdkModules.ClearCache();
            GameSdkHealth.Invalidate();
            moduleDraft.Clear();
        }

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying || GameSdkVersion.Checking || !string.IsNullOrEmpty(GameSdkVersion.InstallingTag)) Repaint();
        }

        private void OnGUI()
        {
            config = GameSdkConfigUtility.GetOrCreate();
            if (configObject == null || configObject.targetObject != config) configObject = new SerializedObject(config);
            configObject.Update();

            if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(new Rect(0f, 0f, position.width, position.height), GsdkGui.WindowBg);
            DrawHeader();

            EditorGUILayout.BeginHorizontal();
            DrawSidebar();
            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(16f);
            EditorGUILayout.BeginVertical();
            GUILayout.Space(14f);
            DrawTab();
            GUILayout.Space(16f);
            EditorGUILayout.EndVertical();
            GUILayout.Space(16f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            if (tab == Tab.Modules) DrawModulesFooter();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            if (configObject.ApplyModifiedProperties()) GameSdkHealth.Invalidate();
            if (Event.current.type == EventType.MouseMove) Repaint();
        }

        private void DrawTab()
        {
            switch (tab)
            {
                case Tab.Overview: DrawOverview(); break;
                case Tab.Modules: DrawModules(); break;
                case Tab.Ads: DrawAds(); break;
                case Tab.Config: DrawConfig(); break;
                case Tab.RemoteConfig: DrawRemoteConfig(); break;
                case Tab.Update: DrawUpdate(); break;
                case Tab.Docs: DrawDocs(); break;
            }
        }

        private void DrawHeader()
        {
            Rect rect = GUILayoutUtility.GetRect(position.width, HeaderHeight, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, GsdkGui.HeaderBg);
                EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), GsdkGui.Line);
            }

            GUILayout.BeginArea(new Rect(rect.x + 16f, rect.y, rect.width - 32f, rect.height));
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginHorizontal();

            Rect logo = GUILayoutUtility.GetRect(26f, 26f, GUILayout.Width(26f), GUILayout.Height(26f));
            GsdkGui.RoundRect(logo, GsdkGui.Accent, 7f);
            GUI.Label(logo, "Y", new GUIStyle(GsdkGui.Title) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
            GUILayout.Space(8f);

            EditorGUILayout.BeginVertical();
            GUILayout.Label("YuHy Game SDK", GsdkGui.Title, GUILayout.Height(18f));
            EditorGUILayout.BeginHorizontal();
            GsdkGui.PillLabel("v" + DisplayVersion(), GsdkGui.Gray);
            GUILayout.Space(4f);
            (string status, Color color) = HeaderStatus();
            GsdkGui.PillLabel(status, color);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Config asset", EditorStyles.miniButtonLeft, GUILayout.Width(84f)))
            {
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
            if (GUILayout.Button("Docs", EditorStyles.miniButtonMid, GUILayout.Width(52f))) Open(Tab.Docs);
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(GameSdkVersion.RepoUrl)))
                if (GUILayout.Button("Repo", EditorStyles.miniButtonRight, GUILayout.Width(52f))) OpenRepo();

            EditorGUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private static (string, Color) HeaderStatus()
        {
            if (!GameSdkVersion.IsPackageInstalled) return ("Dev source", GsdkGui.Purple);
            if (!string.IsNullOrEmpty(GameSdkVersion.InstallingTag)) return ("Đang cài " + GameSdkVersion.InstallingTag, GsdkGui.Accent);
            if (GameSdkVersion.Checking) return ("Đang kiểm tra...", GsdkGui.Gray);
            if (GameSdkVersion.HasUpdate) return ("Có bản " + GameSdkVersion.Latest.Tag, GsdkGui.Orange);
            if (GameSdkVersion.Versions != null) return ("Mới nhất", GsdkGui.Green);
            return ("UPM", GsdkGui.Gray);
        }

        private void DrawSidebar()
        {
            Rect side = EditorGUILayout.BeginVertical(GUILayout.Width(SidebarWidth), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(side, GsdkGui.SidebarBg);
                EditorGUI.DrawRect(new Rect(side.xMax - 1f, side.y, 1f, side.height), GsdkGui.Line);
            }
            GUILayout.Space(10f);

            foreach ((Tab item, string label) in Navigation)
            {
                Rect row = GUILayoutUtility.GetRect(new GUIContent(label), GsdkGui.NavItem, GUILayout.Width(SidebarWidth));
                Rect inner = new Rect(row.x + 8f, row.y + 2f, row.width - 16f, row.height - 4f);
                bool selected = tab == item;
                bool hover = row.Contains(Event.current.mousePosition);
                if (selected)
                {
                    GsdkGui.RoundRect(inner, new Color(GsdkGui.Accent.r, GsdkGui.Accent.g, GsdkGui.Accent.b, 0.22f), 5f);
                    GsdkGui.RoundRect(new Rect(inner.x, inner.y + 6f, 3f, inner.height - 12f), GsdkGui.Accent, 1.5f);
                }
                else if (hover)
                {
                    GsdkGui.RoundRect(inner, GsdkGui.RowAlt * 2f, 5f);
                }

                var style = new GUIStyle(GsdkGui.NavItem) { fontStyle = selected ? FontStyle.Bold : FontStyle.Normal };
                GUI.Label(new Rect(inner.x + 4f, inner.y, inner.width, inner.height), label, style);
                DrawBadge(item, inner);

                if (Event.current.type == EventType.MouseDown && row.Contains(Event.current.mousePosition))
                {
                    if (tab != item) scroll = Vector2.zero;
                    tab = item;
                    GUI.FocusControl(null);
                    Event.current.Use();
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label($"Unity {Application.unityVersion}", GsdkGui.Subtle, GUILayout.Width(SidebarWidth - 8f));
            GUILayout.Label(EditorUserBuildSettings.activeBuildTarget.ToString(), GsdkGui.Subtle, GUILayout.Width(SidebarWidth - 8f));
            GUILayout.Space(8f);
            EditorGUILayout.EndVertical();
        }

        private void DrawBadge(Tab item, Rect inner)
        {
            string text = null;
            Color color = GsdkGui.Gray;
            switch (item)
            {
                case Tab.Overview:
                    int problems = GameSdkHealth.ProblemCount;
                    if (problems > 0)
                    {
                        text = problems.ToString();
                        color = GameSdkHealth.Items.Any(i => i.Level == HealthLevel.Error) ? GsdkGui.Red : GsdkGui.Orange;
                    }
                    break;
                case Tab.Modules:
                    int enabled = GameSdkModules.All.Count(GameSdkModules.IsEnabled);
                    text = $"{enabled}/{GameSdkModules.All.Length}";
                    color = enabled > 0 ? GsdkGui.Green : GsdkGui.Gray;
                    break;
                case Tab.RemoteConfig:
                    text = config.remoteDefaults.Count.ToString();
                    break;
                case Tab.Update:
                    if (GameSdkVersion.HasUpdate)
                    {
                        text = "NEW";
                        color = GsdkGui.Orange;
                    }
                    break;
            }
            if (text == null) return;
            float width = Mathf.Max(20f, GsdkGui.Pill.CalcSize(new GUIContent(text)).x);
            GsdkGui.PillAt(new Rect(inner.xMax - width - 6f, inner.y + (inner.height - 16f) * 0.5f, width, 16f), text, color);
        }

        private static string DisplayVersion()
        {
            string installed = GameSdkVersion.InstalledVersion;
            return string.IsNullOrEmpty(installed) ? GameSdk.Version : installed;
        }

        private static void OpenRepo()
        {
            string url = GameSdkVersion.RepoUrl;
            if (url.EndsWith(".git")) url = url.Substring(0, url.Length - 4);
            Application.OpenURL(url);
        }

        private SerializedProperty Prop(string name) => configObject.FindProperty(name);

        private void Field(string name, string label = null)
        {
            SerializedProperty property = Prop(name);
            if (property == null) return;
            EditorGUILayout.PropertyField(property, label == null ? null : new GUIContent(label), true);
        }

        private void PageTitle(string title, string subtitle)
        {
            GUILayout.Label(title, GsdkGui.Title);
            if (!string.IsNullOrEmpty(subtitle)) GUILayout.Label(subtitle, GsdkGui.Subtle);
            GUILayout.Space(10f);
        }

        private static List<T> Values<T>() => ((T[])System.Enum.GetValues(typeof(T))).ToList();
    }
}
