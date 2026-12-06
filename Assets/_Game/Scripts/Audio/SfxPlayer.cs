using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace WayOut
{
    /// <summary>
    /// Kết quả tra cứu SFX theo ID: không có ID, có ID nhưng không phát được, hoặc tìm được track.
    /// </summary>
    public enum SfxLookup
    {
        Missing,
        Invalid,
        Found,
    }

    /// <summary>
    /// Phát SFX 2D: pool AudioSource round-robin, SFX lặp theo ID và chuỗi SFX.
    /// </summary>
    public class SfxPlayer
    {
        private readonly GameObject _host;
        private readonly AudioMixerGroup _group;
        private readonly IAudioRuntimeSettings _settings;

        private readonly Dictionary<AudioSfxID, List<SfxTrack>> _sfxDict = new Dictionary<AudioSfxID, List<SfxTrack>>();
        private readonly Dictionary<AudioSfxID, AudioSource> _loopDict = new Dictionary<AudioSfxID, AudioSource>();
        private readonly SfxRepeatTracker _repeatTracker = new SfxRepeatTracker();
        private readonly List<AudioSource> _sources;
        private int _index;

        public SfxPlayer(GameObject host, AudioMixerGroup group, IAudioRuntimeSettings settings, List<SfxClipData> data, int poolSize)
        {
            _host = host;
            _group = group;
            _settings = settings;

            if (data != null)
            {
                foreach (SfxClipData clipData in data)
                {
                    if (clipData == null || clipData.ID == AudioSfxID.None || clipData.Clips == null) continue;
                    _sfxDict.TryAdd(clipData.ID, clipData.Clips);
                }
            }

            int size = Mathf.Max(1, poolSize);
            _sources = new List<AudioSource>(size);
            for (int i = 0; i < size; i++) _sources.Add(CreateSource(false));
        }

        /// <summary>
        /// Tra track theo ID. <paramref name="index"/> = -1 chọn ngẫu nhiên; <paramref name="sequential"/>
        /// bỏ qua index và lấy track kế tiếp theo <see cref="SfxRepeatTracker"/>.
        /// </summary>
        public SfxLookup Resolve(AudioSfxID id, int index, bool sequential, out SfxTrack track)
        {
            track = null;
            if (!_sfxDict.TryGetValue(id, out List<SfxTrack> tracks)) return SfxLookup.Missing;
            if (tracks.Count == 0) return SfxLookup.Invalid;

            int chosen = sequential
                ? _repeatTracker.GetNextIndex(id, tracks.Count)
                : AudioTrackPicker.PickIndex(index, tracks.Count);
            if (chosen < 0) return SfxLookup.Invalid;

            track = tracks[chosen];
            return track == null || track.Clip == null ? SfxLookup.Invalid : SfxLookup.Found;
        }

        /// <summary>Track hợp lệ đầu tiên của ID, null nếu không có.</summary>
        public SfxTrack FirstValid(AudioSfxID id)
        {
            if (!_sfxDict.TryGetValue(id, out List<SfxTrack> tracks)) return null;

            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i] != null && tracks[i].Clip != null) return tracks[i];
            }

            return null;
        }

        /// <summary>Phát track với pitch random trong <see cref="SfxTrack.PitchRange"/>.</summary>
        public void PlayTrack(SfxTrack track, float volume)
        {
            PlayTrack(track, volume, AudioTrackPicker.PickPitch(track.PitchRange));
        }

        /// <summary>Phát track với <paramref name="pitch"/> cố định (1 = gốc).</summary>
        public void PlayTrack(SfxTrack track, float volume, float pitch)
        {
            AudioSource src = _sources[_index];
            _index = (_index + 1) % _sources.Count;
            if (src == null) return;

            src.pitch = pitch;
            src.PlayOneShot(track.Clip, track.Volume * volume);
        }

        /// <summary>
        /// Phát lần lượt mọi track hợp lệ của <paramref name="id"/>, cách nhau độ dài clip + SfxSequenceGap, rồi gọi <paramref name="onComplete"/>.
        /// </summary>
        public void PlaySequence(AudioSfxID id, Action onComplete)
        {
            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(_host);

            if (_sfxDict.TryGetValue(id, out List<SfxTrack> tracks))
            {
                for (int i = 0; i < tracks.Count; i++)
                {
                    SfxTrack track = tracks[i];
                    if (track == null || track.Clip == null) continue;

                    sequence.AppendCallback(() => PlayTrack(track, 1f));
                    sequence.AppendInterval(track.Clip.length + _settings.SfxSequenceGap);
                }
            }

            if (onComplete != null) sequence.AppendCallback(() => onComplete());
        }

        /// <summary>True khi <paramref name="id"/> đang phát lặp.</summary>
        public bool IsLooping(AudioSfxID id) => _loopDict.ContainsKey(id);

        /// <summary>Phát lặp <paramref name="track"/> trên một AudioSource riêng, gắn với <paramref name="id"/>.</summary>
        public void StartLoop(AudioSfxID id, SfxTrack track, float volume)
        {
            AudioSource src = CreateSource(true);
            src.volume = track.Volume * volume;
            src.pitch = AudioTrackPicker.PickPitch(track.PitchRange);
            src.clip = track.Clip;
            src.Play();

            _loopDict.Add(id, src);
        }

        /// <summary>Dừng và huỷ source lặp của <paramref name="id"/>.</summary>
        public void StopLoop(AudioSfxID id)
        {
            if (!_loopDict.TryGetValue(id, out AudioSource src)) return;

            if (src != null)
            {
                src.Stop();
                Object.Destroy(src);
            }

            _loopDict.Remove(id);
        }

        /// <summary>Dừng mọi SFX lặp.</summary>
        public void StopAllLoops()
        {
            foreach (AudioSource src in _loopDict.Values)
            {
                if (src == null) continue;
                src.Stop();
                Object.Destroy(src);
            }

            _loopDict.Clear();
        }

        /// <summary>Dừng mọi SFX one-shot đang phát trên pool.</summary>
        public void StopAllOneShots()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                if (_sources[i] != null) _sources[i].Stop();
            }
        }

        /// <summary>Lần phát tuần tự kế tiếp của <paramref name="id"/> bắt đầu lại từ track 0.</summary>
        public void ResetRepeat(AudioSfxID id) => _repeatTracker.Reset(id);

        /// <summary>Đặt lại phát tuần tự cho mọi ID.</summary>
        public void ResetAllRepeat() => _repeatTracker.ResetAll();

        private AudioSource CreateSource(bool loop)
        {
            AudioSource src = _host.AddComponent<AudioSource>();
            src.outputAudioMixerGroup = _group;
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }
    }
}
