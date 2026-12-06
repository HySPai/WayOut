#if GSDK_FIREBASE_REMOTE_CONFIG
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using UnityEngine;

namespace YuHy.GameSdk
{
    internal static class FirebaseRemoteSource
    {
        public static async Task FetchAsync(GameSdkConfig config)
        {
            FirebaseRemoteConfig remote = FirebaseRemoteConfig.DefaultInstance;
            try
            {
                var defaults = new Dictionary<string, object>();
                if (config.remoteDefaults != null)
                    foreach (RemoteDefault entry in config.remoteDefaults)
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.key))
                            defaults[entry.key.Trim()] = entry.value ?? "";
                await remote.SetDefaultsAsync(defaults);

                ulong interval = Debug.isDebugBuild ? 0UL : (ulong)(Mathf.Max(0f, config.remoteFetchIntervalMinutes) * 60000f);
                await remote.SetConfigSettingsAsync(new ConfigSettings
                {
                    MinimumFetchIntervalInMilliseconds = interval,
                    FetchTimeoutInMilliseconds = (ulong)(Mathf.Max(1f, config.remoteFetchTimeoutSeconds) * 1000f),
                });

                await remote.FetchAndActivateAsync();
            }
            catch (Exception e)
            {
                GLog.Warning("Remote Config fetch failed, using cached/default values: " + e.Message);
            }

            Pull(remote);

            if (config.remoteRealtimeUpdates) remote.OnConfigUpdateListener += OnConfigUpdated;
        }

        private static void OnConfigUpdated(object sender, ConfigUpdateEventArgs args)
        {
            if (args.Error != RemoteConfigError.None)
            {
                GLog.Warning("Remote Config realtime error: " + args.Error);
                return;
            }
            FirebaseRemoteConfig remote = FirebaseRemoteConfig.DefaultInstance;
            remote.ActivateAsync().ContinueWithOnMainThread(_ => Pull(remote));
        }

        private static void Pull(FirebaseRemoteConfig remote)
        {
            List<KeyValuePair<string, string>> values = remote.AllValues
                .Where(pair => pair.Value.Source == ValueSource.RemoteValue)
                .Select(pair => new KeyValuePair<string, string>(pair.Key, pair.Value.StringValue))
                .ToList();
            MainThread.Run(() => RemoteConfig.ApplyRemote(values));
        }
    }
}
#endif
