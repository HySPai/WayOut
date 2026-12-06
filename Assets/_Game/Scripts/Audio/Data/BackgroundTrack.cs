using System;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Một bản nhạc nền kèm âm lượng.
    /// </summary>
    [Serializable]
    public class BackgroundTrack
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        /// <summary>Clip được phát; null nghĩa là track rỗng và bị bỏ qua.</summary>
        public AudioClip Clip => clip;

        /// <summary>Âm lượng tuyến tính [0, 1] của track.</summary>
        public float Volume => volume;
    }
}
