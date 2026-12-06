using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Round-trip, default-value and tamper tests for <see cref="SaveData"/> over the SDK SafePrefs.
    /// Every key the fixture touches is snapshotted raw (value and hash) in SetUp and restored in TearDown,
    /// so the developer's local save is left exactly as it was.
    /// </summary>
    /// <remarks>Story type: Logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class SaveDataTests
    {
        private const string HashSuffix = "__h";
        private const string VolumeParameter = "wo_test_volume";

        private static readonly string[] Keys =
        {
            "wo_level",
            "wo_elapsed",
            "wo_combo",
            "wo_best_combo",
            "wo_deaths",
            "wo_score",
            "wo_locale",
            "wo_muted",
            "wo_color_" + ColorType.Player,
            "wo_color_" + ColorType.Platform,
            "wo_color_" + ColorType.Background,
            "wo_volume_" + VolumeParameter
        };

        private readonly Dictionary<string, string> _snapshot = new Dictionary<string, string>();

        [SetUp]
        public void SetUp()
        {
            _snapshot.Clear();
            foreach (string key in Keys)
            {
                Snapshot(key);
                Snapshot(key + HashSuffix);
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (KeyValuePair<string, string> pair in _snapshot)
            {
                if (pair.Value == null) PlayerPrefs.DeleteKey(pair.Key);
                else PlayerPrefs.SetString(pair.Key, pair.Value);
            }
            PlayerPrefs.Save();
        }

        private void Snapshot(string key)
        {
            _snapshot[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        }

        private static void ClearAllKeys()
        {
            foreach (string key in Keys)
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey(key + HashSuffix);
            }
        }

        [TestCase(0)]
        [TestCase(57)]
        [TestCase(99)]
        public void Level_SetThenGet_ReturnsSameValue(int level)
        {
            SaveData.Level = level;

            Assert.AreEqual(level, SaveData.Level);
        }

        [TestCase(0f)]
        [TestCase(1234.5678f)]
        [TestCase(0.1f)]
        [TestCase(359999.9f)]
        public void ElapsedTime_SetThenGet_RoundTripsExactly(float seconds)
        {
            SaveData.ElapsedTime = seconds;

            Assert.AreEqual(seconds, SaveData.ElapsedTime);
        }

        [Test]
        public void Combo_SetThenGet_ReturnsSameValue()
        {
            SaveData.Combo = 42;

            Assert.AreEqual(42, SaveData.Combo);
        }

        [Test]
        public void BestCombo_SetThenGet_ReturnsSameValue()
        {
            SaveData.BestCombo = 77;

            Assert.AreEqual(77, SaveData.BestCombo);
        }

        [Test]
        public void Deaths_SetThenGet_ReturnsSameValue()
        {
            SaveData.Deaths = 1500;

            Assert.AreEqual(1500, SaveData.Deaths);
        }

        [Test]
        public void Score_SetThenGet_ReturnsSameValue()
        {
            SaveData.Score = 20000000;

            Assert.AreEqual(20000000, SaveData.Score);
        }

        [Test]
        public void Locale_SetThenGet_ReturnsSameValue()
        {
            SaveData.Locale = 1;

            Assert.AreEqual(1, SaveData.Locale);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Muted_SetThenGet_ReturnsSameValue(bool muted)
        {
            SaveData.Muted = muted;

            Assert.AreEqual(muted, SaveData.Muted);
        }

        [Test]
        public void Volume_SetThenGet_ReturnsSameValue()
        {
            SaveData.SetVolume(VolumeParameter, -12.5f);

            Assert.AreEqual(-12.5f, SaveData.GetVolume(VolumeParameter, 0f));
        }

        [TestCase(ColorType.Player)]
        [TestCase(ColorType.Platform)]
        [TestCase(ColorType.Background)]
        public void Color_SetThenGet_RoundTripsAt8BitPrecision(ColorType type)
        {
            Color32 expected = new Color32(12, 200, 77, 128);

            SaveData.SetColor(type, expected);

            Assert.AreEqual(expected, (Color32)SaveData.GetColor(type, Color.clear));
        }

        [Test]
        public void Colors_PerType_AreStoredIndependently()
        {
            Color32 player = new Color32(255, 0, 0, 255);
            Color32 platform = new Color32(0, 255, 0, 255);
            Color32 background = new Color32(0, 0, 255, 255);

            SaveData.SetColor(ColorType.Player, player);
            SaveData.SetColor(ColorType.Platform, platform);
            SaveData.SetColor(ColorType.Background, background);

            Assert.AreEqual(player, (Color32)SaveData.GetColor(ColorType.Player, Color.clear));
            Assert.AreEqual(platform, (Color32)SaveData.GetColor(ColorType.Platform, Color.clear));
            Assert.AreEqual(background, (Color32)SaveData.GetColor(ColorType.Background, Color.clear));
        }

        [Test]
        public void MissingKeys_ReturnDocumentedDefaults()
        {
            ClearAllKeys();

            Assert.AreEqual(0, SaveData.Level);
            Assert.AreEqual(0f, SaveData.ElapsedTime);
            Assert.AreEqual(1, SaveData.Combo);
            Assert.AreEqual(1, SaveData.BestCombo);
            Assert.AreEqual(0, SaveData.Deaths);
            Assert.AreEqual(0, SaveData.Score);
            Assert.AreEqual(0, SaveData.Locale);
            Assert.IsFalse(SaveData.Muted);
            Assert.AreEqual(0.75f, SaveData.GetVolume(VolumeParameter, 0.75f));
        }

        [TestCase(ColorType.Player)]
        [TestCase(ColorType.Platform)]
        [TestCase(ColorType.Background)]
        public void MissingColor_ReturnsFallback(ColorType type)
        {
            ClearAllKeys();
            Color fallback = new Color(0.23137255f, 0.23529412f, 0.29411766f, 1f);

            Color result = SaveData.GetColor(type, fallback);

            Assert.AreEqual(fallback, result);
        }

        [Test]
        public void TamperedValue_ReturnsFallbackInsteadOfEditedValue()
        {
            SaveData.Level = 3;
            PlayerPrefs.SetString("wo_level", "99");

            Assert.AreEqual(0, SaveData.Level);
        }

        [Test]
        public void Overwrite_ExistingValue_ReturnsLatestValue()
        {
            SaveData.Level = 10;

            SaveData.Level = 11;

            Assert.AreEqual(11, SaveData.Level);
        }

        [Test]
        public void ResetProgress_RestoresRunFieldsToStartValues()
        {
            SaveData.Level = 50;
            SaveData.ElapsedTime = 999f;
            SaveData.Combo = 9;
            SaveData.BestCombo = 12;
            SaveData.Deaths = 30;

            SaveData.ResetProgress();

            Assert.AreEqual(0, SaveData.Level);
            Assert.AreEqual(0f, SaveData.ElapsedTime);
            Assert.AreEqual(1, SaveData.Combo);
            Assert.AreEqual(1, SaveData.BestCombo);
            Assert.AreEqual(0, SaveData.Deaths);
        }

        [Test]
        public void ResetProgress_KeepsScoreLocaleAndMuted()
        {
            SaveData.Score = 1234;
            SaveData.Locale = 1;
            SaveData.Muted = true;

            SaveData.ResetProgress();

            Assert.AreEqual(1234, SaveData.Score);
            Assert.AreEqual(1, SaveData.Locale);
            Assert.IsTrue(SaveData.Muted);
        }
    }
}
