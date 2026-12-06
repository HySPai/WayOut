using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Gắn lên prefab FX: khi bật sẽ đổi startColor của các ParticleSystem theo màu đã chọn.
    /// </summary>
    public sealed class TintedParticle : MonoBehaviour
    {
        [SerializeField] private ColorType tint = ColorType.Platform;
        [SerializeField, AutoRef(AutoRefScope.Children)] private ParticleSystem[] systems;

        public ColorType Tint
        {
            get => tint;
            set => tint = value;
        }

        private void OnEnable()
        {
            if (!ColorController.HasInstance) return;
            var color = new ParticleSystem.MinMaxGradient(ColorController.Instance.Get(tint));
            foreach (ParticleSystem system in systems)
            {
                ParticleSystem.MainModule main = system.main;
                main.startColor = color;
            }
        }
    }
}
