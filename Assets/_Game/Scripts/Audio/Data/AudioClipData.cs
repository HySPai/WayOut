using System.Collections.Generic;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Dữ liệu âm thanh của game: SFX theo <see cref="AudioSfxID"/> và nhạc nền theo <see cref="AudioBackgroundID"/>.
    /// Gán vào <see cref="AudioController"/>; ID trùng thì chỉ nhóm đầu tiên được dùng.
    /// </summary>
    [CreateAssetMenu(menuName = "WayOut/Audio Clip Data", fileName = "AudioClipData")]
    public class AudioClipData : ScriptableObject
    {
        [SerializeField] private List<SfxClipData> sfx = new List<SfxClipData>();
        [SerializeField] private List<BackgroundClipData> background = new List<BackgroundClipData>();

        /// <summary>Các nhóm SFX.</summary>
        public List<SfxClipData> Sfx => sfx;

        /// <summary>Các nhóm nhạc nền.</summary>
        public List<BackgroundClipData> Background => background;
    }
}
