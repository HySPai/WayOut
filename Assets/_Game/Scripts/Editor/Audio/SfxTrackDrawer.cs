using UnityEditor;
using UnityEngine;

namespace WayOut.EditorTools
{
    /// <summary>
    /// Vẽ <see cref="SfxTrack"/> trên một dòng: clip, slider âm lượng, khoảng pitch.
    /// </summary>
    [CustomPropertyDrawer(typeof(SfxTrack))]
    public class SfxTrackDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty clipProp = property.FindPropertyRelative("clip");
            SerializedProperty volumeProp = property.FindPropertyRelative("volume");
            SerializedProperty pitchProp = property.FindPropertyRelative("pitchRange");

            const float spacing = 6f;
            float pitchWidth = Mathf.Min(110f, position.width * 0.28f);
            float volumeWidth = Mathf.Min(130f, position.width * 0.3f);
            float clipWidth = position.width - volumeWidth - pitchWidth - spacing * 2f;

            Rect clipRect = new Rect(position.x, position.y, clipWidth, EditorGUIUtility.singleLineHeight);
            Rect volumeRect = new Rect(clipRect.xMax + spacing, position.y, volumeWidth, clipRect.height);
            Rect pitchRect = new Rect(volumeRect.xMax + spacing, position.y, pitchWidth, clipRect.height);

            EditorGUI.PropertyField(clipRect, clipProp, GUIContent.none);
            EditorGUI.Slider(volumeRect, volumeProp, 0f, 1f, GUIContent.none);

            Vector2 pitch = pitchProp.vector2Value;
            float half = (pitchRect.width - 2f) * 0.5f;
            EditorGUI.BeginChangeCheck();
            pitch.x = EditorGUI.FloatField(new Rect(pitchRect.x, pitchRect.y, half, pitchRect.height), pitch.x);
            pitch.y = EditorGUI.FloatField(new Rect(pitchRect.x + half + 2f, pitchRect.y, half, pitchRect.height), pitch.y);
            if (EditorGUI.EndChangeCheck()) pitchProp.vector2Value = pitch;

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }
}
