using System.Collections.Generic;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class SdkUiAssets
    {
        private static readonly Dictionary<int, Sprite> RoundedSprites = new Dictionary<int, Sprite>();
        private static Texture2D softShadow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RoundedSprites.Clear();
            softShadow = null;
        }

        public static Sprite Rounded(int radius)
        {
            radius = Mathf.Clamp(radius, 2, 64);
            if (RoundedSprites.TryGetValue(radius, out Sprite cached) && cached != null) return cached;

            int size = radius * 2 + 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GameSdkRounded" + radius,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                byte alpha = (byte)(Mathf.Clamp01(radius - distance + 0.5f) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            float border = radius + 1f;
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            RoundedSprites[radius] = sprite;
            return sprite;
        }

        public static Texture2D SoftShadow
        {
            get
            {
                if (softShadow != null) return softShadow;
                const int size = 64;
                softShadow = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "GameSdkShadow",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y)) / (size * 0.5f);
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)(Mathf.SmoothStep(0f, 1f, edge) * 255f));
                }
                softShadow.SetPixels32(pixels);
                softShadow.Apply(false, true);
                return softShadow;
            }
        }
    }
}
