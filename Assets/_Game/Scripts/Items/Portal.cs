using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Cổng dịch chuyển: hút người chơi vào tâm (DOTween), đưa tới <c>destination</c> rồi thả ra.
    /// </summary>
    public sealed class Portal : MonoBehaviour
    {
        private const float PhaseSeconds = 0.5f;
        private const float MinEnterDistance = 0.3f;

        [SerializeField] private Transform destination;

        private bool _isTeleporting;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isTeleporting || !other.CompareTag("Player")) return;
            PlayerMovement player = GameController.Instance.Player;
            if (Vector2.Distance(player.transform.position, transform.position) > MinEnterDistance) TeleportAsync(player).Forget();
        }

        private async UniTaskVoid TeleportAsync(PlayerMovement player)
        {
            _isTeleporting = true;
            Rigidbody2D body = player.Rigidbody;
            Animator animator = player.AnimHandler.Animator;
            Transform target = player.transform;
            var token = destroyCancellationToken;

            body.simulated = false;
            animator.Play("Portal In");
            Tween pull = target.DOMove(transform.position, PhaseSeconds).SetEase(Ease.OutQuad);
            bool completed = false;

            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(PhaseSeconds), cancellationToken: token);
                pull.Kill();
                target.position = destination.position;
                body.linearVelocity = Vector2.zero;
                animator.Play("Portal Out");
                await UniTask.Delay(TimeSpan.FromSeconds(PhaseSeconds), cancellationToken: token);
                completed = true;
            }
            catch (OperationCanceledException)
            {
                pull.Kill();
            }
            finally
            {
                if (body != null) body.simulated = true;
                if (!completed && animator != null)
                {
                    animator.Rebind();
                    animator.Update(0f);
                }

                _isTeleporting = false;
            }
        }
    }
}
