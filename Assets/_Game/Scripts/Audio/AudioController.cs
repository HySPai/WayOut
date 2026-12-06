using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;

namespace WayOut
{
    /// <summary>
    /// Facade âm thanh của game: giữ cấu hình serialize và chuyển lời gọi sang <see cref="SfxPlayer"/>,
    /// <see cref="BackgroundMusicPlayer"/> và <see cref="AudioVolumeSettings"/>. Clip lấy từ <see cref="AudioClipData"/>.
    /// Ví dụ: <c>if (AudioController.HasInstance) AudioController.Instance.PlaySfx(AudioSfxID.Jump);</c>
    /// </summary>
    public sealed class AudioController : SingletonMonoBehaviour<AudioController>, IAudioRuntimeSettings
    {
        [Header("Data")]
        [SerializeField] private AudioClipData audioData;

        [Header("Mixer")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup backgroundGroup;
        [SerializeField] private string sfxVolumeParameter = "sfx";
        [SerializeField] private string backgroundVolumeParameter = "bgm";
        [SerializeField] private float decibelMultiplier = 50f;
        [SerializeField, Range(0f, 1f)] private float defaultVolume = 0.5f;

        [Header("SFX")]
        [SerializeField, Min(1)] private int sfxSourcePoolSize = 8;
        [SerializeField, Min(0f)] private float sfxSequenceGap;

        [Header("Background")]
        [SerializeField] private bool playBackgroundOnStart = true;
        [SerializeField] private AudioBackgroundID startBackground = AudioBackgroundID.Gameplay;
        [SerializeField] private Vector2 backgroundGap = new Vector2(0.5f, 1.5f);
        [SerializeField, Min(0f)] private float backgroundFadeOut = 0.6f;
        [SerializeField, Min(0f)] private float backgroundFadeIn = 1f;

        private readonly object _applicationPauseOwner = new object();
        private SfxPlayer _sfx;
        private BackgroundMusicPlayer _background;
        private AudioVolumeSettings _volume;

        Vector2 IAudioRuntimeSettings.BackgroundGap => backgroundGap;
        float IAudioRuntimeSettings.BackgroundFadeOut => backgroundFadeOut;
        float IAudioRuntimeSettings.BackgroundFadeIn => backgroundFadeIn;
        float IAudioRuntimeSettings.SfxSequenceGap => sfxSequenceGap;

        /// <summary>True khi nhạc nền đang bị tạm dừng bởi ít nhất một owner.</summary>
        public bool IsBackgroundPaused => _background != null && _background.IsPaused;

        /// <summary>Âm lượng SFX đã lưu, [0, 1].</summary>
        public float SfxVolume => _volume?.Sfx ?? defaultVolume;

        /// <summary>Âm lượng nhạc nền đã lưu, [0, 1].</summary>
        public float BackgroundVolume => _volume?.Background ?? defaultVolume;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            if (audioData == null) Debug.LogError("AudioController: audioData is not assigned.", this);

            GameObject host = gameObject;
            _sfx = new SfxPlayer(host, sfxGroup, this, audioData != null ? audioData.Sfx : null, sfxSourcePoolSize);
            _background = new BackgroundMusicPlayer(host, backgroundGroup, this, audioData != null ? audioData.Background : null);
            _volume = new AudioVolumeSettings(mainMixer, sfxVolumeParameter, backgroundVolumeParameter, decibelMultiplier, defaultVolume);
        }

        private void Start()
        {
            if (Instance != this) return;

            AudioListener.volume = SaveData.Muted ? 0f : 1f;
            _volume.ApplySaved();
            if (playBackgroundOnStart && startBackground != AudioBackgroundID.None) PlayBackgroundShuffle(startBackground);
        }

        private void Update()
        {
            _background?.Tick();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_background == null) return;

            if (paused)
            {
                _background.Pause(_applicationPauseOwner, true);
                SaveData.Save();
            }
            else
            {
                _background.Resume(_applicationPauseOwner);
            }
        }

        protected override void OnDestroy()
        {
            _background?.KillTweens();
            base.OnDestroy();
        }

        /// <summary>
        /// Phát SFX 2D <paramref name="id"/>. <paramref name="index"/> = -1 chọn track ngẫu nhiên; pitch random theo track.
        /// ID không có clip hợp lệ thì im lặng.
        /// </summary>
        public void PlaySfx(AudioSfxID id, float volume = 1f, int index = AudioTrackPicker.RandomIndex)
        {
            if (_sfx == null || id == AudioSfxID.None) return;
            if (_sfx.Resolve(id, index, false, out SfxTrack track) == SfxLookup.Found) _sfx.PlayTrack(track, volume);
        }

        /// <summary>Phát SFX 2D <paramref name="id"/> với <paramref name="pitch"/> cố định (1 = gốc).</summary>
        public void PlaySfxPitched(AudioSfxID id, float pitch, float volume = 1f, int index = AudioTrackPicker.RandomIndex)
        {
            if (_sfx == null || id == AudioSfxID.None) return;
            if (_sfx.Resolve(id, index, false, out SfxTrack track) == SfxLookup.Found) _sfx.PlayTrack(track, volume, pitch);
        }

        /// <summary>Phát lần lượt từng track của <paramref name="id"/> mỗi lần gọi (0, 1, 2, ... quay vòng).</summary>
        public void PlaySfxRepeat(AudioSfxID id, float volume = 1f)
        {
            if (_sfx == null || id == AudioSfxID.None) return;
            if (_sfx.Resolve(id, AudioTrackPicker.RandomIndex, true, out SfxTrack track) == SfxLookup.Found) _sfx.PlayTrack(track, volume);
        }

        /// <summary>Phát một <see cref="SfxTrack"/> bất kỳ (không cần ID).</summary>
        public void PlaySfxTrack(SfxTrack track, float volume = 1f)
        {
            if (_sfx == null || track == null || track.Clip == null) return;
            _sfx.PlayTrack(track, volume);
        }

        /// <summary>Phát nối tiếp mọi track của <paramref name="id"/>, xong thì gọi <paramref name="onComplete"/>.</summary>
        public void PlaySfxSequence(AudioSfxID id, Action onComplete = null) => _sfx?.PlaySequence(id, onComplete);

        /// <summary>Phát SFX và tạm dừng nhạc nền trong suốt độ dài clip.</summary>
        public void PlaySfxPauseBackground(AudioSfxID id, int index = AudioTrackPicker.RandomIndex)
        {
            if (_sfx == null || _sfx.Resolve(id, index, false, out SfxTrack track) != SfxLookup.Found) return;

            _sfx.PlayTrack(track, 1f);

            object owner = new object();
            PauseBackground(owner);
            DOVirtual.DelayedCall(track.Clip.length, () => ResumeBackground(owner), true).SetLink(gameObject);
        }

        /// <summary>Phát lặp <paramref name="id"/> cho tới khi gọi <see cref="StopLoopSfx"/>; gọi lại khi đang lặp thì bỏ qua.</summary>
        public void PlaySfxLoop(AudioSfxID id, float volume = 1f, int index = AudioTrackPicker.RandomIndex)
        {
            if (_sfx == null || _sfx.IsLooping(id)) return;
            if (_sfx.Resolve(id, index, false, out SfxTrack track) == SfxLookup.Found) _sfx.StartLoop(id, track, volume);
        }

        /// <summary>Dừng SFX lặp của <paramref name="id"/>.</summary>
        public void StopLoopSfx(AudioSfxID id) => _sfx?.StopLoop(id);

        /// <summary>Dừng mọi SFX (one-shot và lặp).</summary>
        public void StopAllSfx()
        {
            if (_sfx == null) return;
            _sfx.StopAllLoops();
            _sfx.StopAllOneShots();
        }

        /// <summary>True khi <paramref name="id"/> có ít nhất một track có clip.</summary>
        public bool HasSfx(AudioSfxID id) => _sfx != null && _sfx.FirstValid(id) != null;

        /// <summary>Lần <see cref="PlaySfxRepeat"/> kế tiếp của <paramref name="id"/> bắt đầu lại từ track 0.</summary>
        public void ResetRepeatSfx(AudioSfxID id) => _sfx?.ResetRepeat(id);

        /// <summary>Đặt lại <see cref="PlaySfxRepeat"/> cho mọi ID.</summary>
        public void ResetAllRepeatSfx() => _sfx?.ResetAllRepeat();

        /// <summary>Phát track hợp lệ đầu tiên của SFX <paramref name="id"/> lặp trên kênh nhạc nền.</summary>
        public void PlaySfxAsBackground(AudioSfxID id)
        {
            SfxTrack track = _sfx?.FirstValid(id);
            if (track != null) _background.PlayLooped(track.Clip, track.Volume);
        }

        /// <summary>Shuffle liên tục các bản nhạc của <paramref name="id"/> có fade in và khoảng nghỉ.</summary>
        public void PlayBackgroundShuffle(AudioBackgroundID id) => _background?.PlayShuffle(id);

        /// <summary>Phát một bản nhạc của <paramref name="id"/> (index -1 = ngẫu nhiên).</summary>
        public void PlayBackground(AudioBackgroundID id, int index = AudioTrackPicker.RandomIndex, bool loop = true) => _background?.Play(id, index, loop);

        /// <summary>Phát tuần tự các bản nhạc của <paramref name="id"/>.</summary>
        public void PlayBackgroundPlaylist(AudioBackgroundID id, int startIndex = 0) => _background?.PlayPlaylist(id, startIndex);

        /// <summary>Chuyển sang bản kế tiếp của playlist.</summary>
        public void SkipBackground() => _background?.Skip();

        /// <summary>Dừng nhạc nền ngay.</summary>
        public void StopBackground() => _background?.Stop();

        /// <summary>Fade out nhạc đang phát trong <paramref name="fadeOut"/> giây rồi phát lặp <paramref name="id"/> fade in trong <paramref name="fadeIn"/> giây.</summary>
        public void FadeBackgroundTo(AudioBackgroundID id, float fadeOut, float fadeIn) => _background?.FadeTo(id, fadeOut, fadeIn);

        /// <summary>Fade out nhạc đang phát trong <paramref name="duration"/> giây rồi dừng.</summary>
        public void FadeOutBackground(float duration) => _background?.FadeOutAndStop(duration);

        /// <summary>Tạm dừng nhạc nền (có fade) thay mặt <paramref name="owner"/>; tiếp tục khi mọi owner đã Resume.</summary>
        public void PauseBackground(object owner) => _background?.Pause(owner, false);

        /// <summary>Bỏ tạm dừng của <paramref name="owner"/>.</summary>
        public void ResumeBackground(object owner) => _background?.Resume(owner);

        /// <summary>Đặt và lưu âm lượng SFX [0, 1] (đẩy sang mixer nếu có).</summary>
        public void SetSfxVolume(float volume) => _volume?.SetSfx(volume);

        /// <summary>Đặt và lưu âm lượng nhạc nền [0, 1] (đẩy sang mixer nếu có).</summary>
        public void SetBackgroundVolume(float volume) => _volume?.SetBackground(volume);
    }
}
