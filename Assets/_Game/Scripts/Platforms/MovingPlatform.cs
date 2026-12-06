using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Nền tảng di chuyển qua các điểm con của <c>ways</c>, chở người chơi và giết người chơi nếu bị kẹp.
    /// Chỉ di chuyển bằng vận tốc của Rigidbody2D Kinematic trong FixedUpdate. Nền tự đăng ký với PlayerMovement;
    /// người chơi chỉ cộng <c>linearVelocity</c> khi đứng trên mặt nền, chạm cạnh bên thì không bị kéo theo.
    /// Trigger chỉ dùng để biết người chơi đang chạm nền cho kiểm tra bị kẹp.
    /// </summary>
    public sealed class MovingPlatform : MonoBehaviour
    {
        private const float ArriveDistance = 0.25f;

        [SerializeField] private float speed;
        [SerializeField] private GameObject ways;
        [SerializeField] private bool stopMoving;
        [SerializeField, AutoRef] private Rigidbody2D rb;

        private Transform[] _wayPoints;
        private int _currentIndex;
        private Vector2 _target;
        private bool _hasStopped;
        private PlayerMovement _player;
        private bool _isPlayerTouching;

        private void Awake()
        {
            Transform root = ways.transform;
            _wayPoints = new Transform[root.childCount];
            for (int i = 0; i < _wayPoints.Length; i++) _wayPoints[i] = root.GetChild(i);
        }

        private void Start()
        {
            _player = GameController.Instance.Player;
            _player.RegisterPlatform(rb);
            transform.position = _wayPoints[0].position;
            rb.position = _wayPoints[0].position;
            _target = _wayPoints[0].position;
        }

        private void FixedUpdate()
        {
            rb.linearVelocity = StepVelocity(Time.fixedDeltaTime);
            if (_isPlayerTouching && _player.IsCrushed()) GameController.Instance.KillPlayer();
        }

        private void OnDestroy()
        {
            if (_player != null) _player.UnregisterPlatform(rb);
        }

        private Vector2 StepVelocity(float deltaTime)
        {
            if (_hasStopped || deltaTime <= 0f) return Vector2.zero;
            Vector2 current = rb.position;
            if (Vector2.Distance(current, _target) < ArriveDistance && !AdvanceWaypoint()) return Vector2.zero;

            Vector2 next = Vector2.MoveTowards(current, _target, speed * deltaTime);
            return (next - current) / deltaTime;
        }

        private bool AdvanceWaypoint()
        {
            _currentIndex++;
            if (_currentIndex >= _wayPoints.Length)
            {
                if (stopMoving)
                {
                    _hasStopped = true;
                    return false;
                }

                _currentIndex = 0;
            }

            _target = _wayPoints[_currentIndex].position;
            return true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _isPlayerTouching = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _isPlayerTouching = false;
        }
    }
}
