using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace YuHy.GameSdk
{
    public sealed class DebugPanel
    {
        private static readonly string[] TabNames = { "Status", "Ads", "Remote", "Events", "Log" };
        private const int MaxEvents = 80;

        private static DebugPanel instance;

        private readonly List<string> events = new List<string>();
        private bool open;
        private int tab;
        private int taps;
        private float firstTapTime;
        private Vector2 scroll;
        private float fps;
        private float fpsTimer;
        private int fpsFrames;
        private string filter = "";

        public static bool IsOpen => instance != null && instance.open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        internal static void Install(GameSdkConfig config)
        {
            bool enabled = config.debugPanel == DebugPanelMode.Always
                || (config.debugPanel == DebugPanelMode.DevelopmentBuildOnly && Debug.isDebugBuild);
            if (!enabled || GameSdkRunner.Instance == null || instance != null) return;
            instance = new DebugPanel();
            GameSdkRunner.Instance.AddGuiLayer(instance.Draw);
            Analytics.EventLogged += instance.RecordEvent;
        }

        public static void Toggle()
        {
            if (instance != null) instance.open = !instance.open;
        }

        private void RecordEvent(string name, IReadOnlyList<AnalyticsParam> parameters)
        {
            var parts = new List<string>(parameters.Count);
            foreach (AnalyticsParam p in parameters) parts.Add(p.ToString());
            events.Insert(0, $"{System.DateTime.Now:HH:mm:ss}  {name}  {string.Join(", ", parts)}");
            if (events.Count > MaxEvents) events.RemoveAt(events.Count - 1);
        }

        private void Draw()
        {
            TrackFps();
            DetectGesture();
            if (!open) return;

            SdkImGui.Begin();
            float width = SdkImGui.Width;
            float height = SdkImGui.Height;
            SdkImGui.Fill(new Rect(0f, 0f, width, height), SdkImGui.Background);

            GUILayout.BeginArea(new Rect(12f, 10f, width - 24f, height - 20f));
            DrawHeader();
            GUILayout.Space(6f);
            int selected = SdkImGui.Tabs(tab, TabNames);
            if (selected != tab)
            {
                tab = selected;
                scroll = Vector2.zero;
            }
            GUILayout.Space(8f);
            scroll = GUILayout.BeginScrollView(scroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            switch (tab)
            {
                case 0: DrawStatus(); break;
                case 1: DrawAds(); break;
                case 2: DrawRemote(); break;
                case 3: DrawLines(events, "Chưa có event nào."); break;
                case 4: DrawLog(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            SdkImGui.End();
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal(GUILayout.Height(34f));
            Rect badge = GUILayoutUtility.GetRect(28f, 28f, GUILayout.Width(28f), GUILayout.Height(28f));
            SdkImGui.Fill(badge, SdkImGui.Accent, 7f);
            GUI.Label(badge, "Y", SdkImGui.Centered);
            GUILayout.Space(8f);
            GUILayout.BeginVertical();
            GUILayout.Label("GameSdk Debug", SdkImGui.Title);
            Color fpsColor = fps >= 50f ? SdkImGui.Green : fps >= 30f ? SdkImGui.Orange : SdkImGui.Red;
            GUILayout.Label($"v{GameSdk.Version}  ·  <color=#{ColorUtility.ToHtmlStringRGB(fpsColor)}>{fps:0} fps</color>", new GUIStyle(SdkImGui.Dim) { richText = true });
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            Rect close = GUILayoutUtility.GetRect(80f, 32f, GUILayout.Width(80f), GUILayout.Height(32f));
            if (SdkImGui.Button(close, "Close", SdkImGui.Surface)) open = false;
            GUILayout.EndHorizontal();
        }

        private void TrackFps()
        {
            if (Event.current.type != EventType.Repaint) return;
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer < 0.5f) return;
            fps = fpsFrames / fpsTimer;
            fpsFrames = 0;
            fpsTimer = 0f;
        }

        private void DetectGesture()
        {
            Event e = Event.current;
            if (e == null) return;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F9)
            {
                open = !open;
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown || open) return;
            if (e.mousePosition.x > Screen.width * 0.15f || e.mousePosition.y > Screen.height * 0.12f) return;
            if (Time.realtimeSinceStartup - firstTapTime > 2f)
            {
                firstTapTime = Time.realtimeSinceStartup;
                taps = 0;
            }
            taps++;
            if (taps < 5) return;
            taps = 0;
            open = true;
        }

        private static void DrawStatus()
        {
            SdkImGui.BeginCard();
            SdkImGui.Section("SDK");
            SdkImGui.Flag("Ready", GameSdk.IsReady);
            SdkImGui.Row("Modules", GameSdk.CompiledModules.Length == 0 ? "(none)" : string.Join(", ", GameSdk.CompiledModules));
            SdkImGui.Flag("Firebase", GameSdk.IsFirebaseAvailable, "Available", "Off");
            SdkImGui.Flag("Remote fetched", RemoteConfig.IsFetched);
            SdkImGui.Flag("Privacy accepted", Privacy.IsAccepted);
            SdkImGui.EndCard();

            SdkImGui.BeginCard();
            SdkImGui.Section("Player");
            SdkImGui.Row("Session", GameSdk.SessionCount.ToString());
            SdkImGui.Row("Days since install", GameSdk.DaysSinceInstall.ToString());
            SdkImGui.Row("Total ad revenue", Analytics.TotalAdRevenue.ToString("0.######", CultureInfo.InvariantCulture) + " USD");
            SdkImGui.Flag("Remove ads", Ads.RemoveAds);
            SdkImGui.EndCard();

            SdkImGui.BeginCard();
            SdkImGui.Section("Device");
            bool online = Application.internetReachability != NetworkReachability.NotReachable;
            SdkImGui.Row("Internet", Application.internetReachability.ToString(), online ? SdkImGui.Green : SdkImGui.Red);
            SdkImGui.Row("Device", SystemInfo.deviceModel);
            SdkImGui.Row("OS", SystemInfo.operatingSystem);
            SdkImGui.Row("App", Application.identifier + "  " + Application.version);
            SdkImGui.EndCard();

            SdkImGui.Section("Actions");
            GUILayout.BeginHorizontal();
            if (SdkImGui.LayoutButton(Ads.RemoveAds ? "Bật lại ads" : "Remove ads")) Ads.RemoveAds = !Ads.RemoveAds;
            if (SdkImGui.LayoutButton("Rate popup")) Rate.Ask();
            if (SdkImGui.LayoutButton("Test event")) Analytics.Log("debug_test_event", ("value", 1));
            GUILayout.EndHorizontal();
        }

        private static void DrawAds()
        {
            SdkImGui.BeginCard();
            SdkImGui.Section("State");
            SdkImGui.Flag("Initialized", Ads.IsInitialized);
            SdkImGui.Flag("Enabled", Ads.AdsEnabled);
            float wait = Ads.SecondsUntilInterstitial;
            SdkImGui.Row("Next interstitial", wait <= 0f ? "now" : wait.ToString("0") + "s", wait <= 0f ? SdkImGui.Green : SdkImGui.Orange);
            SdkImGui.EndCard();

            SdkImGui.BeginCard();
            SdkImGui.Section("Formats");
            foreach (AdFormat format in (AdFormat[])System.Enum.GetValues(typeof(AdFormat)))
            {
                IAdsProvider provider = Ads.ProviderFor(format);
                if (provider == null)
                {
                    SdkImGui.Row(format.ToString(), "—", SdkImGui.TextDim);
                    continue;
                }
                bool ready = Ads.IsReady(format);
                string network = provider.Network == AdNetwork.None ? "Fake" : provider.Network.ToString();
                SdkImGui.Row(format.ToString(), $"{network}  ·  {(ready ? "ready" : "loading")}", ready ? SdkImGui.Green : SdkImGui.Orange);
            }
            SdkImGui.EndCard();

            SdkImGui.Section("Show");
            GUILayout.BeginHorizontal();
            if (SdkImGui.LayoutButton("Interstitial", SdkImGui.Accent)) Ads.ShowInterstitial("debug_panel");
            if (SdkImGui.LayoutButton("Rewarded", SdkImGui.Accent)) Ads.ShowRewarded("debug_panel", ok => GLog.Info("Debug rewarded result: " + ok));
            if (SdkImGui.LayoutButton("App Open", SdkImGui.Accent)) Ads.TryShowAppOpen("debug_panel");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (SdkImGui.LayoutButton(Ads.IsBannerVisible ? "Hide banner" : "Show banner"))
            {
                if (Ads.IsBannerVisible) Ads.HideBanner();
                else Ads.ShowBanner();
            }
            if (SdkImGui.LayoutButton("MAX debugger")) Ads.OpenDebugger(AdNetwork.Max);
            if (SdkImGui.LayoutButton("AdMob inspector")) Ads.OpenDebugger(AdNetwork.Admob);
            GUILayout.EndHorizontal();
        }

        private void DrawRemote()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Filter", SdkImGui.Dim, GUILayout.Width(44f));
            filter = GUILayout.TextField(filter ?? "", GUILayout.Height(26f));
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            if (RemoteConfig.All.Count == 0)
            {
                GUILayout.Label("(no values)", SdkImGui.Dim);
                return;
            }
            foreach (KeyValuePair<string, string> pair in RemoteConfig.All)
            {
                if (!string.IsNullOrEmpty(filter) && pair.Key.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                string source = RemoteConfig.SourceOf(pair.Key);
                Color color = source == RemoteConfig.SourceRemote ? SdkImGui.Green : source == RemoteConfig.SourceEditor ? SdkImGui.Orange : SdkImGui.TextDim;
                GUILayout.BeginHorizontal();
                GUILayout.Label(pair.Key, SdkImGui.Label, GUILayout.Width(180f));
                GUILayout.Label(pair.Value, SdkImGui.Mono);
                GUILayout.Label(source, new GUIStyle(SdkImGui.Dim) { normal = { textColor = color }, alignment = TextAnchor.MiddleRight }, GUILayout.Width(60f));
                GUILayout.EndHorizontal();
            }
        }

        private static void DrawLines(List<string> lines, string empty)
        {
            if (lines.Count == 0) GUILayout.Label(empty, SdkImGui.Dim);
            foreach (string line in lines) GUILayout.Label(line, SdkImGui.Mono);
        }

        private static void DrawLog()
        {
            string[] lines = GLog.Recent;
            if (lines.Length == 0) GUILayout.Label("Chưa có log.", SdkImGui.Dim);
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i];
                Color color = line.Length > 9 && line[9] == 'E' ? SdkImGui.Red : line.Length > 9 && line[9] == 'W' ? SdkImGui.Orange : new Color(0.85f, 0.88f, 0.95f);
                GUILayout.Label(line, new GUIStyle(SdkImGui.Mono) { normal = { textColor = color } });
            }
        }
    }
}
