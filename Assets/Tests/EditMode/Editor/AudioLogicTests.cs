using NUnit.Framework;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Pure-logic tests for the audio helpers: <see cref="SfxRepeatTracker"/>, <see cref="AudioTrackPicker"/>
    /// and <see cref="AudioVolumeSettings.ToDecibel"/>.
    /// </summary>
    /// <remarks>Story type: Logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class AudioLogicTests
    {
        private const int ClipCount = 3;
        private const float DecibelMultiplier = 20f;
        private const int RandomSamples = 200;

        [Test]
        public void RepeatTracker_FirstCall_ReturnsZero()
        {
            SfxRepeatTracker tracker = new SfxRepeatTracker();

            Assert.AreEqual(0, tracker.GetNextIndex(AudioSfxID.Jump, ClipCount));
        }

        [Test]
        public void RepeatTracker_RepeatedCalls_CycleThroughAllTracks()
        {
            SfxRepeatTracker tracker = new SfxRepeatTracker();
            int[] expected = { 0, 1, 2, 0, 1 };

            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], tracker.GetNextIndex(AudioSfxID.Jump, ClipCount));
        }

        [Test]
        public void RepeatTracker_ZeroClips_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, new SfxRepeatTracker().GetNextIndex(AudioSfxID.Jump, 0));
        }

        [Test]
        public void RepeatTracker_Reset_StartsAgainFromZero()
        {
            SfxRepeatTracker tracker = new SfxRepeatTracker();
            tracker.GetNextIndex(AudioSfxID.Jump, ClipCount);
            tracker.GetNextIndex(AudioSfxID.Jump, ClipCount);

            tracker.Reset(AudioSfxID.Jump);

            Assert.AreEqual(0, tracker.GetNextIndex(AudioSfxID.Jump, ClipCount));
        }

        [Test]
        public void RepeatTracker_DifferentIds_TrackIndependently()
        {
            SfxRepeatTracker tracker = new SfxRepeatTracker();
            tracker.GetNextIndex(AudioSfxID.Jump, ClipCount);
            tracker.GetNextIndex(AudioSfxID.Jump, ClipCount);

            Assert.AreEqual(0, tracker.GetNextIndex(AudioSfxID.Death, ClipCount));
        }

        [Test]
        public void PickIndex_OutOfRange_IsClamped()
        {
            Assert.AreEqual(ClipCount - 1, AudioTrackPicker.PickIndex(ClipCount + 5, ClipCount));
            Assert.AreEqual(0, AudioTrackPicker.PickIndex(-5, ClipCount));
        }

        [Test]
        public void PickIndex_Random_StaysInRange()
        {
            for (int i = 0; i < RandomSamples; i++)
            {
                int index = AudioTrackPicker.PickIndex(AudioTrackPicker.RandomIndex, ClipCount);
                Assert.That(index, Is.InRange(0, ClipCount - 1));
            }
        }

        [Test]
        public void PickPitch_InvalidRange_ReturnsOne()
        {
            Assert.AreEqual(1f, AudioTrackPicker.PickPitch(Vector2.zero));
        }

        [Test]
        public void PickPitch_ValidRange_StaysInRange()
        {
            Vector2 range = new Vector2(0.85f, 1.1f);
            for (int i = 0; i < RandomSamples; i++) Assert.That(AudioTrackPicker.PickPitch(range), Is.InRange(range.x, range.y));
        }

        [Test]
        public void ToDecibel_FullVolume_IsZero()
        {
            Assert.AreEqual(0f, AudioVolumeSettings.ToDecibel(1f, DecibelMultiplier), 1e-4f);
        }

        [Test]
        public void ToDecibel_ZeroVolume_ClampsToMinusEighty()
        {
            Assert.AreEqual(-80f, AudioVolumeSettings.ToDecibel(0f, DecibelMultiplier), 1e-3f);
        }
    }
}
