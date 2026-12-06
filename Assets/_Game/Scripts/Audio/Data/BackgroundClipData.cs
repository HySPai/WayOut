using System;
using System.Collections.Generic;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Danh sách bản nhạc của một <see cref="AudioBackgroundID"/>, dùng cho phát đơn, playlist hoặc shuffle.
    /// </summary>
    [Serializable]
    public class BackgroundClipData
    {
        [SerializeField] private AudioBackgroundID id;
        [SerializeField] private List<BackgroundTrack> clips = new List<BackgroundTrack>();

        /// <summary>ID của nhóm nhạc nền.</summary>
        public AudioBackgroundID ID => id;

        /// <summary>Các bản nhạc của nhóm.</summary>
        public List<BackgroundTrack> Clips => clips;
    }
}
