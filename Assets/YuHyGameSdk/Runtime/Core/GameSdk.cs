#if GSDK_FIREBASE_ANALYTICS || GSDK_FIREBASE_REMOTE_CONFIG || GSDK_FIREBASE_CRASHLYTICS
#define GSDK_FIREBASE
#endif
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class GameSdk
    {
        public const string Version = "0.2.0";

        private const string SessionKey = "gsdk_session_count";
        private const string FirstOpenKey = "gsdk_first_open_utc";

        private static AwaitableCompletionSource readySource = new AwaitableCompletionSource();
        private static bool readyAwaited;

        public static GameSdkConfig Config { get; private set; }
        public static bool IsInitializing { get; private set; }
        public static bool IsReady { get; private set; }
        public static bool IsFirebaseAvailable { get; internal set; }
        public static int SessionCount { get; private set; }
        public static DateTime FirstOpenUtc { get; private set; }
        public static int DaysSinceInstall => Math.Max(0, (int)(DateTime.UtcNow - FirstOpenUtc).TotalDays);
        public static bool IsFirstSession => SessionCount <= 1;

        public static event Action Ready;

        public static string[] CompiledModules
        {
            get
            {
                var modules = new List<string>();
#if GSDK_MAX
                modules.Add("MAX");
#endif
#if GSDK_ADMOB
                modules.Add("AdMob");
#endif
#if GSDK_FIREBASE_ANALYTICS
                modules.Add("Firebase Analytics");
#endif
#if GSDK_FIREBASE_REMOTE_CONFIG
                modules.Add("Firebase Remote Config");
#endif
#if GSDK_FIREBASE_CRASHLYTICS
                modules.Add("Firebase Crashlytics");
#endif
#if GSDK_ADJUST
                modules.Add("Adjust");
#endif
                return modules.ToArray();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            readySource = new AwaitableCompletionSource();
            readyAwaited = false;
            Config = null;
            IsInitializing = false;
            IsReady = false;
            IsFirebaseAvailable = false;
            Ready = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            GameSdkConfig config = LoadConfig();
            if (config.autoInitialize) Initialize(config);
        }

        public static GameSdkConfig LoadConfig()
        {
            if (Config != null) return Config;
            GameSdkConfig config = Resources.Load<GameSdkConfig>(GameSdkConfig.ResourcePath);
            if (config != null) return config;
            Debug.LogWarning(GLog.Tag + "Resources/GameSdkConfig not found, using defaults. Open Tools > YuHy GameSdk > Manager to create it.");
            config = ScriptableObject.CreateInstance<GameSdkConfig>();
            config.adsEnabled = false;
            config.showPrivacyPopup = false;
            return config;
        }

        public static void Initialize(GameSdkConfig config = null)
        {
            if (IsInitializing || IsReady) return;
            IsInitializing = true;
            Config = config != null ? config : LoadConfig();
            RunInitialization();
        }

        public static Awaitable WaitUntilReadyAsync()
        {
            if (readyAwaited)
            {
                var single = new AwaitableCompletionSource();
                if (IsReady) single.SetResult();
                else Ready += () => single.TrySetResult();
                return single.Awaitable;
            }
            readyAwaited = true;
            return readySource.Awaitable;
        }

        private static async void RunInitialization()
        {
            try
            {
                await InitializeAsync();
            }
            catch (Exception e)
            {
                GLog.Exception(e);
            }
            finally
            {
                IsInitializing = false;
                IsReady = true;
                readySource.TrySetResult();
                GLog.Info($"Ready (v{Version}, modules: {string.Join(", ", CompiledModules)})");
                Ready?.Invoke();
            }
        }

        private static async Awaitable InitializeAsync()
        {
            MainThread.Capture();
            GLog.Level = Config.logLevel;
            GameSdkRunner.Create();
            TrackSession();
            RemoteConfig.LoadDefaults(Config);
            DebugPanel.Install(Config);

            if (Config.logEventsToConsole) Analytics.AddSink(new ConsoleAnalyticsSink());
#if GSDK_ADJUST
            Analytics.AddSink(new AdjustAnalyticsSink(Config));
#endif

            Task remoteFetch = Task.CompletedTask;
#if GSDK_FIREBASE
            IsFirebaseAvailable = await FirebaseBootstrap.InitializeAsync();
            if (IsFirebaseAvailable)
            {
#if GSDK_FIREBASE_CRASHLYTICS
                CrashReporter.Initialize(Config);
#endif
#if GSDK_FIREBASE_ANALYTICS
                Analytics.AddSink(new FirebaseAnalyticsSink(Config));
#endif
#if GSDK_FIREBASE_REMOTE_CONFIG
                remoteFetch = FirebaseRemoteSource.FetchAsync(Config);
#endif
            }
#endif
            Analytics.SetUserProperty("gsdk_version", Version);
            Analytics.MarkReady();

            NoInternetGuard.Start(Config);
            await PrivacyFlow.RunAsync(Config);
            await ConsentFlow.RunAsync(Config);
            await Task.WhenAny(remoteFetch, Task.Delay(TimeSpan.FromSeconds(Mathf.Max(0.1f, Config.remoteFetchTimeoutSeconds))));

            Ads.Initialize(Config);
        }

        private static void TrackSession()
        {
            SessionCount = PlayerPrefs.GetInt(SessionKey, 0) + 1;
            PlayerPrefs.SetInt(SessionKey, SessionCount);

            string stored = PlayerPrefs.GetString(FirstOpenKey, "");
            if (long.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks) && ticks > 0)
            {
                FirstOpenUtc = new DateTime(ticks, DateTimeKind.Utc);
            }
            else
            {
                FirstOpenUtc = DateTime.UtcNow;
                PlayerPrefs.SetString(FirstOpenKey, FirstOpenUtc.Ticks.ToString(CultureInfo.InvariantCulture));
            }
            PlayerPrefs.Save();
        }
    }
}
