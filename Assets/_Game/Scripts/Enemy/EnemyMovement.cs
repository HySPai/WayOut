using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WayOut
{
    /// <summary>
    /// Kẻ địch tuần tra, quay đầu khi gặp tường/vực, phát hiện người chơi bằng tia nhìn rồi đuổi theo.
    /// Raycast tầm nhìn chạy một lần mỗi FixedUpdate và dùng lại kết quả, không cấp phát bộ nhớ.
    /// </summary>
    public sealed class EnemyMovement : MonoBehaviour
    {
        private const int MaxSightHits = 8;

        public EnemyData enemyData;

        [Header("Components")]
        [SerializeField, AutoRef] private Rigidbody2D rb;
        [SerializeField, AutoRef] private EnemyAnimator enemyAnimator;

        [Header("Check")]
        [SerializeField] private Transform wallGroundRight;
        [SerializeField] private Transform checkGroundRight;
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Transform firePoint;

        [Header("Layer")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private LayerMask detectionLayer;

        [Header("Detection")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private SpriteRenderer[] indicatorRenderers;
        [SerializeField] private float vectorY;

        [Header("Size")]
        [SerializeField] private Vector2 wallCheckSize;
        [SerializeField] private Vector2 groundCheckSize;

        private readonly RaycastHit2D[] _sightHits = new RaycastHit2D[MaxSightHits];
        private ContactFilter2D _sightFilter;
        private Transform _player;
        private bool _isWaiting;
        private bool _isGround = true;
        private bool _playerInSight;
        private float _timeSinceLostSight;
        private float _detectionProgress;
        private float _detectionTimeout;
        private bool _hasKilledPlayer;

        public Rigidbody2D RB => rb;
        public bool isMovingRight { get; private set; } = true;
        public bool playerDetected { get; private set; }
        public float DetectionProgress => _detectionProgress;

        /// <summary>
        /// Mức phát hiện chuẩn hoá về [0, 1] theo <c>enemyData.detectionThreshold</c>.
        /// </summary>
        public float DetectionProgressNormalized =>
            enemyData.detectionThreshold > 0f ? Mathf.Clamp01(_detectionProgress / enemyData.detectionThreshold) : (playerDetected ? 1f : 0f);

        private void Start()
        {
            _player = GameController.Instance.Player.transform;
            _sightFilter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
            _sightFilter.SetLayerMask(detectionLayer);
            RandomFlipLoopAsync(destroyCancellationToken).Forget();
        }

        private void Update()
        {
            _isGround = Physics2D.OverlapBox(groundCheck.position, wallCheckSize, 0f, groundLayer);
            UpdateDetection();
            UpdateIndicators();
        }

        private void FixedUpdate()
        {
            Vector3 beamEnd = CastSight();

            if (!_isWaiting)
            {
                if (!playerDetected && _playerInSight)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                else if (playerDetected)
                {
                    if (_player.position.y > transform.position.y + vectorY) MoveForward(enemyData.runDetected);
                    else ChasePlayer();
                }
                else if (_timeSinceLostSight < enemyData.timeMoveNext)
                {
                    _timeSinceLostSight += Time.fixedDeltaTime;
                    rb.linearVelocity = Vector2.zero;
                }
                else
                {
                    MoveForward(enemyData.runMaxSpeed);
                    if (IsHittingWall() || !IsGroundAhead()) WaitAndFlipAsync(destroyCancellationToken).Forget();
                }
            }

            lineRenderer.SetPosition(0, firePoint.position);
            lineRenderer.SetPosition(1, beamEnd);
        }

        private Vector3 CastSight()
        {
            Vector2 origin = firePoint.position;
            Vector2 direction = firePoint.right;
            float distance = enemyData.detectionDistance;
            int count = Physics2D.Raycast(origin, direction, _sightFilter, _sightHits, distance);

            Vector3 beamEnd = origin + direction * distance;
            bool beamSet = false;
            bool playerAhead = isMovingRight ? _player.position.x > transform.position.x : _player.position.x < transform.position.x;
            _playerInSight = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = _sightHits[i];
                bool isPlayer = hit.transform == _player;
                if (!beamSet && !isPlayer)
                {
                    beamEnd = hit.point;
                    beamSet = true;
                }

                if (isPlayer && playerAhead)
                {
                    _playerInSight = true;
                    break;
                }

                if (((1 << hit.collider.gameObject.layer) & groundLayer) != 0) break;
            }

            return beamEnd;
        }

        private void MoveForward(float speed)
        {
            rb.linearVelocity = new Vector2((isMovingRight ? 1f : -1f) * speed, rb.linearVelocity.y);
        }

        private void ChasePlayer()
        {
            float direction = _player.position.x > transform.position.x ? 1f : -1f;
            if ((direction > 0f) != isMovingRight) Flip();
            rb.linearVelocity = new Vector2(direction * enemyData.runDetected, rb.linearVelocity.y);
        }

        private bool IsHittingWall() => Physics2D.OverlapBox(wallGroundRight.position, wallCheckSize, 0f, groundLayer);

        private bool IsGroundAhead() => Physics2D.OverlapBox(checkGroundRight.position, groundCheckSize, 0f, groundLayer);

        private void UpdateDetection()
        {
            if (_playerInSight)
            {
                _timeSinceLostSight = 0f;
                _detectionTimeout = 0f;
                float distance = Vector2.Distance(transform.position, _player.position);
                float closeness = Mathf.Clamp01((enemyData.detectionDistance - distance) / enemyData.detectionDistance);
                _detectionProgress += Time.deltaTime * closeness;
                if (_detectionProgress >= enemyData.detectionThreshold)
                {
                    playerDetected = true;
                    _detectionProgress = enemyData.detectionThreshold;
                }

                return;
            }

            _detectionTimeout += Time.deltaTime;
            _detectionProgress = Mathf.Max(0f, _detectionProgress - Time.deltaTime * enemyData.detectionDecreaseSpeed);
            if (_detectionTimeout >= enemyData.detectionCooldown) playerDetected = false;
        }

        private void UpdateIndicators()
        {
            Color color = playerDetected
                ? enemyData.endColor
                : Color.Lerp(enemyData.startColor, enemyData.endColor, DetectionProgressNormalized);
            foreach (SpriteRenderer indicator in indicatorRenderers) indicator.color = color;
        }

        private async UniTaskVoid WaitAndFlipAsync(CancellationToken token)
        {
            if (_isWaiting) return;
            if (!_isGround)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                return;
            }

            _isWaiting = true;
            rb.bodyType = RigidbodyType2D.Static;
            bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(enemyData.waitTime), cancellationToken: token).SuppressCancellationThrow();
            if (cancelled) return;
            rb.bodyType = RigidbodyType2D.Dynamic;
            Flip();
            _isWaiting = false;
        }

        private async UniTaskVoid RandomFlipLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                float wait = Random.Range(enemyData.minFlipTime, enemyData.maxFlipTime);
                if (await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: token).SuppressCancellationThrow()) return;
                if (!_isWaiting && !playerDetected) WaitAndFlipAsync(token).Forget();
            }
        }

        private void Flip()
        {
            isMovingRight = !isMovingRight;
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
            firePoint.localRotation = Quaternion.Euler(0f, isMovingRight ? 0f : 180f, 0f);
            MoveForward(enemyData.runMaxSpeed);
            enemyAnimator.StartedFlipping = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryKillPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => TryKillPlayer(other);

        private void TryKillPlayer(Collider2D other)
        {
            if (_hasKilledPlayer || !playerDetected || !other.CompareTag("Player")) return;
            _hasKilledPlayer = true;
            GameController.Instance.KillPlayer();
        }

        private void OnDrawGizmosSelected()
        {
            if (wallGroundRight == null || checkGroundRight == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(wallGroundRight.position, wallCheckSize);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(checkGroundRight.position, groundCheckSize);
        }
    }
}
