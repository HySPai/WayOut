using UnityEditor;
using UnityEngine;

namespace WayOut.EditorTools
{
    /// <summary>
    /// Vẽ <see cref="BackgroundTrack"/> trên một dòng: clip và slider âm lượng.
    /// </summary>
    [CustomPropertyDrawer(typeof(BackgroundTrack))]
    public class BackgroundTrackDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty clipProp = property.FindPropertyRelative("clip");
            SerializedProperty volumeProp = property.FindPropertyRelative("volume");

            const float spacing = 6f;
            float volumeWidth = Mathf.Min(140f, position.width * 0.4f);
            float clipWidth = position.width - volumeWidth - spacing;

            Rect clipRect = new Rect(position.x, position.y, clipWidth, EditorGUIUtility.singleLineHeight);
            Rect volumeRect = new Rect(clipRect.xMax + spacing, position.y, volumeWidth, clipRect.height);

            EditorGUI.PropertyField(clipRect, clipProp, GUIContent.none);
            EditorGUI.Slider(volumeRect, volumeProp, 0f, 1f, GUIContent.none);

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }
}
