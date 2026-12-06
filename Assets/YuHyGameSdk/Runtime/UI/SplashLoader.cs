using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YuHy.GameSdk
{
    public sealed class SplashLoader : MonoBehaviour
    {
        [SerializeField] private string nextScene = "Game";
        [SerializeField] private Image progressFill;
        [SerializeField] private Text progressLabel;
        [SerializeField] private float minDuration = 2f;
        [SerializeField] private float maxWaitForSdk = 10f;
        [SerializeField] private bool showAppOpenAd = true;
        [SerializeField] private float maxWaitForAppOpen = 4f;

        public event Action<float> ProgressChanged;

        private async void Start()
        {
            try
            {
                await RunAsync();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                GLog.Exception(e);
            }
        }

        private async Awaitable RunAsync()
        {
            float start = Time.realtimeSinceStartup;
            AsyncOperation load = SceneManager.LoadSceneAsync(nextScene);
            if (load == null)
            {
                GLog.Error($"SplashLoader: scene '{nextScene}' is not in Build Settings.");
                return;
            }
            load.allowSceneActivation = false;

            while (true)
            {
                float elapsed = Time.realtimeSinceStartup - start;
                bool sdkDone = GameSdk.IsReady || elapsed >= maxWaitForSdk;
                float sceneProgress = Mathf.Clamp01(load.progress / 0.9f);
                float timeProgress = minDuration > 0f ? Mathf.Clamp01(elapsed / minDuration) : 1f;
                float progress = Mathf.Min(sceneProgress, timeProgress, sdkDone ? 1f : 0.9f);
                SetProgress(progress);
                if (sdkDone && load.progress >= 0.9f && elapsed >= minDuration) break;
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            if (showAppOpenAd && !Ads.RemoveAds)
            {
                float waitStart = Time.realtimeSinceStartup;
                while (!Ads.IsReady(AdFormat.AppOpen) && Time.realtimeSinceStartup - waitStart < maxWaitForAppOpen)
                    await Awaitable.NextFrameAsync(destroyCancellationToken);

                var closed = new AwaitableCompletionSource();
                if (Ads.TryShowAppOpen("splash", () => closed.TrySetResult())) await closed.Awaitable;
            }

            SetProgress(1f);
            load.allowSceneActivation = true;
        }

        private void SetProgress(float value)
        {
            if (progressFill != null) progressFill.fillAmount = value;
            if (progressLabel != null) progressLabel.text = Mathf.RoundToInt(value * 100f) + "%";
            ProgressChanged?.Invoke(value);
        }
    }
}
