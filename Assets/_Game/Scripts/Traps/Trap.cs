using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Bẫy cơ bản: người chơi chạm vào là chết.
    /// </summary>
    public class Trap : MonoBehaviour
    {
        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) GameController.Instance.KillPlayer();
        }
    }
}
