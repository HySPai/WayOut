using System;
using System.Collections.Generic;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Danh sách track của một <see cref="AudioSfxID"/>; mỗi lần phát chọn một track (ngẫu nhiên, theo index, hoặc tuần tự).
    /// </summary>
    [Serializable]
    public class SfxClipData
    {
        [SerializeField] private AudioSfxID id;
        [SerializeField] private List<SfxTrack> clips = new List<SfxTrack>();

        /// <summary>ID của nhóm SFX.</summary>
        public AudioSfxID ID => id;

        /// <summary>Các track của nhóm.</summary>
        public List<SfxTrack> Clips => clips;
    }
}
