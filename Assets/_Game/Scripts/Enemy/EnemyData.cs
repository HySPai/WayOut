using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Thông số tuần tra và phát hiện người chơi của kẻ địch. Dữ liệu chỉ đọc lúc chạy.
    /// </summary>
    [CreateAssetMenu(menuName = "WayOut/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        [Header("Run")]
        public float runMaxSpeed;
        public float runDetected;
        public float waitTime;

        [Header("Flip")]
        public float minFlipTime;
        public float maxFlipTime;

        [Header("Detection")]
        public float detectionThreshold;
        public float detectionCooldown;
        public float detectionDistance;
        public float detectionDecreaseSpeed;
        public float timeMoveNext;
        public float maxAnimationSpeedMultiplier = 2f;
        [Space(10)]
        public Color startColor = Color.white;
        public Color endColor = Color.red;
    }
}
