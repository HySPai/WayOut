using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Súng xoay theo người chơi và bắn đạn mỗi <c>fireInterval</c> giây.
    /// </summary>
    public sealed class TurretGun : MonoBehaviour
    {
        private const float ShakeSeconds = 0.3f;
        private const float FxLifetime = 1f;

        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float speedRotate;
        [SerializeField] private float fireInterval;
        [SerializeField] private GameObject fireEffectPrefab;
        [SerializeField] private AnimationCurve curve;
        [SerializeField] private bool noShake;

        private Transform _player;
        private float _nextFireTime;

        private void Start()
        {
            _player = GameController.Instance.Player.transform;
            _nextFireTime = Time.time;
        }

        private void Update()
        {
            Vector2 direction = _player.position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.AngleAxis(angle, Vector3.forward), speedRotate * Time.deltaTime);

            if (Time.time < _nextFireTime) return;
            _nextFireTime = Time.time + fireInterval;
            Fire();
        }

        private void Fire()
        {
            if (bulletPrefab == null || firePoint == null) return;
            GameController game = GameController.Instance;
            if (!noShake) game.Shake(ShakeSeconds, curve);
            game.Spawn(fireEffectPrefab, firePoint.position, firePoint.rotation, FxLifetime);
            game.Spawn(bulletPrefab, firePoint.position, firePoint.rotation).SetDirection(firePoint.right);
        }
    }
}
