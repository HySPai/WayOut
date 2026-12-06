using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using Debug = UnityEngine.Debug;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace YuHy.GameSdk.Editor
{
    internal sealed class SdkVersionTag
    {
        public string Tag;
        public string Hash;
        public Version Number;
        public bool IsPrerelease;
        public string Name => Tag.TrimStart('v', 'V');
    }

    internal static class GameSdkVersion
    {
        public const string PackageName = "com.yuhy.gamesdk";
        public const string InstallFolder = "Assets/YuHyGameSdk";
        private const string InstallerMenu = "Tools/YuHy GameSdk/Reinstall From Package";
        private const string AutoKey = "YuHyGameSdk.AutoInstall";
        private const string ForceKey = "YuHyGameSdk.ForceInstall";
        private const string RepoPrefKey = "YuHyGameSdk.RepoUrl";
        private const string NotifyPrefKey = "YuHyGameSdk.NotifyUpdates";

        private static List<SdkVersionTag> pendingResult;
        private static string pendingError;
        private static Action onCheckDone;
        private static AddRequest addRequest;

        public static List<SdkVersionTag> Versions { get; private set; }
        public static string Error { get; private set; }
        public static bool Checking { get; private set; }
        public static string InstallingTag { get; private set; }

        public static bool NotifyEnabled
        {
            get => EditorPrefs.GetBool(NotifyPrefKey, true);
            set => EditorPrefs.SetBool(NotifyPrefKey, value);
        }

        public static PackageInfo Package => PackageInfo.FindForAssetPath($"Packages/{PackageName}/package.json");

        public static bool IsPackageInstalled => Package != null;

        public static string InstalledVersion
        {
            get
            {
                string path = Path.Combine(InstallFolder, "version.txt");
                return File.Exists(path) ? File.ReadAllText(path).Trim() : "";
            }
        }

        public static string PackageVersion => Package?.version ?? "";

        public static string RepoUrl
        {
            get
            {
                string custom = EditorPrefs.GetString(RepoPrefKey, "");
                if (!string.IsNullOrWhiteSpace(custom)) return custom.Trim();
                string id = Package?.packageId ?? "";
                int at = id.IndexOf('@');
                if (at < 0) return "";
                string url = id.Substring(at + 1);
                int hash = url.IndexOf('#');
                if (hash >= 0) url = url.Substring(0, hash);
                return url.StartsWith("http") || url.StartsWith("git") || url.StartsWith("ssh") ? url : "";
            }
            set => EditorPrefs.SetString(RepoPrefKey, value ?? "");
        }

        public static SdkVersionTag Latest => Versions?.FirstOrDefault(v => !v.IsPrerelease);

        public static bool TryParse(string text, out Version version, out bool prerelease)
        {
            version = null;
            prerelease = false;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string name = text.Trim().TrimStart('v', 'V');
            int dash = name.IndexOf('-');
            prerelease = dash >= 0;
            if (dash >= 0) name = name.Substring(0, dash);
            return Version.TryParse(name, out version);
        }

        public static bool IsCurrent(SdkVersionTag tag) =>
            string.Equals(InstalledVersion.TrimStart('v', 'V'), tag.Name, StringComparison.OrdinalIgnoreCase);

        public static bool HasUpdate
        {
            get
            {
                SdkVersionTag latest = Latest;
                if (latest == null || !TryParse(InstalledVersion, out Version current, out bool currentPre)) return false;
                return latest.Number > current || (latest.Number == current && currentPre);
            }
        }

        public static void Check(Action done = null)
        {
            if (Checking) return;
            string url = RepoUrl;
            if (string.IsNullOrEmpty(url))
            {
                Error = "Chưa biết URL repo của package. Điền URL git ở tab SDK.";
                done?.Invoke();
                return;
            }
            Checking = true;
            Error = null;
            pendingResult = null;
            pendingError = null;
            onCheckDone = done;
            Task.Run(() =>
            {
                try
                {
                    pendingResult = ListTags(url);
                }
                catch (Exception e)
                {
                    pendingError = e.Message;
                }
            });
            EditorApplication.update += PollCheck;
        }

        private static List<SdkVersionTag> ListTags(string url)
        {
            var info = new ProcessStartInfo("git", $"ls-remote --tags --refs \"{url}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
            info.EnvironmentVariables["GCM_INTERACTIVE"] = "never";

            using (Process process = Process.Start(info))
            {
                Task<string> stdout = process.StandardOutput.ReadToEndAsync();
                Task<string> stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(20000))
                {
                    try { process.Kill(); } catch { }
                    throw new Exception("git ls-remote timed out.");
                }
                if (process.ExitCode != 0) throw new Exception(stderr.Result.Trim());

                var tags = new List<SdkVersionTag>();
                foreach (Match m in Regex.Matches(stdout.Result, @"^([0-9a-f]{40})\s+refs/tags/(v?\d+\.\d+\.\d+(?:-[0-9A-Za-z.]+)?)\s*$", RegexOptions.Multiline))
                {
                    string tag = m.Groups[2].Value;
                    if (TryParse(tag, out Version number, out bool pre))
                        tags.Add(new SdkVersionTag { Tag = tag, Hash = m.Groups[1].Value, Number = number, IsPrerelease = pre });
                }
                return tags.OrderByDescending(t => t.Number).ThenBy(t => t.IsPrerelease).ThenByDescending(t => t.Tag, StringComparer.Ordinal).ToList();
            }
        }

        private static void PollCheck()
        {
            if (pendingResult == null && pendingError == null) return;
            EditorApplication.update -= PollCheck;
            Checking = false;
            if (pendingResult != null) Versions = pendingResult;
            else Error = "Không lấy được danh sách version (cần git và quyền đọc repo): " + pendingError;
            Action done = onCheckDone;
            onCheckDone = null;
            done?.Invoke();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        public static void Install(SdkVersionTag tag)
        {
            if (addRequest != null) return;
            string url = RepoUrl;
            if (string.IsNullOrEmpty(url)) return;
            InstallingTag = tag.Tag;
            SessionState.SetBool(AutoKey, true);
            Debug.Log($"[GameSdk] Installing {tag.Tag} from {url}");
            addRequest = Client.Add($"{url}#{tag.Tag}");
            EditorApplication.update += PollAdd;
        }

        private static void PollAdd()
        {
            if (addRequest == null || !addRequest.IsCompleted) return;
            EditorApplication.update -= PollAdd;
            AddRequest request = addRequest;
            addRequest = null;
            string tag = InstallingTag;
            InstallingTag = null;

            if (request.Status == StatusCode.Failure)
            {
                SessionState.SetBool(AutoKey, false);
                string message = request.Error?.message ?? "unknown error";
                Debug.LogError("[GameSdk] Install failed: " + message);
                EditorUtility.DisplayDialog("YuHy Game SDK", $"Không cài được {tag}:\n{message}", "OK");
                return;
            }

            string resolved = request.Result?.version ?? "";
            if (string.Equals(resolved.TrimStart('v'), InstalledVersion.TrimStart('v'), StringComparison.OrdinalIgnoreCase))
            {
                SessionState.SetBool(ForceKey, true);
                if (!EditorApplication.ExecuteMenuItem(InstallerMenu))
                    Debug.LogWarning("[GameSdk] Installer menu not found. Fix compile errors, then use " + InstallerMenu);
            }
            else
            {
                Debug.Log($"[GameSdk] Package Manager switched to {resolved}. The installer copies it into {InstallFolder} after Unity recompiles.");
            }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }

    [InitializeOnLoad]
    internal static class GameSdkUpdateNotifier
    {
        private const string CheckedKey = "YuHyGameSdk.CheckedThisSession";

        static GameSdkUpdateNotifier()
        {
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (Application.isBatchMode || !GameSdkVersion.NotifyEnabled || !GameSdkVersion.IsPackageInstalled) return;
            if (SessionState.GetBool(CheckedKey, false)) return;
            SessionState.SetBool(CheckedKey, true);
            GameSdkVersion.Check(() =>
            {
                if (!GameSdkVersion.HasUpdate) return;
                Debug.Log($"[GameSdk] New version {GameSdkVersion.Latest.Tag} available (installed {GameSdkVersion.InstalledVersion}).");
                GameSdkWindow.Open(GameSdkWindow.Tab.Update);
            });
        }
    }
}
