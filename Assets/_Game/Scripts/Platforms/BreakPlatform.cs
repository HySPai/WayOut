using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Nền tảng vỡ sau <c>timeToBreak</c> giây kể từ khi người chơi chạm vào.
    /// </summary>
    public sealed class BreakPlatform : MonoBehaviour
    {
        private const float FxLifetime = 2f;

        [SerializeField] private GameObject fxBreak;
        [SerializeField] private float timeToBreak;

        private bool _isBreaking;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isBreaking || !other.CompareTag("Player")) return;
            BreakAsync().Forget();
        }

        private async UniTaskVoid BreakAsync()
        {
            _isBreaking = true;
            if (await UniTask.Delay(TimeSpan.FromSeconds(timeToBreak), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
            GameController.Instance.Spawn(fxBreak, transform.position, transform.rotation, FxLifetime);
            Destroy(gameObject);
        }
    }
}
