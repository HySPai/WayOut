using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WayOut.EditorTools
{
    /// <summary>
    /// Tools > WayOut > Wire References: duyệt mọi prefab trong Assets/_Game và mọi scene trong Build Settings để
    /// gán field [AutoRef], gọi IAutoWire.AutoWire, xoá component mất script và sửa/xoá persistent call của UnityEvent
    /// trỏ tới hàm không còn tồn tại (chỉ xoá ở cấp scene để không lệch chỉ số override). Chạy lại an toàn: chỉ gán field đang trống.
    /// </summary>
    public static class ReferenceWiring
    {
        private const string PrefabFolder = "Assets/_Game";
        private const BindingFlags FieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<string, Dictionary<string, string>> MethodRenames = new Dictionary<string, Dictionary<string, string>>
        {
            ["WayOut.UIController"] = new Dictionary<string, string>
            {
                ["RestartLV"] = "RestartLevel",
                ["MuteButton"] = "ToggleMute",
                ["PauseGameButton"] = "TogglePause",
                ["StartGameButton"] = "StartGame",
                ["MainMenu"] = "BackToMainMenu",
            },
            ["WayOut.AdsController"] = new Dictionary<string, string>
            {
                ["DestroyBannerAd"] = "HideBanner",
                ["LoadBannerAd"] = "ShowBanner",
                ["ShowRewardedAd"] = "ShowRewardedSkip",
            },
            ["WayOut.SceneLoader"] = new Dictionary<string, string>
            {
                ["LoadSceneContinue"] = "LoadScene",
                ["LoadSceneNewGame"] = "StartNewGame",
            },
        };

        [MenuItem("Tools/WayOut/Wire References")]
        public static void WireAllMenu() => Debug.Log(WireAll());

        public static string WireAll()
        {
            var report = new StringBuilder("[WireReferences]\n");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "Cancelled";

            foreach (string path in PrefabPathsByDepth()) ProcessPrefab(path, report);
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled) ProcessScene(scene.path, report);
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static IEnumerable<string> PrefabPathsByDepth()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => AssetDatabase.GetDependencies(path, true).Count(d => d.EndsWith(".prefab")))
                .ThenBy(path => path, StringComparer.Ordinal);
        }

        private static void ProcessPrefab(string path, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int changes = Process(root, report, false);
                if (changes == 0) return;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine($"{path}: {changes}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ProcessScene(string path, StringBuilder report)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int changes = scene.GetRootGameObjects().Sum(root => Process(root, report, true));
            if (changes == 0) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine($"{path}: {changes}");
        }

        public static int Process(GameObject root, StringBuilder report, bool allowCallRemoval)
        {
            int changes = 0;
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = node.gameObject;
                foreach (Component component in go.GetComponents<Component>())
                {
                    if (component == null) continue;
                    changes += FixPersistentCalls(component, report, allowCallRemoval);
                    if (component is MonoBehaviour behaviour && component.GetType().Namespace == "WayOut") changes += Wire(behaviour);
                }

                changes += RemoveMissingScripts(go, report);
            }

            return changes;
        }

        private static int RemoveMissingScripts(GameObject go, StringBuilder report)
        {
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missing == 0) return 0;
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            if (removed < missing) report.AppendLine($"  ! {go.name}: còn {missing - removed} missing script (nằm trong prefab gốc)");
            return removed;
        }

        private static int Wire(MonoBehaviour behaviour)
        {
            int changes = 0;
            var serialized = new SerializedObject(behaviour);
            for (Type type = behaviour.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(FieldFlags))
                {
                    var attribute = field.GetCustomAttribute<AutoRefAttribute>();
                    if (attribute == null) continue;
                    SerializedProperty property = serialized.FindProperty(field.Name);
                    if (property == null) continue;
                    changes += property.isArray
                        ? WireArray(behaviour, property, ElementType(field.FieldType), attribute.Scope)
                        : WireSingle(behaviour, property, field.FieldType, attribute.Scope);
                }
            }

            if (changes > 0) serialized.ApplyModifiedPropertiesWithoutUndo();

            if (behaviour is IAutoWire wire)
            {
                string before = Snapshot(behaviour);
                wire.AutoWire();
                if (Snapshot(behaviour) != before)
                {
                    EditorUtility.SetDirty(behaviour);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
                    changes++;
                }
            }

            return changes;
        }

        private static string Snapshot(UnityEngine.Object target)
        {
            var builder = new StringBuilder();
            SerializedProperty property = new SerializedObject(target).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    builder.Append(property.propertyPath).Append('=').Append(property.objectReferenceValue != null ? property.objectReferenceValue.GetHashCode() : 0).Append(';');
            }

            return builder.ToString();
        }

        private static int WireSingle(Component owner, SerializedProperty property, Type type, AutoRefScope scope)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != null) return 0;
            Component found = scope switch
            {
                AutoRefScope.Children => owner.GetComponentInChildren(type, true),
                AutoRefScope.Parent => owner.GetComponentInParent(type, true),
                _ => owner.GetComponent(type),
            };
            if (found == null) return 0;
            property.objectReferenceValue = found;
            return 1;
        }

        private static int WireArray(Component owner, SerializedProperty property, Type type, AutoRefScope scope)
        {
            if (type == null || property.arraySize > 0) return 0;
            Component[] found = scope switch
            {
                AutoRefScope.Children => owner.GetComponentsInChildren(type, true),
                AutoRefScope.Parent => owner.GetComponentsInParent(type, true),
                _ => owner.GetComponents(type),
            };
            if (found.Length == 0) return 0;
            property.arraySize = found.Length;
            for (int i = 0; i < found.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            return 1;
        }

        private static Type ElementType(Type type)
        {
            if (type.IsArray) return type.GetElementType();
            return type.IsGenericType ? type.GetGenericArguments()[0] : null;
        }

        private static int FixPersistentCalls(Component component, StringBuilder report, bool allowRemoval)
        {
            var serialized = new SerializedObject(component);
            var callLists = new List<SerializedProperty>();
            SerializedProperty iterator = serialized.GetIterator();
            while (iterator.Next(true))
            {
                if (iterator.isArray && iterator.propertyPath.EndsWith("m_PersistentCalls.m_Calls", StringComparison.Ordinal)) callLists.Add(iterator.Copy());
            }

            int changes = 0;
            foreach (SerializedProperty calls in callLists)
            {
                for (int i = calls.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty call = calls.GetArrayElementAtIndex(i);
                    UnityEngine.Object target = call.FindPropertyRelative("m_Target").objectReferenceValue;
                    SerializedProperty method = call.FindPropertyRelative("m_MethodName");
                    SerializedProperty typeName = call.FindPropertyRelative("m_TargetAssemblyTypeName");

                    if (target == null)
                    {
                        if (!allowRemoval || string.IsNullOrEmpty(method.stringValue)) continue;
                        report.AppendLine($"  - {component.name}: bỏ call {method.stringValue} (target trống)");
                        calls.DeleteArrayElementAtIndex(i);
                        changes++;
                        continue;
                    }

                    Type targetType = target.GetType();
                    if (MethodRenames.TryGetValue(targetType.FullName ?? "", out var renames) && renames.TryGetValue(method.stringValue, out string renamed))
                    {
                        method.stringValue = renamed;
                        changes++;
                    }

                    if (!HasPublicMethod(targetType, method.stringValue))
                    {
                        if (!allowRemoval) continue;
                        report.AppendLine($"  - {component.name}: bỏ call {targetType.Name}.{method.stringValue}");
                        calls.DeleteArrayElementAtIndex(i);
                        changes++;
                        continue;
                    }

                    string expectedType = $"{targetType.FullName}, {targetType.Assembly.GetName().Name}";
                    if (typeName != null && typeName.stringValue != expectedType)
                    {
                        typeName.stringValue = expectedType;
                        changes++;
                    }
                }
            }

            if (changes > 0) serialized.ApplyModifiedPropertiesWithoutUndo();
            return changes;
        }

        private static bool HasPublicMethod(Type type, string name) =>
            type.GetMethods(BindingFlags.Instance | BindingFlags.Public).Any(m => m.Name == name);
    }
}
