using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace YuHy.GameSdk.Editor
{
    [InitializeOnLoad]
    internal static class GameSdkConfigUtility
    {
        public const string ConfigFolder = "Assets/YuHyGameSdkData/Resources";
        public const string ConfigPath = ConfigFolder + "/GameSdkConfig.asset";

        static GameSdkConfigUtility()
        {
            EditorApplication.delayCall += () =>
            {
                if (!Application.isBatchMode) GetOrCreate();
            };
        }

        public static GameSdkConfig GetOrCreate()
        {
            GameSdkConfig config = AssetDatabase.LoadAssetAtPath<GameSdkConfig>(ConfigPath);
            if (config != null) return config;

            string existing = AssetDatabase.FindAssets("t:" + nameof(GameSdkConfig)).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if (!string.IsNullOrEmpty(existing)) return AssetDatabase.LoadAssetAtPath<GameSdkConfig>(existing);

            Directory.CreateDirectory(ConfigFolder);
            config = ScriptableObject.CreateInstance<GameSdkConfig>();
            config.gameName = PlayerSettings.productName;
            config.remoteDefaults = new List<RemoteDefault>
            {
                new RemoteDefault { key = RemoteKeys.InterstitialInterval, type = RemoteValueType.Number, value = "30" },
                new RemoteDefault { key = RemoteKeys.InterstitialFirstDelay, type = RemoteValueType.Number, value = "30" },
                new RemoteDefault { key = RemoteKeys.AppOpenOnResume, type = RemoteValueType.Bool, value = "true" },
            };
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameSdk] Created " + ConfigPath);
            return config;
        }

        [MenuItem("Tools/YuHy GameSdk/Select Config", false, 20)]
        private static void SelectConfig()
        {
            Selection.activeObject = GetOrCreate();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        public static string BuildFirebaseTemplate(GameSdkConfig config)
        {
            var builder = new StringBuilder();
            builder.Append("{\n  \"parameters\": {");
            bool first = true;
            foreach (RemoteDefault entry in config.remoteDefaults)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.key)) continue;
                builder.Append(first ? "\n" : ",\n");
                first = false;
                builder.Append("    ").Append(Quote(entry.key.Trim())).Append(": {\n");
                builder.Append("      \"defaultValue\": { \"value\": ").Append(Quote(entry.value ?? "")).Append(" },\n");
                builder.Append("      \"valueType\": ").Append(Quote(ValueType(entry.type))).Append("\n    }");
            }
            builder.Append("\n  }\n}\n");
            return builder.ToString();
        }

        private static string ValueType(RemoteValueType type)
        {
            switch (type)
            {
                case RemoteValueType.Number: return "NUMBER";
                case RemoteValueType.Bool: return "BOOLEAN";
                case RemoteValueType.Json: return "JSON";
                default: return "STRING";
            }
        }

        private static string Quote(string value)
        {
            var builder = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < 0x20) builder.Append("\\u").Append(((int)c).ToString("x4"));
                        else builder.Append(c);
                        break;
                }
            }
            return builder.Append('"').ToString();
        }
    }
}
