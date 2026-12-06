using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace YuHy.GameSdk
{
    public sealed class SdkPopupButton
    {
        public string Label;
        public Action OnClick;
        public bool KeepOpen;
        public bool Primary;

        public SdkPopupButton(string label, Action onClick = null, bool primary = false, bool keepOpen = false)
        {
            Label = label;
            OnClick = onClick;
            Primary = primary;
            KeepOpen = keepOpen;
        }
    }

    public sealed class SdkPopup
    {
        private const float PanelMaxWidth = 900f;
        private const int PanelRadius = 36;
        private const int ButtonRadius = 28;
        private const float OpenDuration = 0.22f;
        private const float CloseDuration = 0.14f;

        private static readonly List<SdkPopup> Open = new List<SdkPopup>();
        private static Canvas canvas;
        private static CanvasScaler scaler;
        private static GameObject ownEventSystem;
        private static Font builtinFont;

        private GameObject root;
        private CanvasGroup group;
        private RectTransform panel;
        private bool closing;

        public bool IsOpen => root != null && !closing;

        public static int OpenCount => Open.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Open.Clear();
            canvas = null;
            scaler = null;
            ownEventSystem = null;
        }

        public static SdkPopup Show(string title, string message, params SdkPopupButton[] buttons)
        {
            var popup = new SdkPopup();
            popup.Build(title, message, buttons ?? Array.Empty<SdkPopupButton>());
            Open.Add(popup);
            popup.Animate(true);
            return popup;
        }

        public void Close()
        {
            if (root == null || closing) return;
            closing = true;
            group.interactable = false;
            group.blocksRaycasts = false;
            Animate(false);
        }

        private void Destroy()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
            Open.Remove(this);
            if (Open.Count == 0 && ownEventSystem != null)
            {
                UnityEngine.Object.Destroy(ownEventSystem);
                ownEventSystem = null;
            }
        }

        private static GameSdkConfig Theme => GameSdk.Config != null ? GameSdk.Config : GameSdk.LoadConfig();

        private async void Animate(bool opening)
        {
            bool animate = Theme.uiAnimate;
            float duration = opening ? OpenDuration : CloseDuration;
            float elapsed = 0f;
            try
            {
                while (animate && elapsed < duration && root != null)
                {
                    float t = Mathf.Clamp01(elapsed / duration);
                    Apply(opening ? t : 1f - t, opening);
                    await Awaitable.NextFrameAsync();
                    elapsed += Time.unscaledDeltaTime;
                }
            }
            catch (OperationCanceledException)
            {
            }

            if (root == null) return;
            if (opening) Apply(1f, true);
            else Destroy();
        }

        private void Apply(float t, bool opening)
        {
            group.alpha = opening ? 1f - Mathf.Pow(1f - t, 3f) : t;
            float scale = opening ? Mathf.LerpUnclamped(0.86f, 1f, EaseOutBack(t)) : Mathf.Lerp(0.94f, 1f, t);
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        private void Build(string title, string message, SdkPopupButton[] buttons)
        {
            GameSdkConfig theme = Theme;
            EnsureCanvas();
            EnsureEventSystem();
            AdaptToOrientation();

            root = new GameObject("SdkPopup", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            root.transform.SetAsLastSibling();
            Stretch((RectTransform)root.transform);
            group = root.AddComponent<CanvasGroup>();
            Image dim = root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);

            Vector2 canvasSize = ((RectTransform)canvas.transform).rect.size;
            float width = Mathf.Min(PanelMaxWidth, Mathf.Max(480f, scaler.referenceResolution.x - 140f));
            if (canvasSize.x > 0f) width = Mathf.Min(width, canvasSize.x - 80f);

            var panelGo = new GameObject("Panel", typeof(RectTransform));
            panelGo.transform.SetParent(root.transform, false);
            panel = (RectTransform)panelGo.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(width, 0f);

            var shadowGo = new GameObject("Shadow", typeof(RectTransform));
            shadowGo.transform.SetParent(panel, false);
            var shadowRect = (RectTransform)shadowGo.transform;
            shadowRect.anchorMin = Vector2.zero;
            shadowRect.anchorMax = Vector2.one;
            shadowRect.offsetMin = new Vector2(-48f, -64f);
            shadowRect.offsetMax = new Vector2(48f, 32f);
            RawImage shadow = shadowGo.AddComponent<RawImage>();
            shadow.texture = SdkUiAssets.SoftShadow;
            shadow.color = new Color(0f, 0f, 0f, 0.55f);
            shadow.raycastTarget = false;
            shadowGo.AddComponent<LayoutElement>().ignoreLayout = true;

            Image background = panelGo.AddComponent<Image>();
            background.sprite = SdkUiAssets.Rounded(PanelRadius);
            background.type = Image.Type.Sliced;
            background.color = theme.uiPanelColor;

            VerticalLayoutGroup layout = panelGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(64, 64, 64, 56);
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panelGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (!string.IsNullOrEmpty(title)) CreateText(panel, title, 62, FontStyle.Bold, theme.uiTextColor);
            if (!string.IsNullOrEmpty(message))
            {
                Color body = theme.uiTextColor;
                body.a *= 0.82f;
                CreateText(panel, message, 42, FontStyle.Normal, body).lineSpacing = 1.15f;
            }

            int count = 0;
            foreach (SdkPopupButton spec in buttons) if (spec != null) count++;
            if (count == 0) return;

            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(panel, false);
            spacer.AddComponent<LayoutElement>().preferredHeight = 8f;

            bool vertical = count >= 3;
            var row = new GameObject("Buttons", typeof(RectTransform));
            row.transform.SetParent(panel, false);
            HorizontalOrVerticalLayoutGroup rowLayout = vertical ? row.AddComponent<VerticalLayoutGroup>() : (HorizontalOrVerticalLayoutGroup)row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = vertical ? 20f : 28f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;
            row.AddComponent<LayoutElement>().preferredHeight = vertical ? count * 132f + (count - 1) * 20f : 132f;

            foreach (SdkPopupButton spec in buttons)
                if (spec != null) CreateButton(row.transform, spec, theme, vertical);
        }

        private void CreateButton(Transform parent, SdkPopupButton spec, GameSdkConfig theme, bool vertical)
        {
            var go = new GameObject(spec.Label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (vertical) go.AddComponent<LayoutElement>().preferredHeight = 132f;
            Image background = go.AddComponent<Image>();
            background.sprite = SdkUiAssets.Rounded(ButtonRadius);
            background.type = Image.Type.Sliced;
            background.color = spec.Primary ? theme.uiPrimaryColor : theme.uiSecondaryColor;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            Text label = CreateText(go.transform, spec.Label, 44, FontStyle.Bold, theme.uiTextColor);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 26;
            label.resizeTextMaxSize = 44;
            var labelRect = (RectTransform)label.transform;
            Stretch(labelRect);
            labelRect.offsetMin = new Vector2(20f, 0f);
            labelRect.offsetMax = new Vector2(-20f, 0f);

            button.onClick.AddListener(() =>
            {
                if (closing) return;
                if (!spec.KeepOpen) Close();
                try
                {
                    spec.OnClick?.Invoke();
                }
                catch (Exception e)
                {
                    GLog.Exception(e);
                }
            });
        }

        private static Text CreateText(Transform parent, string content, int size, FontStyle style, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = ResolveFont();
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Font ResolveFont()
        {
            GameSdkConfig theme = Theme;
            if (theme.uiFont != null) return theme.uiFont;
            return builtinFont != null ? builtinFont : builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureCanvas()
        {
            if (canvas != null) return;
            var go = new GameObject("[GameSdk UI]", typeof(RectTransform));
            UnityEngine.Object.DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        private static void AdaptToOrientation()
        {
            bool landscape = Screen.width > Screen.height;
            scaler.referenceResolution = landscape ? new Vector2(1920f, 1080f) : new Vector2(1080f, 1920f);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || ownEventSystem != null) return;
            ownEventSystem = new GameObject("[GameSdk EventSystem]", typeof(EventSystem));
            UnityEngine.Object.DontDestroyOnLoad(ownEventSystem);
#if ENABLE_INPUT_SYSTEM
            ownEventSystem.AddComponent<InputSystemUIInputModule>();
#else
            ownEventSystem.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
