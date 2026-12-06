using DG.Tweening;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Rung camera bằng DOTween, biên độ theo AnimationCurve (0..1 theo thời gian).
    /// Ví dụ: <c>cameraShake.Shake(0.3f, curve);</c>
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, AutoRef] private Camera targetCamera;

        private Vector3 _startPosition;
        private Tween _shake;

        public Camera Camera => targetCamera;

        private void Awake() => _startPosition = transform.position;

        private void OnDestroy() => _shake?.Kill();

        public void Shake(float seconds, AnimationCurve curve)
        {
            Stop();
            if (curve == null || seconds <= 0f) return;
            _shake = DOVirtual.Float(0f, 1f, seconds, t =>
                {
                    Vector2 offset = Random.insideUnitCircle * curve.Evaluate(t);
                    transform.position = _startPosition + (Vector3)offset;
                })
                .SetEase(Ease.Linear)
                .SetLink(gameObject)
                .OnKill(ResetPosition);
        }

        public void Stop()
        {
            _shake?.Kill();
            _shake = null;
        }

        private void ResetPosition()
        {
            if (this != null) transform.position = _startPosition;
        }
    }
}
