using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    internal sealed partial class GameSdkWindow
    {
        private void DrawUpdate()
        {
            PageTitle("Update", "Mỗi version là một git tag vX.Y.Z trên repo của package.");

            if (!GameSdkVersion.IsPackageInstalled)
            {
                GsdkGui.BeginCard("Đang dùng source trực tiếp");
                GUILayout.Label("Assets/YuHyGameSdk không được cài qua Package Manager (dev-link hoặc chép tay), nên cập nhật bằng git pull ở repo package.", GsdkGui.Wrap);
                GUILayout.Space(6f);
                GUILayout.Label("Cài vào game: Window > Package Manager > + > Add package from git URL", GsdkGui.Subtle);
                EditorGUILayout.BeginHorizontal();
                string url = string.IsNullOrEmpty(GameSdkVersion.RepoUrl) ? "https://github.com/<account>/yuhy-game-sdk.git#vX.Y.Z" : GameSdkVersion.RepoUrl + "#v" + GameSdk.Version;
                EditorGUILayout.SelectableLabel(url, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                GsdkGui.CopyButton(url);
                EditorGUILayout.EndHorizontal();
                GsdkGui.EndCard();
                return;
            }

            if (GameSdkVersion.Versions == null && GameSdkVersion.Error == null && !GameSdkVersion.Checking)
                GameSdkVersion.Check(Repaint);

            SdkVersionTag latest = GameSdkVersion.Latest;
            EditorGUILayout.BeginHorizontal();
            GsdkGui.Tile("Đang dùng", DisplayVersion(), GsdkGui.Accent);
            GUILayout.Space(8f);
            GsdkGui.Tile("Package đã tải", string.IsNullOrEmpty(GameSdkVersion.PackageVersion) ? "—" : GameSdkVersion.PackageVersion, GsdkGui.Gray);
            GUILayout.Space(8f);
            GsdkGui.Tile("Mới nhất", GameSdkVersion.Checking ? "..." : latest?.Name ?? "—", GameSdkVersion.HasUpdate ? GsdkGui.Orange : GsdkGui.Green);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(10f);

            GsdkGui.BeginCard();
            if (!string.IsNullOrEmpty(GameSdkVersion.InstallingTag))
                EditorGUILayout.HelpBox($"Đang cài {GameSdkVersion.InstallingTag}... Unity sẽ compile lại rồi tự chép vào Assets/YuHyGameSdk.", MessageType.Info);
            else if (GameSdkVersion.HasUpdate)
                EditorGUILayout.HelpBox($"Có version mới {latest.Tag}.", MessageType.Warning);
            else if (GameSdkVersion.Versions != null && latest != null)
                EditorGUILayout.HelpBox("Đang dùng version mới nhất.", MessageType.None);
            if (!string.IsNullOrEmpty(GameSdkVersion.Error)) EditorGUILayout.HelpBox(GameSdkVersion.Error, MessageType.Warning);

            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(GameSdkVersion.Checking))
                if (GUILayout.Button(GameSdkVersion.Checking ? "Đang kiểm tra..." : "Check now", GUILayout.Width(120f), GUILayout.Height(24f))) GameSdkVersion.Check(Repaint);
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(!GameSdkVersion.HasUpdate || !string.IsNullOrEmpty(GameSdkVersion.InstallingTag)))
                if (GsdkGui.PrimaryButton(latest != null ? "Cập nhật lên " + latest.Tag : "Cập nhật", GUILayout.Width(170f), GUILayout.Height(24f)))
                    GameSdkVersion.Install(latest);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6f);
            string repo = EditorGUILayout.DelayedTextField("Repo URL", GameSdkVersion.RepoUrl);
            if (repo != GameSdkVersion.RepoUrl) GameSdkVersion.RepoUrl = repo;
            GameSdkVersion.NotifyEnabled = EditorGUILayout.ToggleLeft("Tự mở Manager khi có version mới (mỗi lần mở Editor)", GameSdkVersion.NotifyEnabled);
            GsdkGui.EndCard();

            GsdkGui.BeginCard("Các version");
            List<SdkVersionTag> versions = GameSdkVersion.Versions;
            if (versions == null || versions.Count == 0)
            {
                GUILayout.Label(GameSdkVersion.Checking ? "Đang tải danh sách..." : "Chưa có tag vX.Y.Z nào trên repo.", GsdkGui.Centered, GUILayout.Height(40f));
            }
            else
            {
                for (int i = 0; i < versions.Count; i++) DrawVersionRow(versions[i], latest, i);
            }
            GsdkGui.EndCard();
        }

        private static void DrawVersionRow(SdkVersionTag version, SdkVersionTag latest, int index)
        {
            bool current = GameSdkVersion.IsCurrent(version);
            Rect row = EditorGUILayout.BeginHorizontal(GUILayout.Height(26f));
            GsdkGui.RowBackground(row, index);
            if (current) GsdkGui.RoundRect(new Rect(row.x, row.y + 4f, 3f, row.height - 8f), GsdkGui.Accent, 1.5f);
            GUILayout.Space(10f);
            EditorGUILayout.BeginVertical();
            GUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(version.Tag, current ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(110f));
            if (version == latest) { GsdkGui.PillLabel("MỚI NHẤT", GsdkGui.Green); GUILayout.Space(4f); }
            if (current) { GsdkGui.PillLabel("ĐANG DÙNG", GsdkGui.Accent); GUILayout.Space(4f); }
            if (version.IsPrerelease) GsdkGui.PillLabel("BETA", GsdkGui.Purple);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(84f));
            GUILayout.Space(3f);
            using (new EditorGUI.DisabledScope(!string.IsNullOrEmpty(GameSdkVersion.InstallingTag)))
            {
                if (GUILayout.Button(current ? "Reinstall" : "Install", EditorStyles.miniButton))
                {
                    bool ok = !version.IsPrerelease || EditorUtility.DisplayDialog("YuHy Game SDK", $"{version.Tag} là bản beta, có thể chưa ổn định. Vẫn cài?", "Cài", "Huỷ");
                    if (ok) GameSdkVersion.Install(version);
                }
            }
            EditorGUILayout.EndVertical();
            GUILayout.Space(6f);
            EditorGUILayout.EndHorizontal();
        }
    }
}
