using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Nghiêng sprite theo vận tốc, trigger animation nhảy/tiếp đất và sinh FX.
    /// Màu FX do <see cref="TintedParticle"/> trên prefab FX quyết định.
    /// </summary>
    public sealed class PlayerAnimator : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private static readonly int JumpHash = UnityEngine.Animator.StringToHash("Jump");
        private static readonly int LandHash = UnityEngine.Animator.StringToHash("Land");
        private static readonly int VelocityYHash = UnityEngine.Animator.StringToHash("Vel Y");
        private static readonly Quaternion FxRotation = Quaternion.Euler(-90f, 0f, 0f);
        private const float FxLifetime = 1f;

        [Header("Components")]
        [SerializeField, AutoRef] private PlayerMovement mov;
        [SerializeField] private SpriteRenderer spriteRend;
        [SerializeField] private Animator anim;

        [Header("Movement Tilt")]
        [SerializeField] private float maxTilt;
        [SerializeField, Range(0, 1)] private float tiltSpeed;

        [Header("Particle FX")]
        [SerializeField] private GameObject jumpFX;
        [SerializeField] private GameObject landFX;

        public bool StartedJumping { private get; set; }
        public bool JustLanded { private get; set; }
        public Animator Animator => anim;

        private void LateUpdate()
        {
            Tilt();

            if (StartedJumping)
            {
                StartedJumping = false;
                anim.SetTrigger(JumpHash);
                SpawnFx(jumpFX, transform.localScale.y / 2f);
                return;
            }

            if (JustLanded)
            {
                JustLanded = false;
                anim.SetTrigger(LandHash);
                SpawnFx(landFX, transform.localScale.y / 1.5f);
                return;
            }

            anim.SetFloat(VelocityYHash, mov.Rigidbody.linearVelocity.y);
        }

        private void Tilt()
        {
            float maxSpeed = mov.Data.runMaxSpeed;
            float progress = Mathf.InverseLerp(-maxSpeed, maxSpeed, mov.Rigidbody.linearVelocity.x);
            int mult = mov.IsFacingRight ? 1 : -1;
            float target = progress * maxTilt * 2f - maxTilt;
            Transform sprite = spriteRend.transform;
            float rot = Mathf.LerpAngle(sprite.localRotation.eulerAngles.z * mult, target, tiltSpeed);
            sprite.localRotation = Quaternion.Euler(0f, 0f, rot * mult);
        }

        private void SpawnFx(GameObject prefab, float offsetDown)
        {
            if (prefab == null) return;
            Vector3 position = transform.position - Vector3.up * offsetDown;
            if (GameController.HasInstance) GameController.Instance.Spawn(prefab, position, FxRotation, FxLifetime);
            else Destroy(Instantiate(prefab, position, FxRotation), FxLifetime);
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
