using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Nghiêng sprite kẻ địch, đổi tốc độ animation theo mức phát hiện và sinh FX khi quay đầu.
    /// </summary>
    public sealed class EnemyAnimator : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private static readonly int LandHash = Animator.StringToHash("Land");
        private static readonly int VelocityYHash = Animator.StringToHash("Vel Y");
        private static readonly int DetectedHash = Animator.StringToHash("Detecter");
        private static readonly int ReadyHash = Animator.StringToHash("ReadyDetect");
        private static readonly Quaternion FxRotation = Quaternion.Euler(-90f, 0f, 0f);
        private const float FxLifetime = 1f;

        [Header("Components")]
        [SerializeField, AutoRef] private EnemyMovement mov;
        [SerializeField] private SpriteRenderer spriteRend;
        [SerializeField] private Animator anim;

        [Header("Movement Tilt")]
        [SerializeField] private float maxTilt;
        [SerializeField, Range(0, 1)] private float tiltSpeed;

        [Header("Particle FX")]
        [SerializeField] private GameObject flipFX;

        public bool StartedFlipping { private get; set; }

        private void LateUpdate()
        {
            EnemyData data = mov.enemyData;
            float progress = Mathf.InverseLerp(-data.runMaxSpeed, data.runMaxSpeed, mov.RB.linearVelocity.x);
            int mult = mov.isMovingRight ? 1 : -1;
            float target = progress * maxTilt * 2f - maxTilt;
            Transform sprite = spriteRend.transform;
            float rot = Mathf.LerpAngle(sprite.localRotation.eulerAngles.z * mult, target, tiltSpeed);
            sprite.localRotation = Quaternion.Euler(0f, 0f, rot * mult);

            if (StartedFlipping)
            {
                StartedFlipping = false;
                anim.SetTrigger(LandHash);
                Vector3 position = transform.position - Vector3.up * (transform.localScale.y / 1.5f);
                if (GameController.HasInstance) GameController.Instance.Spawn(flipFX, position, FxRotation, FxLifetime);
                return;
            }

            anim.SetFloat(VelocityYHash, mov.RB.linearVelocity.y);
            anim.SetBool(DetectedHash, mov.playerDetected);
            anim.SetFloat(ReadyHash, mov.DetectionProgress);
            anim.speed = 1f + mov.DetectionProgressNormalized * (data.maxAnimationSpeedMultiplier - 1f);
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (spriteRend == null) spriteRend = GetComponentInChildren<SpriteRenderer>(true);
            if (anim == null && spriteRend != null) anim = spriteRend.GetComponent<Animator>();
        }
#endif
    }
}
