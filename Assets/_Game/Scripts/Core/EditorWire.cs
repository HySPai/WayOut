#if UNITY_EDITOR
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Tiện ích tìm reference trong cùng scene/prefab, chỉ dùng trong IAutoWire (Editor).
    /// Ví dụ: <c>player = EditorWire.FindInScene&lt;PlayerMovement&gt;(this);</c>
    /// </summary>
    public static class EditorWire
    {
        public static T FindInScene<T>(Component owner) where T : Component
        {
            foreach (GameObject root in owner.gameObject.scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }

            return null;
        }

        public static GameObject FindTaggedInScene(Component owner, string tag)
        {
            foreach (GameObject root in owner.gameObject.scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.CompareTag(tag)) return child.gameObject;
                }
            }

            return null;
        }
    }
}
#endif
