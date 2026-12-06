using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Guards that every <see cref="SceneNames"/> constant names a scene that exists and is enabled in Build Settings,
    /// so SceneLoader never asks for a scene that cannot load at runtime.
    /// </summary>
    /// <remarks>Story type: Integration (data). Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class SceneNamesTests
    {
        private const string ScenesFolder = "Assets/_Game/Scenes/";

        private static IEnumerable<string> SceneNameConstants()
        {
            foreach (FieldInfo field in typeof(SceneNames).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string)) yield return (string)field.GetRawConstantValue();
            }
        }

        [Test]
        public void SceneNames_HasConstants()
        {
            Assert.IsNotEmpty(new List<string>(SceneNameConstants()));
        }

        [TestCaseSource(nameof(SceneNameConstants))]
        public void SceneName_MatchesSceneFile(string sceneName)
        {
            string path = ScenesFolder + sceneName + ".unity";

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);

            Assert.IsNotNull(scene, $"No scene at {path}");
        }

        [TestCaseSource(nameof(SceneNameConstants))]
        public void SceneName_IsEnabledInBuildSettings(string sceneName)
        {
            bool found = false;
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && Path.GetFileNameWithoutExtension(scene.path) == sceneName)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, $"Scene '{sceneName}' is missing or disabled in Build Settings.");
        }

        [Test]
        public void BuildSettings_FirstSceneIsMainMenu()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

            Assert.IsNotEmpty(scenes);
            Assert.AreEqual(SceneNames.MainMenu, Path.GetFileNameWithoutExtension(scenes[0].path));
        }

        [Test]
        public void BuildSettings_EveryEnabledSceneFileExists()
        {
            List<string> missing = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) == null) missing.Add(scene.path);
            }

            Assert.IsEmpty(missing, string.Join("\n", missing));
        }
    }
}
