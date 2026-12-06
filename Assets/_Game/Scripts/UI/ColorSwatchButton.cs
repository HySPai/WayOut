using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WayOut
{
    /// <summary>
    /// Nút chọn màu trong shop màu. ColorController tạo từ prefab và gọi <see cref="Setup"/>.
    /// </summary>
    public sealed class ColorSwatchButton : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        [SerializeField] private Image swatch;
        [SerializeField, AutoRef] private Button button;

        public void Setup(Color color, UnityAction onClick)
        {
            swatch.color = color;
            button.onClick.AddListener(onClick);
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (swatch == null && transform.childCount > 0) swatch = transform.GetChild(0).GetComponent<Image>();
        }
#endif
    }
}
