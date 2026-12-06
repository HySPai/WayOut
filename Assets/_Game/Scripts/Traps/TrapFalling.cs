using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Bẫy rơi: chờ <c>delayBeforeMoving</c> giây rồi rơi, vỡ khi chạm Ground, giết người chơi khi chạm.
    /// </summary>
    public sealed class TrapFalling : MonoBehaviour
    {
        private const float Lifetime = 10f;
        private const float FxLifetime = 1f;
        private const float GroundProbe = 0.1f;

        [SerializeField] private float speed;
        [SerializeField] private float delayBeforeMoving;
        [SerializeField] private GameObject impactEffectPrefab;
        [SerializeField] private Transform impactPoint;

        private bool _canMove;

        private void Start()
        {
            Destroy(gameObject, Lifetime);
            EnableMovementAsync().Forget();
        }

        private async UniTaskVoid EnableMovementAsync()
        {
            if (await UniTask.Delay(TimeSpan.FromSeconds(delayBeforeMoving), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
            _canMove = true;
        }

        private void Update()
        {
            if (!_canMove) return;
            transform.Translate(Vector2.up * (speed * Time.deltaTime));
            RaycastHit2D hit = Physics2D.Raycast(impactPoint.position, Vector2.down, GroundProbe);
            if (hit.collider == null || !hit.collider.CompareTag("Ground")) return;
            GameController.Instance.Spawn(impactEffectPrefab, impactPoint.position, impactPoint.rotation, FxLifetime);
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            GameController.Instance.KillPlayer();
            Destroy(gameObject);
        }
    }
}
