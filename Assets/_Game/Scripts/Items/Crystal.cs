using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Pha lê: khi người chơi đứng trong vùng và bấm nhảy, hồi lại số lần nhảy rồi biến mất trong <c>timeReset</c> giây.
    /// GameController.PressJump gọi <see cref="PerformJump"/> cho mọi pha lê có người chơi trong vùng.
    /// </summary>
    public sealed class Crystal : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private static readonly int ClickHash = Animator.StringToHash("playerClick");
        private static readonly int InZoneHash = Animator.StringToHash("playerInZone");
        private static readonly int ResetHash = Animator.StringToHash("reset");
        private const float HideDelaySeconds = 1f;

        [SerializeField] private float timeReset;
        [SerializeField] private Animator animator;

        private bool _playerInZone;
        private bool _playerClick;
        private bool _reset;
        private bool _isUsed;

        public bool PlayerInZone => _playerInZone;

        private void OnEnable()
        {
            if (GameController.HasInstance) GameController.Instance.RegisterCrystal(this);
            ApplyAnimator();
        }

        private void OnDisable()
        {
            _playerInZone = false;
            if (GameController.HasInstance) GameController.Instance.UnregisterCrystal(this);
        }

        public void PerformJump()
        {
            if (_isUsed) return;
            PlayerMovement player = GameController.Instance.Player;
            player.ResetJumps();
            player.OnJumpInput();
            _playerClick = true;
            _reset = false;
            ApplyAnimator();
            UseAsync().Forget();
        }

        private async UniTaskVoid UseAsync()
        {
            _isUsed = true;
            var token = destroyCancellationToken;
            if (await UniTask.Delay(TimeSpan.FromSeconds(HideDelaySeconds), cancellationToken: token).SuppressCancellationThrow()) return;
            gameObject.SetActive(false);
            if (await UniTask.Delay(TimeSpan.FromSeconds(timeReset), cancellationToken: token).SuppressCancellationThrow()) return;
            _playerClick = false;
            _reset = true;
            _isUsed = false;
            gameObject.SetActive(true);
        }

        private void ApplyAnimator()
        {
            animator.SetBool(ClickHash, _playerClick);
            animator.SetBool(InZoneHash, _playerInZone);
            animator.SetBool(ResetHash, _reset);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInZone = true;
            ApplyAnimator();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInZone = false;
            ApplyAnimator();
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (animator != null) return;
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>(true);
            if (sprite != null) animator = sprite.GetComponent<Animator>();
        }
#endif
    }
}
