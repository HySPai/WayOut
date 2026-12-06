using UnityEngine;

namespace WayOut
{
    public sealed class DeadZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) GameController.Instance.KillPlayer();
        }
    }
}
