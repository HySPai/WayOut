using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private readonly Dictionary<string, bool> moduleDraft = new Dictionary<string, bool>();

        private void DrawModules()
        {
            PageTitle("Modules", "Mỗi module là một scripting define GSDK_* cho Android, iOS và Standalone. Chỉ bật được khi SDK đã có trong project.");

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Quét lại SDK", EditorStyles.miniButton, GUILayout.Width(90f)))
            {
                GameSdkModules.ClearCache();
                GameSdkHealth.Invalidate();
            }
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6f);

            foreach (SdkModule module in GameSdkModules.All) DrawModuleCard(module);
        }

        private void DrawModuleCard(SdkModule module)
        {
            bool present = GameSdkModules.IsSdkPresent(module);
            bool enabled = GameSdkModules.IsEnabled(module);
            if (!moduleDraft.TryGetValue(module.Define, out bool wanted)) wanted = enabled;
            bool pending = wanted != enabled;

            Rect card = GsdkGui.BeginCard();
            if (pending) GsdkGui.Outline(card, GsdkGui.Accent, 6f, 1.5f);

            EditorGUILayout.BeginHorizontal();
            Color dot = !present ? (enabled ? GsdkGui.Red : GsdkGui.Orange) : wanted ? GsdkGui.Green : GsdkGui.Gray;
            EditorGUILayout.BeginVertical(GUILayout.Width(14f));
            GUILayout.Space(4f);
            GsdkGui.Dot(dot, 10f);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            GUILayout.Label(module.Title, GsdkGui.CardTitle);
            GUILayout.Label(module.Define, GsdkGui.Subtle);
            EditorGUILayout.EndVertical();
            GUILayout.FlexibleSpace();

            EditorGUILayout.BeginVertical(GUILayout.Width(210f));
            GUILayout.Space(2f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (!present)
            {
                GsdkGui.PillLabel("SDK MISSING", GsdkGui.Orange);
                GUILayout.Space(6f);
                if (GUILayout.Button("Tải SDK", EditorStyles.miniButton, GUILayout.Width(64f))) Application.OpenURL(module.InstallUrl);
            }
            else
            {
                GsdkGui.PillLabel(pending ? (wanted ? "SẼ BẬT" : "SẼ TẮT") : enabled ? "ON" : "OFF", pending ? GsdkGui.Accent : enabled ? GsdkGui.Green : GsdkGui.Gray);
            }
            GUILayout.Space(8f);
            using (new EditorGUI.DisabledScope(!present && !wanted))
            {
                bool toggled = EditorGUILayout.Toggle(wanted, GUILayout.Width(16f));
                if (toggled != wanted)
                {
                    if (toggled == enabled) moduleDraft.Remove(module.Define);
                    else moduleDraft[module.Define] = toggled;
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(module.Note, GsdkGui.Wrap);
            GsdkGui.EndCard();
        }

        private void DrawModulesFooter()
        {
            List<KeyValuePair<string, bool>> changes = moduleDraft
                .Where(p => GameSdkModules.All.Any(m => m.Define == p.Key && GameSdkModules.IsEnabled(m) != p.Value))
                .ToList();
            if (changes.Count == 0) return;

            Rect bar = EditorGUILayout.BeginHorizontal(GUILayout.Height(40f));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(bar, GsdkGui.HeaderBg);
                EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width, 1f), GsdkGui.Line);
            }
            GUILayout.Space(16f);
            EditorGUILayout.BeginVertical();
            GUILayout.FlexibleSpace();
            string summary = string.Join(", ", changes.Select(c => (c.Value ? "+" : "−") + c.Key));
            GUILayout.Label($"{changes.Count} thay đổi chưa áp dụng: {summary}", GsdkGui.Wrap);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Huỷ", GUILayout.Width(70f), GUILayout.Height(24f))) moduleDraft.Clear();
            if (GsdkGui.PrimaryButton("Áp dụng & compile", GUILayout.Height(24f)))
            {
                GameSdkModules.Apply(changes.ToDictionary(c => c.Key, c => c.Value));
                moduleDraft.Clear();
                GameSdkHealth.Invalidate();
            }
            EditorGUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
            GUILayout.Space(16f);
            EditorGUILayout.EndHorizontal();
        }
    }
}
