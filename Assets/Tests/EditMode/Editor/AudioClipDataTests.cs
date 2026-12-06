using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Data-integrity tests for the <see cref="AudioClipData"/> asset used by <see cref="AudioController"/>:
    /// every <see cref="AudioSfxID"/> and <see cref="AudioBackgroundID"/> except None must have at least one track with a clip,
    /// and no ID may be listed twice.
    /// </summary>
    /// <remarks>Story type: Integration (data). Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class AudioClipDataTests
    {
        private const string AudioClipDataPath = "Assets/_Game/Configs/Audio/AudioClipData.asset";

        private static AudioClipData LoadData()
        {
            AudioClipData data = AssetDatabase.LoadAssetAtPath<AudioClipData>(AudioClipDataPath);
            Assert.IsNotNull(data, $"AudioClipData not found: {AudioClipDataPath}");
            return data;
        }

        [Test]
        public void EverySfxId_HasTrackWithClip()
        {
            AudioClipData data = LoadData();
            List<string> missing = new List<string>();
            foreach (AudioSfxID id in Enum.GetValues(typeof(AudioSfxID)))
            {
                if (id == AudioSfxID.None) continue;
                SfxClipData entry = data.Sfx.Find(e => e != null && e.ID == id);
                bool hasClip = entry != null && entry.Clips != null && entry.Clips.Exists(t => t != null && t.Clip != null);
                if (!hasClip) missing.Add(id.ToString());
            }

            Assert.IsEmpty(missing, "AudioSfxID without a playable clip: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryBackgroundId_HasTrackWithClip()
        {
            AudioClipData data = LoadData();
            List<string> missing = new List<string>();
            foreach (AudioBackgroundID id in Enum.GetValues(typeof(AudioBackgroundID)))
            {
                if (id == AudioBackgroundID.None) continue;
                BackgroundClipData entry = data.Background.Find(e => e != null && e.ID == id);
                bool hasClip = entry != null && entry.Clips != null && entry.Clips.Exists(t => t != null && t.Clip != null);
                if (!hasClip) missing.Add(id.ToString());
            }

            Assert.IsEmpty(missing, "AudioBackgroundID without a playable clip: " + string.Join(", ", missing));
        }

        [Test]
        public void SfxIds_AreUniqueAndNotNone()
        {
            AudioClipData data = LoadData();
            HashSet<AudioSfxID> seen = new HashSet<AudioSfxID>();
            List<string> invalid = new List<string>();
            foreach (SfxClipData entry in data.Sfx)
            {
                if (entry == null) continue;
                if (entry.ID == AudioSfxID.None) invalid.Add("None");
                else if (!seen.Add(entry.ID)) invalid.Add(entry.ID + " (duplicate)");
            }

            Assert.IsEmpty(invalid, "Invalid SFX entries: " + string.Join(", ", invalid));
        }

        [Test]
        public void BackgroundIds_AreUniqueAndNotNone()
        {
            AudioClipData data = LoadData();
            HashSet<AudioBackgroundID> seen = new HashSet<AudioBackgroundID>();
            List<string> invalid = new List<string>();
            foreach (BackgroundClipData entry in data.Background)
            {
                if (entry == null) continue;
                if (entry.ID == AudioBackgroundID.None) invalid.Add("None");
                else if (!seen.Add(entry.ID)) invalid.Add(entry.ID + " (duplicate)");
            }

            Assert.IsEmpty(invalid, "Invalid background entries: " + string.Join(", ", invalid));
        }
    }
}
