using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WayOut.EditorTools
{
    /// <summary>
    /// Áp style popup chung (Dim, Panel bo góc có viền, PopupView) cho một popup root có child "Panel".
    /// Native hiển thị bên phải màn hình qua <see cref="NativeSideShift"/> của PopupView, không nằm trong panel.
    /// Ví dụ: <c>PopupStyler.Style(root.transform.Find("Pause Game"), new Vector2(1600, 880), "pause");</c>
    /// </summary>
    public static class PopupStyler
    {
        private const string SpriteDir = "Assets/_Game/Art/Sprites/UI/";

        public static readonly Color PanelColor = new Color32(0x26, 0x27, 0x34, 0xF5);
        public static readonly Color FrameColor = new Color32(0x1C, 0x1D, 0x28, 0xFF);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.65f);

        /// <summary>
        /// Style popup <paramref name="popup"/>: thêm Dim, đặt Panel ở giữa với <paramref name="panelSize"/>, gán
        /// <paramref name="placement"/> làm nativePlacement của PopupView (rỗng: không hiện native). Xoá "Native Slot" cũ trong panel nếu có.
        /// </summary>
        public static void Style(Transform popup, Vector2 panelSize, string placement)
        {
            var root = (RectTransform)popup;
            Stretch(root);

            RectTransform panel = (RectTransform)popup.Find("Panel");
            Image dim = EnsureDim(popup);

            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = panelSize;
            Image panelImage = panel.GetComponent<Image>();
            panelImage.sprite = Load("ui_round_fill.png");
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PanelColor;
            panelImage.raycastTarget = true;
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.gameObject.AddComponent<CanvasGroup>();

            RectTransform border = EnsureChild(panel, "Border");
            StretchFill(border);
            Image borderImage = EnsureImage(border, "ui_round_outline.png", new Color(1f, 1f, 1f, 0.85f));
            borderImage.type = Image.Type.Sliced;
            border.SetSiblingIndex(0);

            Transform legacySlot = panel.Find("Native Slot");
            if (legacySlot != null) Object.DestroyImmediate(legacySlot.gameObject);

            System.Type popupType = typeof(PopupView);
            var view = (PopupView)popup.GetComponent(popupType);
            if (view == null) view = popup.gameObject.AddComponent<PopupView>();
            var so = new SerializedObject(view);
            so.FindProperty("dim").objectReferenceValue = dim;
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("panelGroup").objectReferenceValue = group;
            so.FindProperty("nativePlacement").stringValue = placement ?? string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image EnsureDim(Transform popup)
        {
            RectTransform dim = EnsureChild(popup, "Dim");
            StretchFill(dim);
            dim.offsetMin = new Vector2(-200f, -200f);
            dim.offsetMax = new Vector2(200f, 200f);
            dim.SetSiblingIndex(0);
            Image image = dim.GetComponent<Image>();
            if (image == null) image = dim.gameObject.AddComponent<Image>();
            image.sprite = null;
            image.color = DimColor;
            image.raycastTarget = true;
            return image;
        }

        private static Image EnsureImage(RectTransform rect, string sprite, Color color)
        {
            Image image = rect.GetComponent<Image>();
            if (image == null) image = rect.gameObject.AddComponent<Image>();
            image.sprite = Load(sprite);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform EnsureChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return (RectTransform)existing;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchFill(RectTransform rect) => Stretch(rect);

        private static Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + file);
    }
}
