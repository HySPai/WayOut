using UnityEngine;
using UnityEngine.Audio;

namespace WayOut
{
    /// <summary>
    /// Lưu âm lượng SFX / nhạc nền qua <see cref="SaveData"/> và đẩy giá trị dB sang exposed parameter của AudioMixer.
    /// Mixer null thì chỉ lưu giá trị, không làm gì thêm.
    /// </summary>
    public class AudioVolumeSettings
    {
        private const float MinLinear = 0.0001f;

        private readonly AudioMixer _mixer;
        private readonly string _sfxParameter;
        private readonly string _backgroundParameter;
        private readonly float _decibelMultiplier;
        private readonly float _defaultVolume;

        public AudioVolumeSettings(AudioMixer mixer, string sfxParameter, string backgroundParameter, float decibelMultiplier, float defaultVolume)
        {
            _mixer = mixer;
            _sfxParameter = sfxParameter;
            _backgroundParameter = backgroundParameter;
            _decibelMultiplier = decibelMultiplier;
            _defaultVolume = defaultVolume;
        }

        /// <summary>Âm lượng SFX đã lưu, [0, 1].</summary>
        public float Sfx => SaveData.GetVolume(_sfxParameter, _defaultVolume);

        /// <summary>Âm lượng nhạc nền đã lưu, [0, 1].</summary>
        public float Background => SaveData.GetVolume(_backgroundParameter, _defaultVolume);

        /// <summary>Đẩy âm lượng đã lưu sang mixer.</summary>
        public void ApplySaved()
        {
            Apply(_sfxParameter, Sfx);
            Apply(_backgroundParameter, Background);
        }

        /// <summary>Đặt và lưu âm lượng SFX.</summary>
        public void SetSfx(float volume)
        {
            SaveData.SetVolume(_sfxParameter, volume);
            Apply(_sfxParameter, volume);
        }

        /// <summary>Đặt và lưu âm lượng nhạc nền.</summary>
        public void SetBackground(float volume)
        {
            SaveData.SetVolume(_backgroundParameter, volume);
            Apply(_backgroundParameter, volume);
        }

        /// <summary>
        /// Đổi âm lượng tuyến tính [0, 1] sang dB: log10(volume) * <paramref name="multiplier"/>, volume được kẹp tối thiểu 0.0001.
        /// </summary>
        public static float ToDecibel(float volume, float multiplier)
        {
            return Mathf.Log10(Mathf.Clamp(volume, MinLinear, 1f)) * multiplier;
        }

        private void Apply(string parameter, float volume)
        {
            if (_mixer == null || string.IsNullOrEmpty(parameter)) return;
            _mixer.SetFloat(parameter, ToDecibel(volume, _decibelMultiplier));
        }
    }
}
