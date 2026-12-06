using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace WayOut
{
    /// <summary>
    /// Di chuyển platformer của người chơi: chạy có gia tốc, nhảy nhiều lần, coyote time, input buffer, jump cut.
    /// Input ngang: bàn phím nếu đang bấm, ngược lại lấy trục cảm ứng do <see cref="TouchJoystick"/> đẩy vào qua <see cref="SetMoveAxis"/>.
    /// Nhảy bằng cảm ứng/bàn phím đi qua GameController.PressJump/ReleaseJump.
    /// Nền di động chỉ chở khi người chơi đứng trên mặt nền (vùng ground check dưới chân chạm nền đã đăng ký).
    /// </summary>
    public sealed class PlayerMovement : MonoBehaviour
    {
        private const float FreezeSecondsOnLoad = 0.5f;
        private const float LandThreshold = -0.1f;
        private const float InputDeadZone = 0.01f;
        private const float CrushCheckRadius = 0.1f;
        private const float SpringJumpMultiplier = 1.5f;
        private const int FeetHitCapacity = 8;
        private const int PlatformCapacity = 4;

        [FormerlySerializedAs("Data")]
        [SerializeField] private PlayerData data;

        [Header("Components")]
        [SerializeField, AutoRef] private Rigidbody2D rb;
        [SerializeField, AutoRef] private Collider2D bodyCollider;
        [SerializeField, AutoRef] private PlayerAnimator animHandler;

        [Header("Checks")]
        [SerializeField] private Transform _groundCheckPoint;
        [SerializeField] private Vector2 _groundCheckSize = new Vector2(0.49f, 0.03f);
        [Space(5)]
        [SerializeField] private Transform _frontWallCheckPoint;
        [SerializeField] private Transform _backWallCheckPoint;
        [SerializeField] private Vector2 _wallCheckSize = new Vector2(0.5f, 1f);

        [Header("Layers")]
        [SerializeField] private LayerMask _groundLayer;

        private readonly List<Rigidbody2D> _platforms = new List<Rigidbody2D>(PlatformCapacity);
        private readonly Collider2D[] _feetHits = new Collider2D[FeetHitCapacity];
        private ContactFilter2D _groundFilter;
        private Vector2 _moveInput;
        private float _touchAxis;
        private bool _isJumpCut;
        private bool _isJumpFalling;
        private int _jumpsLeft;
        private float _freezeTimeRemaining;
        private Rigidbody2D _carrier;

        /// <summary>
        /// Phát khi input di chuyển bị xoá (load/respawn level, app pause, mất focus). UI cảm ứng nghe để tự nhả.
        /// Ví dụ: <c>player.MoveInputReset += joystick.ForceRelease;</c>
        /// </summary>
        public event Action MoveInputReset;

        public PlayerData Data
        {
            get => data;
            set
            {
                if (value == null) return;
                data = value;
                rb.gravityScale = data.gravityScale;
            }
        }

        public Rigidbody2D Rigidbody => rb;
        public PlayerAnimator AnimHandler => animHandler;
        public bool IsFacingRight { get; private set; } = true;
        public bool IsJumping { get; private set; }
        public bool IsFrozen => _freezeTimeRemaining > 0f;
        public bool IsOnPlatform => _carrier != null;
        public float TouchAxis => _touchAxis;
        public float LastOnGroundTime { get; private set; }
        public float LastPressedJumpTime { get; private set; }

        private void Awake()
        {
            _groundFilter = new ContactFilter2D();
            _groundFilter.SetLayerMask(_groundLayer);
            _groundFilter.useTriggers = false;
        }

        private void Start() => rb.gravityScale = data.gravityScale;

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetMoveInput();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetMoveInput();
        }

        private void Update()
        {
            LastOnGroundTime -= Time.deltaTime;
            LastPressedJumpTime -= Time.deltaTime;

            if (_freezeTimeRemaining > 0f)
            {
                _freezeTimeRemaining -= Time.deltaTime;
                rb.linearVelocity = Vector2.zero;
                _moveInput.x = 0f;
                return;
            }

            ReadInput();
            CheckGround();
            UpdateJump();
            UpdateGravity();
        }

        private void FixedUpdate()
        {
            if (_freezeTimeRemaining > 0f) return;
            UpdateCarrier();
            Run();
        }

        public void OnLoadLevel()
        {
            _freezeTimeRemaining = FreezeSecondsOnLoad;
            _carrier = null;
            IsJumping = false;
            _isJumpCut = false;
            _isJumpFalling = false;
            LastPressedJumpTime = 0f;
            rb.linearVelocity = Vector2.zero;
            ResetMoveInput();
        }

        public void OnJumpInput() => LastPressedJumpTime = data.jumpInputBufferTime;

        public void OnJumpUpInput()
        {
            if (CanJumpCut()) _isJumpCut = true;
        }

        /// <summary>
        /// Đặt trục ngang từ input cảm ứng, -1..1 (đã qua dead zone). Bàn phím được ưu tiên nếu đang bấm.
        /// Ví dụ: <c>GameController.Instance.Player.SetMoveAxis(0.6f);</c>
        /// </summary>
        public void SetMoveAxis(float axis) => _touchAxis = Mathf.Clamp(axis, -1f, 1f);

        /// <summary>
        /// Đăng ký Rigidbody2D của nền di động; chỉ chở khi người chơi đứng trên nó. Gọi khi nền sinh ra, huỷ đăng ký khi nền bị huỷ.
        /// Ví dụ: <c>player.RegisterPlatform(rb);</c>
        /// </summary>
        public void RegisterPlatform(Rigidbody2D platform)
        {
            if (platform != null && !_platforms.Contains(platform)) _platforms.Add(platform);
        }

        /// <summary>
        /// Huỷ đăng ký nền di động đã đăng ký bằng <see cref="RegisterPlatform"/>.
        /// </summary>
        public void UnregisterPlatform(Rigidbody2D platform)
        {
            _platforms.Remove(platform);
            if (_carrier == platform) _carrier = null;
        }

        public void ResetJumps()
        {
            LastOnGroundTime = data.coyoteTime;
            _jumpsLeft = data.jumpAmount;
            IsJumping = false;
            _isJumpFalling = false;
            _isJumpCut = false;
        }

        public void Jump() => ApplyJump(data.jumpForce);

        public void JumpBuff()
        {
            IsJumping = true;
            _isJumpCut = false;
            _isJumpFalling = false;
            ApplyJump(data.jumpForce * SpringJumpMultiplier);
        }

        public void OnSpringJump(float force)
        {
            IsJumping = true;
            _isJumpCut = false;
            _isJumpFalling = false;
            LastOnGroundTime = 0f;
            _jumpsLeft--;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.AddForce(Vector2.up * force, ForceMode2D.Impulse);
        }

        public bool CanJump() => _jumpsLeft > 0 && LastOnGroundTime > 0f;

        public bool CanJumpCut() => IsJumping && rb.linearVelocity.y > 0f;

        public bool IsCrushed()
        {
            Bounds bounds = bodyCollider.bounds;
            var top = new Vector2(bounds.center.x, bounds.max.y);
            var bottom = new Vector2(bounds.center.x, bounds.min.y);
            return Physics2D.OverlapCircle(top, CrushCheckRadius, _groundLayer)
                   && Physics2D.OverlapCircle(bottom, CrushCheckRadius, _groundLayer);
        }

        private void ReadInput()
        {
            float keyboard = Input.GetAxisRaw("Horizontal");
            _moveInput.x = Mathf.Abs(keyboard) > InputDeadZone ? keyboard : _touchAxis;

            if (_moveInput.x != 0f) FaceDirection(_moveInput.x > 0f);

            if (!GameController.HasInstance) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.J)) GameController.Instance.PressJump();
            if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.C) || Input.GetKeyUp(KeyCode.J)) GameController.Instance.ReleaseJump();
        }

        private void ResetMoveInput()
        {
            _touchAxis = 0f;
            _moveInput = Vector2.zero;
            MoveInputReset?.Invoke();
        }

        private void UpdateCarrier()
        {
            _carrier = null;
            if (_platforms.Count == 0) return;
            int count = Physics2D.OverlapBox(_groundCheckPoint.position, _groundCheckSize, 0f, _groundFilter, _feetHits);
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D body = _feetHits[i].attachedRigidbody;
                if (body == null || !_platforms.Contains(body)) continue;
                _carrier = body;
                return;
            }
        }

        private void CheckGround()
        {
            if (IsJumping) return;
            if (!Physics2D.OverlapBox(_groundCheckPoint.position, _groundCheckSize, 0f, _groundLayer)) return;
            if (LastOnGroundTime < LandThreshold) animHandler.JustLanded = true;
            LastOnGroundTime = data.coyoteTime;
            _jumpsLeft = data.jumpAmount;
        }

        private void UpdateJump()
        {
            if (IsJumping && rb.linearVelocity.y < 0f)
            {
                IsJumping = false;
                _isJumpFalling = true;
            }

            if (LastOnGroundTime > 0f && !IsJumping)
            {
                _isJumpCut = false;
                _isJumpFalling = false;
            }

            if (!CanJump() || LastPressedJumpTime <= 0f) return;
            IsJumping = true;
            _isJumpCut = false;
            _isJumpFalling = false;
            Jump();
            animHandler.StartedJumping = true;
        }

        private void UpdateGravity()
        {
            Vector2 velocity = rb.linearVelocity;
            if (velocity.y < 0f && _moveInput.y < 0f)
            {
                rb.gravityScale = data.gravityScale * data.fastFallGravityMult;
                rb.linearVelocity = new Vector2(velocity.x, Mathf.Max(velocity.y, -data.maxFastFallSpeed));
            }
            else if (_isJumpCut)
            {
                rb.gravityScale = data.gravityScale * data.jumpCutGravityMult;
                rb.linearVelocity = new Vector2(velocity.x, Mathf.Max(velocity.y, -data.maxFallSpeed));
            }
            else if ((IsJumping || _isJumpFalling) && Mathf.Abs(velocity.y) < data.jumpHangTimeThreshold)
            {
                rb.gravityScale = data.gravityScale * data.jumpHangGravityMult;
            }
            else if (velocity.y < 0f)
            {
                rb.gravityScale = data.gravityScale * data.fallGravityMult;
                rb.linearVelocity = new Vector2(velocity.x, Mathf.Max(velocity.y, -data.maxFallSpeed));
            }
            else
            {
                rb.gravityScale = data.gravityScale;
            }
        }

        private void Run()
        {
            Vector2 velocity = rb.linearVelocity;
            float targetSpeed = _moveInput.x * data.runMaxSpeed;
            if (_carrier != null) targetSpeed += _carrier.linearVelocity.x;

            bool hasInput = Mathf.Abs(targetSpeed) > InputDeadZone;
            float accelRate = LastOnGroundTime > 0f
                ? (hasInput ? data.runAccelAmount : data.runDeccelAmount)
                : (hasInput ? data.runAccelAmount * data.accelInAir : data.runDeccelAmount * data.deccelInAir);

            if ((IsJumping || _isJumpFalling) && Mathf.Abs(velocity.y) < data.jumpHangTimeThreshold)
            {
                accelRate *= data.jumpHangAccelerationMult;
                targetSpeed *= data.jumpHangMaxSpeedMult;
            }

            if (data.doConserveMomentum && Mathf.Abs(velocity.x) > Mathf.Abs(targetSpeed)
                && Mathf.Sign(velocity.x) == Mathf.Sign(targetSpeed) && hasInput && LastOnGroundTime < 0f)
            {
                accelRate = 0f;
            }

            rb.AddForce((targetSpeed - velocity.x) * accelRate * Vector2.right, ForceMode2D.Force);
        }

        private void ApplyJump(float force)
        {
            if (AudioController.HasInstance) AudioController.Instance.PlaySfx(AudioSfxID.Jump);
            LastPressedJumpTime = 0f;
            LastOnGroundTime = 0f;
            _jumpsLeft--;
            if (rb.linearVelocity.y < 0f) force -= rb.linearVelocity.y;
            rb.AddForce(Vector2.up * force, ForceMode2D.Impulse);
        }

        private void FaceDirection(bool right)
        {
            if (right == IsFacingRight) return;
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
            IsFacingRight = right;
        }

        private void OnDrawGizmosSelected()
        {
            if (_groundCheckPoint == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(_groundCheckPoint.position, _groundCheckSize);
            if (_frontWallCheckPoint != null) Gizmos.DrawWireCube(_frontWallCheckPoint.position, _wallCheckSize);
            if (_backWallCheckPoint != null) Gizmos.DrawWireCube(_backWallCheckPoint.position, _wallCheckSize);
        }
    }
}
