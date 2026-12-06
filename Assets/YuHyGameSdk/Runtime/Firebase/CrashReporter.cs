using System;
#if GSDK_FIREBASE_CRASHLYTICS
using Firebase.Crashlytics;
#endif

namespace YuHy.GameSdk
{
    public static class CrashReporter
    {
        public static bool IsActive { get; private set; }

        internal static void Initialize(GameSdkConfig config)
        {
#if GSDK_FIREBASE_CRASHLYTICS
            Crashlytics.ReportUncaughtExceptionsAsFatal = config.crashlyticsUncaughtAsFatal;
            Crashlytics.SetCustomKey("gsdk_version", GameSdk.Version);
            GLog.Logged += (level, message) =>
            {
                if (level >= SdkLogLevel.Warning) Crashlytics.Log(level + ": " + message);
            };
            IsActive = true;
            GLog.Info("Crashlytics ready.");
#endif
        }

        public static void Log(string message)
        {
#if GSDK_FIREBASE_CRASHLYTICS
            if (IsActive) Crashlytics.Log(message);
#endif
        }

        public static void SetKey(string key, string value)
        {
#if GSDK_FIREBASE_CRASHLYTICS
            if (IsActive) Crashlytics.SetCustomKey(key, value);
#endif
        }

        public static void SetUserId(string userId)
        {
#if GSDK_FIREBASE_CRASHLYTICS
            if (IsActive) Crashlytics.SetUserId(userId);
#endif
        }

        public static void RecordException(Exception exception)
        {
            if (exception == null) return;
#if GSDK_FIREBASE_CRASHLYTICS
            if (IsActive) Crashlytics.LogException(exception);
#endif
        }
    }
}
