using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace YuHy.GameSdk
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameSdkRunner : MonoBehaviour
    {
        private readonly List<Action> guiLayers = new List<Action>();

        public static GameSdkRunner Instance { get; private set; }

        public static bool IsAlive => Instance != null;

        public event Action<bool> PauseChanged;

        internal static GameSdkRunner Create()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[GameSdk]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameSdkRunner>();
            return Instance;
        }

        public static async Task DelayRealtime(float seconds)
        {
            GameSdkRunner runner = Instance;
            if (runner == null) throw new OperationCanceledException();
            CancellationToken token = runner.destroyCancellationToken;
            await Task.Delay(TimeSpan.FromSeconds(Mathf.Max(0f, seconds)), token);
            if (Instance == null) throw new OperationCanceledException();
        }

        public void AddGuiLayer(Action layer)
        {
            if (layer != null && !guiLayers.Contains(layer)) guiLayers.Add(layer);
        }

        public void RemoveGuiLayer(Action layer) => guiLayers.Remove(layer);

        private void Update() => MainThread.Drain();

        private void OnApplicationPause(bool paused) => PauseChanged?.Invoke(paused);

        private void OnGUI()
        {
            for (int i = 0; i < guiLayers.Count; i++)
            {
                try
                {
                    guiLayers[i]();
                }
                catch (Exception e)
                {
                    GLog.Exception(e);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
