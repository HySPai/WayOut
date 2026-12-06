using System;
using UnityEngine;

namespace WayOut
{
    [Serializable]
    public struct ColorToSell
    {
        public Color color;
    }

    /// <summary>
    /// Màu người chơi / nền tảng / background do người chơi chọn. Lắng nghe <see cref="Changed"/> để cập nhật màu.
    /// Ví dụ: <c>ColorController.Instance.Changed += ApplyColor;</c>
    /// </summary>
    public sealed class ColorController : SingletonMonoBehaviour<ColorController>
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        [Header("Default colors")]
        [SerializeField] private Color defaultPlayerColor = Color.white;
        [SerializeField] private Color defaultPlatformColor = Color.white;
        [SerializeField] private Color defaultBackgroundColor = new Color(0.23137255f, 0.23529412f, 0.29411766f, 1f);

        [Header("Platform colors")]
        [SerializeField] private ColorSwatchButton platformSwatch;
        [SerializeField] private Transform platformColorParent;
        [SerializeField] private ColorToSell[] platformColors;

        [Header("Background colors")]
        [SerializeField] private ColorSwatchButton backgroundSwatch;
        [SerializeField] private Transform backgroundColorParent;
        [SerializeField] private ColorToSell[] backgroundColors;

        [Header("Player colors")]
        [SerializeField] private SpriteRenderer playerSprite;
        [SerializeField] private ColorSwatchButton playerSwatch;
        [SerializeField] private Transform playerColorParent;
        [SerializeField] private ColorToSell[] playerColors;

        private Color _playerColor = Color.white;
        private Color _platformColor = Color.white;
        private Color _backgroundColor = Color.white;

        public event Action Changed;

        public Color PlayerColor => _playerColor;
        public Color PlatformColor => _platformColor;
        public Color BackgroundColor => _backgroundColor;

        protected override void Awake()
        {
            base.Awake();
            _playerColor = SaveData.GetColor(ColorType.Player, defaultPlayerColor);
            _platformColor = SaveData.GetColor(ColorType.Platform, defaultPlatformColor);
            _backgroundColor = SaveData.GetColor(ColorType.Background, defaultBackgroundColor);
        }

        private void Start()
        {
            ApplyPlayerSprite();
            CreateButtons(platformColors, platformSwatch, platformColorParent, ColorType.Platform);
            CreateButtons(backgroundColors, backgroundSwatch, backgroundColorParent, ColorType.Background);
            CreateButtons(playerColors, playerSwatch, playerColorParent, ColorType.Player);
        }

        public Color Get(ColorType type)
        {
            switch (type)
            {
                case ColorType.Player: return _playerColor;
                case ColorType.Platform: return _platformColor;
                default: return _backgroundColor;
            }
        }

        public void Select(Color color, ColorType type)
        {
            switch (type)
            {
                case ColorType.Player:
                    _playerColor = color;
                    ApplyPlayerSprite();
                    break;
                case ColorType.Platform:
                    _platformColor = color;
                    break;
                default:
                    _backgroundColor = color;
                    break;
            }

            SaveData.SetColor(type, color);
            SaveData.Save();
            Changed?.Invoke();
        }

        private void ApplyPlayerSprite()
        {
            if (playerSprite != null) playerSprite.color = _playerColor;
        }

        private void CreateButtons(ColorToSell[] colors, ColorSwatchButton prefab, Transform parent, ColorType type)
        {
            if (prefab == null || parent == null) return;
            foreach (ColorToSell entry in colors)
            {
                Color color = entry.color;
                Instantiate(prefab, parent).Setup(color, () => Select(color, type));
            }
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (playerSprite == null)
            {
                GameObject tagged = EditorWire.FindTaggedInScene(this, "Player");
                if (tagged != null) playerSprite = tagged.GetComponentInChildren<SpriteRenderer>(true);
            }
        }
#endif
    }
}
