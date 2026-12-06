using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Thông số di chuyển của người chơi; lực nhảy và trọng lực được tính lại trong OnValidate từ jumpHeight và jumpTimeToApex.
    /// </summary>
    [CreateAssetMenu(menuName = "WayOut/Player Data")]
    public sealed class PlayerData : ScriptableObject
    {
        private const float PhysicsRate = 50f;

        [Header("Gravity")]
        public float gravityStrength;
        public float gravityScale;
        [Space(5)]
        public float fallGravityMult;
        public float maxFallSpeed;
        [Space(5)]
        public float fastFallGravityMult;
        public float maxFastFallSpeed;

        [Header("Run")]
        public float runMaxSpeed;
        public float runAcceleration;
        [HideInInspector] public float runAccelAmount;
        public float runDecceleration;
        [HideInInspector] public float runDeccelAmount;
        [Space(5)]
        [Range(0f, 1)] public float accelInAir;
        [Range(0f, 1)] public float deccelInAir;
        [Space(5)]
        public bool doConserveMomentum = true;

        [Header("Jump")]
        public float jumpHeight;
        public float jumpTimeToApex;
        public int jumpAmount;
        [HideInInspector] public float jumpForce;

        [Header("Jump Feel")]
        public float jumpCutGravityMult;
        [Range(0f, 1)] public float jumpHangGravityMult;
        public float jumpHangTimeThreshold;
        [Space(0.5f)]
        public float jumpHangAccelerationMult;
        public float jumpHangMaxSpeedMult;

        [Header("Assists")]
        [Range(0f, 0.5f)] public float coyoteTime;
        [Range(0f, 0.5f)] public float jumpInputBufferTime;

        private void OnValidate()
        {
            if (jumpTimeToApex <= 0f || runMaxSpeed <= 0f) return;
            gravityStrength = -(2 * jumpHeight) / (jumpTimeToApex * jumpTimeToApex);
            gravityScale = gravityStrength / Physics2D.gravity.y;
            runAcceleration = Mathf.Clamp(runAcceleration, 0.01f, runMaxSpeed);
            runDecceleration = Mathf.Clamp(runDecceleration, 0.01f, runMaxSpeed);
            runAccelAmount = PhysicsRate * runAcceleration / runMaxSpeed;
            runDeccelAmount = PhysicsRate * runDecceleration / runMaxSpeed;
            jumpForce = Mathf.Abs(gravityStrength) * jumpTimeToApex;
        }
    }
}
