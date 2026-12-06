using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;

namespace WayOut
{
    /// <summary>
    /// Nhạc nền trên một AudioSource riêng: phát đơn, playlist tuần tự, shuffle có khoảng nghỉ,
    /// và tạm dừng có fade theo nhiều owner. Mọi tween chạy unscaled time để không đứng khi timeScale = 0.
    /// </summary>
    public class BackgroundMusicPlayer
    {
        private readonly GameObject _host;
        private readonly IAudioRuntimeSettings _settings;
        private readonly AudioSource _source;
        private readonly Dictionary<AudioBackgroundID, List<BackgroundTrack>> _bgDict = new Dictionary<AudioBackgroundID, List<BackgroundTrack>>();
        private readonly HashSet<object> _pausers = new HashSet<object>();

        private List<BackgroundTrack> _playlist;
        private int _index;
        private bool _playlistActive;
        private bool _shuffle;
        private bool _pending;
        private float _volume = 1f;
        private Tween _fade;
        private Tween _gapTween;

        public BackgroundMusicPlayer(GameObject host, AudioMixerGroup group, IAudioRuntimeSettings settings, List<BackgroundClipData> data)
        {
            _host = host;
            _settings = settings;

            _source = host.AddComponent<AudioSource>();
            _source.outputAudioMixerGroup = group;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            if (data == null) return;
            foreach (BackgroundClipData clipData in data)
            {
                if (clipData == null || clipData.ID == AudioBackgroundID.None || clipData.Clips == null) continue;
                _bgDict.TryAdd(clipData.ID, clipData.Clips);
            }
        }

        /// <summary>True khi còn ít nhất một owner đang giữ tạm dừng.</summary>
        public bool IsPaused => _pausers.Count > 0;

        /// <summary>
        /// Gọi mỗi frame: khi track hiện tại kết thúc thì chuyển track tiếp theo của playlist/shuffle.
        /// </summary>
        public void Tick()
        {
            if (!_playlistActive) return;
            if (_source == null || _source.isPlaying) return;
            if (AudioListener.pause || IsPaused) return;
            if (_gapTween != null || _pending) return;

            if (_shuffle)
            {
                ScheduleShuffleNext();
                return;
            }

            if (!TryPlayFrom(_index + 1)) _playlistActive = false;
        }

        /// <summary>Huỷ mọi tween đang chạy.</summary>
        public void KillTweens()
        {
            _fade?.Kill();
            _gapTween?.Kill();
        }

        /// <summary>Phát một bản của <paramref name="id"/> (index -1 = ngẫu nhiên), có thể lặp.</summary>
        public void Play(AudioBackgroundID id, int index, bool loop)
        {
            if (!TryGetTracks(id, out List<BackgroundTrack> tracks)) return;

            BackgroundTrack track = tracks[AudioTrackPicker.PickIndex(index, tracks.Count)];
            if (track == null || track.Clip == null) return;

            ClearPlaylist();

            _volume = track.Volume;
            _source.clip = track.Clip;
            _source.volume = track.Volume;
            _source.loop = loop;
            _source.Play();
        }

        /// <summary>Phát lặp một clip bất kỳ trên kênh nhạc nền, fade in từ 0.</summary>
        public void PlayLooped(AudioClip clip, float volume)
        {
            ClearPlaylist();

            _volume = volume;
            _source.clip = clip;
            _source.loop = true;
            _source.volume = 0f;
            _source.Play();

            FadeInToVolume();
        }

        /// <summary>
        /// Nhỏ dần nhạc đang phát rồi phát lặp nhạc <paramref name="id"/> to dần từ 0.
        /// Không có nhạc đang phát thì chỉ fade in nhạc mới.
        /// </summary>
        public void FadeTo(AudioBackgroundID id, float fadeOut, float fadeIn)
        {
            if (!TryGetTracks(id, out List<BackgroundTrack> tracks)) return;

            BackgroundTrack track = tracks[AudioTrackPicker.PickIndex(AudioTrackPicker.RandomIndex, tracks.Count)];
            if (track == null || track.Clip == null) return;

            ClearPlaylist();

            if (!_source.isPlaying || fadeOut <= 0f)
            {
                StartFadedIn(track, fadeIn);
                return;
            }

            _fade = _source.DOFade(0f, fadeOut)
                .SetUpdate(true)
                .OnComplete(() => StartFadedIn(track, fadeIn))
                .SetLink(_host);
        }

        /// <summary>Nhỏ dần nhạc đang phát rồi dừng hẳn.</summary>
        public void FadeOutAndStop(float duration)
        {
            ClearPlaylist();

            if (!_source.isPlaying || duration <= 0f)
            {
                Stop();
                return;
            }

            _fade = _source.DOFade(0f, duration)
                .SetUpdate(true)
                .OnComplete(Stop)
                .SetLink(_host);
        }

        /// <summary>Phát ngẫu nhiên liên tục các bản của <paramref name="id"/>, không lặp bản liền trước, có khoảng nghỉ.</summary>
        public void PlayShuffle(AudioBackgroundID id)
        {
            if (!TryGetTracks(id, out List<BackgroundTrack> tracks)) return;

            KillGap();
            _playlist = tracks;
            _playlistActive = true;
            _shuffle = true;
            _index = -1;

            if (IsPaused)
            {
                _pending = true;
                return;
            }

            PlayShuffleNext();
        }

        /// <summary>Phát tuần tự các bản của <paramref name="id"/> bắt đầu từ <paramref name="startIndex"/>.</summary>
        public void PlayPlaylist(AudioBackgroundID id, int startIndex)
        {
            if (!TryGetTracks(id, out List<BackgroundTrack> tracks)) return;

            _playlist = tracks;
            _playlistActive = true;
            _shuffle = false;
            KillGap();
            _fade?.Kill();

            if (TryPlayFrom(startIndex)) return;

            _playlistActive = false;
            Debug.LogError($"Background {id} has no valid clip.");
        }

        /// <summary>Chuyển sang bản kế tiếp của playlist đang chạy.</summary>
        public void Skip()
        {
            if (!_playlistActive) return;
            if (!TryPlayFrom(_index + 1)) _playlistActive = false;
        }

        /// <summary>Dừng nhạc nền và huỷ playlist.</summary>
        public void Stop()
        {
            ClearPlaylist();
            _source.Stop();
            _source.clip = null;
        }

        /// <summary>
        /// Thêm <paramref name="owner"/> vào danh sách tạm dừng; owner đầu tiên làm nhạc fade out rồi pause
        /// (hoặc pause ngay khi <paramref name="immediate"/>).
        /// </summary>
        public void Pause(object owner, bool immediate)
        {
            if (owner == null || !_pausers.Add(owner)) return;
            if (_pausers.Count > 1) return;

            _fade?.Kill();
            if (_source == null || !_source.isPlaying) return;

            if (immediate || _settings.BackgroundFadeOut <= 0f)
            {
                _source.Pause();
                return;
            }

            AudioSource source = _source;
            _fade = source.DOFade(0f, _settings.BackgroundFadeOut)
                .SetUpdate(true)
                .OnComplete(source.Pause)
                .SetLink(_host);
        }

        /// <summary>Bỏ <paramref name="owner"/> khỏi danh sách tạm dừng; hết owner thì tiếp tục và fade in.</summary>
        public void Resume(object owner)
        {
            if (owner == null || !_pausers.Remove(owner)) return;
            if (_pausers.Count > 0) return;

            _fade?.Kill();
            if (_source == null) return;

            if (_pending)
            {
                _pending = false;
                PlayShuffleNext();
                return;
            }

            if (_source.clip == null) return;

            _source.UnPause();
            FadeInToVolume();
        }

        private bool TryGetTracks(AudioBackgroundID id, out List<BackgroundTrack> tracks)
        {
            if (!_bgDict.TryGetValue(id, out tracks))
            {
                Debug.LogError($"Background {id} not found in AudioClipData.");
                return false;
            }

            return tracks.Count > 0;
        }

        private void ClearPlaylist()
        {
            _playlistActive = false;
            _playlist = null;
            _shuffle = false;
            KillGap();
            _fade?.Kill();
        }

        private void StartFadedIn(BackgroundTrack track, float fadeIn)
        {
            _volume = track.Volume;
            _source.clip = track.Clip;
            _source.loop = true;
            _source.volume = 0f;
            _source.Play();

            _fade = _source.DOFade(track.Volume, fadeIn)
                .SetUpdate(true)
                .SetLink(_host);
        }

        private void FadeInToVolume()
        {
            _fade = _source.DOFade(_volume, _settings.BackgroundFadeIn)
                .SetUpdate(true)
                .SetLink(_host);
        }

        private void ScheduleShuffleNext()
        {
            KillGap();
            Vector2 gap = _settings.BackgroundGap;
            float delay = Random.Range(Mathf.Max(0f, gap.x), Mathf.Max(0f, gap.y));
            _gapTween = DOVirtual.DelayedCall(delay, OnShuffleGapComplete, true).SetLink(_host);
        }

        private void OnShuffleGapComplete()
        {
            _gapTween = null;

            if (IsPaused)
            {
                _pending = true;
                return;
            }

            PlayShuffleNext();
        }

        private void PlayShuffleNext()
        {
            if (!_playlistActive || _playlist == null) return;

            int count = _playlist.Count;
            int index = -1;
            int valid = 0;

            for (int i = 0; i < count; i++)
            {
                BackgroundTrack track = _playlist[i];
                if (track == null || track.Clip == null) continue;
                if (count > 1 && i == _index) continue;

                valid++;
                if (Random.Range(0, valid) == 0) index = i;
            }

            if (index < 0) index = _index;
            if (index < 0 || !TryPlayFrom(index))
            {
                _playlistActive = false;
                return;
            }

            _fade?.Kill();
            _source.volume = 0f;
            FadeInToVolume();
        }

        private void KillGap()
        {
            _gapTween?.Kill();
            _gapTween = null;
            _pending = false;
        }

        private bool TryPlayFrom(int startIndex)
        {
            if (_playlist == null) return false;

            int count = _playlist.Count;
            if (count == 0) return false;

            int start = ((startIndex % count) + count) % count;

            for (int offset = 0; offset < count; offset++)
            {
                int index = (start + offset) % count;
                BackgroundTrack track = _playlist[index];
                if (track == null || track.Clip == null) continue;

                _index = index;
                _volume = track.Volume;
                _source.clip = track.Clip;
                _source.volume = track.Volume;
                _source.loop = false;
                _source.Play();
                return true;
            }

            return false;
        }
    }
}
