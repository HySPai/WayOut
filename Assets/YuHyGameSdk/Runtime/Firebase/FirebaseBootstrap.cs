#if GSDK_FIREBASE_ANALYTICS || GSDK_FIREBASE_REMOTE_CONFIG || GSDK_FIREBASE_CRASHLYTICS
using System;
using System.Threading.Tasks;
using Firebase;

namespace YuHy.GameSdk
{
    internal static class FirebaseBootstrap
    {
        public static async Task<bool> InitializeAsync()
        {
            try
            {
                DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status == DependencyStatus.Available)
                {
                    GLog.Info("Firebase ready.");
                    return true;
                }
                GLog.Error("Firebase dependencies not available: " + status);
            }
            catch (Exception e)
            {
                GLog.Exception(e);
            }
            return false;
        }
    }
}
#endif
