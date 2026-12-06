using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Khi người chơi vượt qua vị trí x của bẫy, sinh <c>objectSpawn</c> tại <c>pointInstantiateTrap</c> (một lần).
    /// </summary>
    public sealed class SurpriseTrap : MonoBehaviour
    {
        [SerializeField] private float size = 5f;
        [SerializeField] private GameObject objectSpawn;
        [SerializeField] private Transform pointInstantiateTrap;

        private Transform _player;
        private bool _hasTriggered;

        private void Start() => _player = GameController.Instance.Player.transform;

        private void Update()
        {
            if (_hasTriggered || _player.position.x <= transform.position.x) return;
            _hasTriggered = true;
            GameController.Instance.Spawn(objectSpawn, pointInstantiateTrap.position, pointInstantiateTrap.rotation);
            enabled = false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * size);
        }
    }
}
