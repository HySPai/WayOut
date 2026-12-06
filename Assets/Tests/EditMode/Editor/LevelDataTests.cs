using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Data-integrity tests for the manager prefabs: every <see cref="LevelEntry"/> on the Game Manager's
    /// <see cref="GameController"/> must reference a level prefab and a valid <see cref="PlayerData"/>.
    /// Audio data integrity lives in <see cref="AudioClipDataTests"/>.
    /// </summary>
    /// <remarks>Story type: Integration (data). Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class LevelDataTests
    {
        private const string GameManagerPath = "Assets/_Game/Prefabs/Managers/Game Manager.prefab";
        private const string LevelsFolder = "Assets/_Game/Prefabs/Levels";

        private static SerializedProperty LoadArray<T>(string prefabPath, string propertyName) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"Prefab not found: {prefabPath}");
            T component = prefab.GetComponentInChildren<T>(true);
            Assert.IsNotNull(component, $"{typeof(T).Name} not found on {prefabPath}");
            SerializedProperty array = new SerializedObject(component).FindProperty(propertyName);
            Assert.IsNotNull(array, $"Field '{propertyName}' not found on {typeof(T).Name}; was it renamed?");
            Assert.IsTrue(array.isArray, $"Field '{propertyName}' is not an array.");
            return array;
        }

        private static SerializedProperty LoadLevels() => LoadArray<GameController>(GameManagerPath, "levels");

        [Test]
        public void Levels_IsNotEmpty()
        {
            Assert.Greater(LoadLevels().arraySize, 0);
        }

        [Test]
        public void Levels_CountMatchesLevelPrefabFolder()
        {
            int prefabCount = AssetDatabase.FindAssets("t:Prefab", new[] { LevelsFolder }).Length;

            Assert.AreEqual(prefabCount, LoadLevels().arraySize, $"Level prefab count in {LevelsFolder} differs from GameController.levels length.");
        }

        [Test]
        public void EveryLevel_HasLevelPrefab()
        {
            SerializedProperty levels = LoadLevels();
            List<int> missing = new List<int>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("levelPrefab").objectReferenceValue == null) missing.Add(i + 1);
            }

            Assert.IsEmpty(missing, "Levels with null levelPrefab: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryLevel_HasPlayerData()
        {
            SerializedProperty levels = LoadLevels();
            List<int> missing = new List<int>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("playerData").objectReferenceValue == null) missing.Add(i + 1);
            }

            Assert.IsEmpty(missing, "Levels with null playerData: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryLevel_PlayerDataHasPositiveJumpTimeAndRunSpeed()
        {
            SerializedProperty levels = LoadLevels();
            List<string> invalid = new List<string>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                PlayerData data = levels.GetArrayElementAtIndex(i).FindPropertyRelative("playerData").objectReferenceValue as PlayerData;
                if (data == null) continue;
                if (data.jumpTimeToApex <= 0f || data.runMaxSpeed <= 0f || data.jumpForce <= 0f)
                    invalid.Add($"Level {i + 1} ({data.name})");
            }

            Assert.IsEmpty(invalid, "Levels with unusable PlayerData: " + string.Join(", ", invalid));
        }

        [Test]
        public void EveryLevel_LevelPrefabIsUnique()
        {
            SerializedProperty levels = LoadLevels();
            Dictionary<Object, int> seen = new Dictionary<Object, int>();
            List<string> duplicates = new List<string>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                Object prefab = levels.GetArrayElementAtIndex(i).FindPropertyRelative("levelPrefab").objectReferenceValue;
                if (prefab == null) continue;
                if (seen.TryGetValue(prefab, out int first)) duplicates.Add($"Level {i + 1} reuses level {first} ({prefab.name})");
                else seen[prefab] = i + 1;
            }

            Assert.IsEmpty(duplicates, string.Join("\n", duplicates));
        }

        [Test]
        public void EveryLevel_CameraSizeIsNonZero()
        {
            SerializedProperty levels = LoadLevels();
            List<int> zero = new List<int>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                if (Mathf.Approximately(levels.GetArrayElementAtIndex(i).FindPropertyRelative("cameraSize").floatValue, 0f)) zero.Add(i + 1);
            }

            Assert.IsEmpty(zero, "Levels with cameraSize 0: " + string.Join(", ", zero));
        }
    }
}
