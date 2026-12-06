using System;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Một clip SFX kèm âm lượng và khoảng pitch ngẫu nhiên mỗi lần phát.
    /// <see cref="PitchRange"/> có thành phần &lt;= 0 thì phát pitch 1.
    /// </summary>
    [Serializable]
    public class SfxTrack
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.85f, 1.1f);

        /// <summary>Clip được phát; null nghĩa là track rỗng và bị bỏ qua.</summary>
        public AudioClip Clip => clip;

        /// <summary>Âm lượng tuyến tính [0, 1] của track.</summary>
        public float Volume => volume;

        /// <summary>Khoảng pitch (min, max) được random mỗi lần phát.</summary>
        public Vector2 PitchRange => pitchRange;
    }
}
