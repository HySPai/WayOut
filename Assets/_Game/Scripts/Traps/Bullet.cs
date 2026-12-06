using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Đạn bay thẳng, xoay tròn, giết người chơi khi chạm và vỡ khi chạm Ground (trừ khi <c>breakPlatform</c>).
    /// </summary>
    public sealed class Bullet : MonoBehaviour
    {
        private const float Lifetime = 3f;
        private const float FxLifetime = 1f;

        [SerializeField] private float rotationSpeed;
        [SerializeField] private float speed;
        [SerializeField] private GameObject impactEffectPrefab;
        [SerializeField] private bool breakPlatform;

        private Vector2 _direction;

        private void Start() => Destroy(gameObject, Lifetime);

        public void SetDirection(Vector2 direction) => _direction = direction.normalized;

        private void Update()
        {
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
            transform.Translate(_direction * (speed * Time.deltaTime), Space.World);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                GameController.Instance.KillPlayer();
                Destroy(gameObject);
            }
            else if (!breakPlatform && other.CompareTag("Ground"))
            {
                GameController.Instance.Spawn(impactEffectPrefab, transform.position, transform.rotation, FxLifetime);
                Destroy(gameObject);
            }
        }
    }
}
