using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Asserts that no GameObject in any prefab under Assets/_Game/Prefabs carries a missing (deleted or renamed) script.
    /// </summary>
    /// <remarks>Story type: Integration (data). Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class PrefabIntegrityTests
    {
        private const string PrefabsFolder = "Assets/_Game/Prefabs";

        private static string[] PrefabPaths()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsFolder });
            string[] paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            return paths;
        }

        private static string HierarchyPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }

        [Test]
        public void PrefabsFolder_ContainsPrefabs()
        {
            Assert.IsNotEmpty(PrefabPaths(), $"No prefabs found under {PrefabsFolder}.");
        }

        [Test]
        public void AllPrefabs_LoadSuccessfully()
        {
            List<string> failures = new List<string>();
            foreach (string path in PrefabPaths())
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) failures.Add(path);
            }

            Assert.IsEmpty(failures, "Prefabs that failed to load:\n" + string.Join("\n", failures));
        }

        [Test]
        public void AllPrefabs_HaveNoMissingScripts()
        {
            List<string> failures = new List<string>();
            foreach (string path in PrefabPaths())
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) continue;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                    if (missing > 0) failures.Add($"{path} -> {HierarchyPath(child)} ({missing} missing)");
                }
            }

            Assert.IsEmpty(failures, "Missing scripts:\n" + string.Join("\n", failures));
        }
    }
}
