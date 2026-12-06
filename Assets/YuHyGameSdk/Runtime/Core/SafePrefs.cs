using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class SafePrefs
    {
        private const string HashSuffix = "__h";

        public static event Action<string> Tampered;

        public static bool HasKey(string key) => PlayerPrefs.HasKey(key);

        public static void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key + HashSuffix);
        }

        public static void Save() => PlayerPrefs.Save();

        public static void SetString(string key, string value)
        {
            value ??= "";
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.SetString(key + HashSuffix, Hash(key, value));
        }

        public static string GetString(string key, string fallback = "")
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;
            string value = PlayerPrefs.GetString(key, fallback);
            if (PlayerPrefs.GetString(key + HashSuffix, "") == Hash(key, value)) return value;
            GLog.Warning($"SafePrefs: value of '{key}' was modified outside the game.");
            Tampered?.Invoke(key);
            return fallback;
        }

        public static void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));
        public static void SetLong(string key, long value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));
        public static void SetFloat(string key, float value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));
        public static void SetDouble(string key, double value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));
        public static void SetBool(string key, bool value) => SetString(key, value ? "1" : "0");

        public static int GetInt(string key, int fallback = 0) =>
            int.TryParse(GetString(key, null), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

        public static long GetLong(string key, long fallback = 0) =>
            long.TryParse(GetString(key, null), NumberStyles.Integer, CultureInfo.InvariantCulture, out long v) ? v : fallback;

        public static float GetFloat(string key, float fallback = 0f) =>
            float.TryParse(GetString(key, null), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

        public static double GetDouble(string key, double fallback = 0d) =>
            double.TryParse(GetString(key, null), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;

        public static bool GetBool(string key, bool fallback = false)
        {
            string value = GetString(key, null);
            return value == null ? fallback : value == "1";
        }

        private static string Hash(string key, string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Application.identifier + "|gsdk|" + key + "=" + value));
                return Convert.ToBase64String(bytes, 0, 12);
            }
        }
    }
}
