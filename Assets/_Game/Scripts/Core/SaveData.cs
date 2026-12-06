using UnityEngine;
using YuHy.GameSdk;

namespace WayOut
{
    public enum ColorType
    {
        Player,
        Platform,
        Background
    }

    /// <summary>
    /// Toàn bộ dữ liệu lưu của game, bọc SafePrefs của SDK.
    /// </summary>
    public static class SaveData
    {
        private const string LevelKey = "wo_level";
        private const string ElapsedKey = "wo_elapsed";
        private const string ComboKey = "wo_combo";
        private const string BestComboKey = "wo_best_combo";
        private const string DeathKey = "wo_deaths";
        private const string ScoreKey = "wo_score";
        private const string LocaleKey = "wo_locale";
        private const string MutedKey = "wo_muted";
        private const string VolumePrefix = "wo_volume_";
        private const string ColorPrefix = "wo_color_";
        private const string MigratedKey = "wo_legacy_migrated";

        public static int Level
        {
            get => SafePrefs.GetInt(LevelKey, 0);
            set => SafePrefs.SetInt(LevelKey, value);
        }

        public static float ElapsedTime
        {
            get => SafePrefs.GetFloat(ElapsedKey, 0f);
            set => SafePrefs.SetFloat(ElapsedKey, value);
        }

        public static int Combo
        {
            get => SafePrefs.GetInt(ComboKey, 1);
            set => SafePrefs.SetInt(ComboKey, value);
        }

        public static int BestCombo
        {
            get => SafePrefs.GetInt(BestComboKey, 1);
            set => SafePrefs.SetInt(BestComboKey, value);
        }

        public static int Deaths
        {
            get => SafePrefs.GetInt(DeathKey, 0);
            set => SafePrefs.SetInt(DeathKey, value);
        }

        public static int Score
        {
            get => SafePrefs.GetInt(ScoreKey, 0);
            set => SafePrefs.SetInt(ScoreKey, value);
        }

        public static int Locale
        {
            get => SafePrefs.GetInt(LocaleKey, 0);
            set => SafePrefs.SetInt(LocaleKey, value);
        }

        public static bool Muted
        {
            get => SafePrefs.GetBool(MutedKey, false);
            set => SafePrefs.SetBool(MutedKey, value);
        }

        public static float GetVolume(string parameter, float fallback) => SafePrefs.GetFloat(VolumePrefix + parameter, fallback);

        public static void SetVolume(string parameter, float value) => SafePrefs.SetFloat(VolumePrefix + parameter, value);

        public static Color GetColor(ColorType type, Color fallback)
        {
            string html = SafePrefs.GetString(ColorPrefix + type, "");
            return html.Length > 0 && ColorUtility.TryParseHtmlString("#" + html, out Color color) ? color : fallback;
        }

        public static void SetColor(ColorType type, Color color) => SafePrefs.SetString(ColorPrefix + type, ColorUtility.ToHtmlStringRGBA(color));

        public static void ResetProgress()
        {
            Level = 0;
            ElapsedTime = 0f;
            Combo = 1;
            BestCombo = 1;
            Deaths = 0;
            Save();
        }

        public static void Save() => SafePrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MigrateLegacyPrefs()
        {
            if (SafePrefs.GetBool(MigratedKey, false)) return;

            if (PlayerPrefs.HasKey("CurrentLevel")) Level = PlayerPrefs.GetInt("CurrentLevel");
            if (PlayerPrefs.HasKey("ElapsedTime")) ElapsedTime = PlayerPrefs.GetFloat("ElapsedTime");
            if (PlayerPrefs.HasKey("ComboMultiplier")) Combo = PlayerPrefs.GetInt("ComboMultiplier");
            if (PlayerPrefs.HasKey("HighestComboMultiplier")) BestCombo = PlayerPrefs.GetInt("HighestComboMultiplier");
            if (PlayerPrefs.HasKey("deathCount")) Deaths = PlayerPrefs.GetInt("deathCount");
            if (PlayerPrefs.HasKey("Score")) Score = PlayerPrefs.GetInt("Score");
            if (PlayerPrefs.HasKey("LocalKey")) Locale = PlayerPrefs.GetInt("LocalKey");
            MigrateLegacyColor(ColorType.Player, "PlayerColor");
            MigrateLegacyColor(ColorType.Platform, "PlatformColor");
            MigrateLegacyColor(ColorType.Background, "BackgroundColor");

            SafePrefs.SetBool(MigratedKey, true);
            Save();
        }

        private static void MigrateLegacyColor(ColorType type, string prefix)
        {
            if (!PlayerPrefs.HasKey(prefix + "R")) return;
            SetColor(type, new Color(
                PlayerPrefs.GetFloat(prefix + "R", 1f),
                PlayerPrefs.GetFloat(prefix + "G", 1f),
                PlayerPrefs.GetFloat(prefix + "B", 1f),
                PlayerPrefs.GetFloat(prefix + "A", 1f)));
        }
    }
}
