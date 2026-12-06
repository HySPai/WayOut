using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Lò xo: người chơi chạm vào được hồi lượt nhảy và bật cao gấp 1.5 lần.
    /// </summary>
    public sealed class SpringBuff : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerMovement player = GameController.Instance.Player;
            player.ResetJumps();
            player.JumpBuff();
        }
    }
}
