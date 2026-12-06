using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace WayOut.EditorTools
{
    /// <summary>
    /// Tools > WayOut > Build Bitmap Font: dựng TMP_FontAsset dạng bitmap từ atlas lưới ô cố định do
    /// tools/font/build_font_atlas.py sinh ra (WayOutFont.png + WayOutFont.layout.json). Vị trí ô, pen và baseline lấy từ JSON,
    /// còn khung glyph được quét lại từ pixel PNG nên có thể vẽ lại atlas trong Photoshop (giữ nét trong ô) rồi build lại.
    /// Asset được cập nhật tại chỗ để giữ GUID, mọi tham chiếu tới font không bị mất.
    /// </summary>
    public static class BitmapFontBuilder
    {
        /// <summary>Thư mục chứa atlas, layout và font asset.</summary>
        public const string Folder = "Assets/_Game/Art/Fonts/Bitmap";
        /// <summary>Atlas PNG (RGBA, lưới ô cố định).</summary>
        public const string TexturePath = Folder + "/WayOutFont.png";
        /// <summary>Layout JSON do build_font_atlas.py sinh ra.</summary>
        public const string LayoutPath = Folder + "/WayOutFont.layout.json";
        /// <summary>TMP font asset được tạo hoặc cập nhật tại chỗ.</summary>
        public const string FontAssetPath = Folder + "/WayOut Bitmap.asset";
        /// <summary>Font SDF dùng làm fallback cho ký tự không có trong atlas (bỏ qua nếu không tồn tại).</summary>
        public const string FallbackFontPath = "Assets/_Game/Art/Fonts/WayOut SDF.asset";

        private const string FamilyName = "WayOut Bitmap";
        private const string MaterialName = FamilyName + " Material";
        private static readonly string[] ShaderNames = { "TextMeshPro/Bitmap Custom Atlas", "TextMeshPro/Bitmap", "TextMeshPro/Mobile/Bitmap" };

        [Serializable]
        private class Layout
        {
            public int textureWidth;
            public int textureHeight;
            public int cellWidth;
            public int cellHeight;
            public int columns;
            public int baselineFromTop;
            public int pointSize;
            public int unitsPerEm;
            public float ascent;
            public float descent;
            public float lineHeight;
            public float capHeight;
            public float xHeight;
            public float underlineOffset;
            public float underlineThickness;
            public float tabWidth;
            public int gap;
            public GlyphEntry[] glyphs;
        }

        [Serializable]
        private class GlyphEntry
        {
            public int unicode;
            public int cellX;
            public int cellY;
            public int penX;
            public int baselineY;
            public float advance;
        }

        [MenuItem("Tools/WayOut/Build Bitmap Font")]
        public static void BuildMenu()
        {
            string report = Build();
            if (report.StartsWith("Error", StringComparison.Ordinal)) Debug.LogError(report);
            else Debug.Log(report);
        }

        /// <summary>
        /// Đọc PNG + layout JSON, chỉnh import setting của PNG rồi tạo/cập nhật font asset. Mọi kiểm tra chạy trước khi
        /// chạm vào asset nên lỗi đầu vào không làm hỏng font asset hiện có.
        /// </summary>
        /// <returns>Báo cáo kết quả; bắt đầu bằng "Error" nếu thất bại.</returns>
        public static string Build()
        {
            if (!File.Exists(TexturePath)) return $"Error [BitmapFont]: thiếu {TexturePath}. Chạy tools/font/build_font_atlas.py trước.";
            if (!File.Exists(LayoutPath)) return $"Error [BitmapFont]: thiếu {LayoutPath}. Chạy tools/font/build_font_atlas.py trước.";

            Layout layout;
            try
            {
                layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath, Encoding.UTF8));
            }
            catch (Exception e)
            {
                return $"Error [BitmapFont]: không đọc được {LayoutPath}: {e.Message}";
            }

            string layoutError = Validate(layout);
            if (layoutError != null) return $"Error [BitmapFont]: {layoutError}";

            Shader shader = ShaderNames.Select(Shader.Find).FirstOrDefault(s => s != null);
            if (shader == null) return $"Error [BitmapFont]: không tìm thấy shader {string.Join(" / ", ShaderNames)}.";

            if (!TryScanGlyphs(layout, out List<Glyph> glyphs, out int emptyCount, out string scanError)) return $"Error [BitmapFont]: {scanError}";

            bool reimported = ConfigureTextureImporter(layout);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (texture == null) return $"Error [BitmapFont]: {TexturePath} không import được thành Texture2D.";

            bool created = false;
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset == null)
            {
                if (File.Exists(FontAssetPath)) return $"Error [BitmapFont]: {FontAssetPath} tồn tại nhưng không phải TMP_FontAsset.";
                fontAsset = ScriptableObject.CreateInstance<TMP_FontAsset>();
                fontAsset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
                AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
                created = true;
            }

            Material material = EnsureMaterial(fontAsset, shader, texture, layout);
            Apply(fontAsset, layout, glyphs, texture, material);
            bool fallbackAdded = EnsureFallback(fontAsset);

            fontAsset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, fontAsset);

            var report = new StringBuilder("[BitmapFont]\n");
            report.AppendLine($"{(created ? "Tạo" : "Cập nhật")} {FontAssetPath}: {glyphs.Count} glyph, atlas {layout.textureWidth}x{layout.textureHeight}, shader {shader.name}");
            if (reimported) report.AppendLine($"  Đã chỉnh import setting của {TexturePath}");
            if (emptyCount > 0) report.AppendLine($"  {emptyCount} ô trống (khoảng trắng hoặc đã bị xoá nét)");
            if (fallbackAdded) report.AppendLine($"  Thêm fallback {FallbackFontPath}");
            return report.ToString();
        }

        private static string Validate(Layout layout)
        {
            if (layout == null || layout.glyphs == null || layout.glyphs.Length == 0) return "layout JSON không có glyph nào.";
            if (layout.textureWidth <= 0 || layout.textureHeight <= 0 || layout.cellWidth <= 0 || layout.cellHeight <= 0) return "kích thước atlas/ô không hợp lệ.";
            if (layout.pointSize <= 0) return "pointSize không hợp lệ.";
            var seen = new HashSet<int>();
            foreach (GlyphEntry entry in layout.glyphs)
            {
                if (entry.unicode <= 0) return "glyph thiếu mã unicode.";
                if (!seen.Add(entry.unicode)) return $"ký tự U+{entry.unicode:X4} bị lặp.";
                if (entry.cellX < 0 || entry.cellY < 0 || entry.cellX + layout.cellWidth > layout.textureWidth || entry.cellY + layout.cellHeight > layout.textureHeight)
                    return $"ô của U+{entry.unicode:X4} nằm ngoài atlas.";
            }

            return null;
        }

        private static bool TryScanGlyphs(Layout layout, out List<Glyph> glyphs, out int emptyCount, out string error)
        {
            glyphs = new List<Glyph>(layout.glyphs.Length);
            emptyCount = 0;
            error = null;

            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(TexturePath), false))
                {
                    error = $"không giải mã được {TexturePath}.";
                    return false;
                }

                if (image.width != layout.textureWidth || image.height != layout.textureHeight)
                {
                    error = $"PNG {image.width}x{image.height} khác layout {layout.textureWidth}x{layout.textureHeight}. Không đổi kích thước canvas khi vẽ lại, hoặc chạy lại build_font_atlas.py.";
                    return false;
                }

                Color32[] pixels = image.GetPixels32();
                int width = image.width;
                int height = image.height;

                foreach (GlyphEntry entry in layout.glyphs)
                {
                    int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                    for (int top = entry.cellY; top < entry.cellY + layout.cellHeight; top++)
                    {
                        int rowStart = (height - 1 - top) * width;
                        for (int x = entry.cellX; x < entry.cellX + layout.cellWidth; x++)
                        {
                            if (pixels[rowStart + x].a == 0) continue;
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (top < minY) minY = top;
                            if (top > maxY) maxY = top;
                        }
                    }

                    GlyphMetrics metrics;
                    GlyphRect rect;
                    if (maxX < 0)
                    {
                        emptyCount++;
                        metrics = new GlyphMetrics(0, 0, 0, 0, entry.advance);
                        rect = new GlyphRect(0, 0, 0, 0);
                    }
                    else
                    {
                        int w = maxX - minX + 1;
                        int h = maxY - minY + 1;
                        metrics = new GlyphMetrics(w, h, minX - entry.penX, entry.baselineY - minY, entry.advance);
                        rect = new GlyphRect(minX, height - (minY + h), w, h);
                    }

                    glyphs.Add(new Glyph((uint)entry.unicode, metrics, rect, 1f, 0));
                }

                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        private static bool ConfigureTextureImporter(Layout layout)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            int maxSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(layout.textureWidth, layout.textureHeight)));
            bool changed = false;

            void Set<T>(T current, T wanted, Action<T> setter)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
                setter(wanted);
                changed = true;
            }

            Set(importer.textureType, TextureImporterType.Default, v => importer.textureType = v);
            Set(importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(importer.sRGBTexture, true, v => importer.sRGBTexture = v);
            Set(importer.alphaSource, TextureImporterAlphaSource.FromInput, v => importer.alphaSource = v);
            Set(importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set(importer.npotScale, TextureImporterNPOTScale.None, v => importer.npotScale = v);
            Set(importer.isReadable, false, v => importer.isReadable = v);
            Set(importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(importer.filterMode, FilterMode.Bilinear, v => importer.filterMode = v);
            Set(importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set(importer.textureCompression, TextureImporterCompression.Uncompressed, v => importer.textureCompression = v);
            if (importer.maxTextureSize < maxSize)
            {
                importer.maxTextureSize = maxSize;
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
            return changed;
        }

        private static Material EnsureMaterial(TMP_FontAsset fontAsset, Shader shader, Texture2D texture, Layout layout)
        {
            Material material = AssetDatabase.LoadAllAssetsAtPath(FontAssetPath).OfType<Material>().FirstOrDefault();
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.AddObjectToAsset(material, fontAsset);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.name = MaterialName;
            material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_TextureWidth")) material.SetFloat("_TextureWidth", layout.textureWidth);
            if (material.HasProperty("_TextureHeight")) material.SetFloat("_TextureHeight", layout.textureHeight);
            return material;
        }

        private static void Apply(TMP_FontAsset fontAsset, Layout layout, List<Glyph> glyphs, Texture2D texture, Material material)
        {
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.isMultiAtlasTexturesEnabled = false;
            fontAsset.material = material;
            fontAsset.atlasTextures = new[] { texture };
            fontAsset.faceInfo = BuildFaceInfo(layout);

            fontAsset.glyphTable.Clear();
            fontAsset.glyphTable.AddRange(glyphs);
            fontAsset.characterTable.Clear();
            foreach (Glyph glyph in glyphs) fontAsset.characterTable.Add(new TMP_Character(glyph.index, fontAsset, glyph));

            var serialized = new SerializedObject(fontAsset);
            serialized.FindProperty("m_Version").stringValue = "1.1.0";
            serialized.FindProperty("m_AtlasWidth").intValue = layout.textureWidth;
            serialized.FindProperty("m_AtlasHeight").intValue = layout.textureHeight;
            serialized.FindProperty("m_AtlasPadding").intValue = Mathf.Max(1, layout.gap);
            serialized.FindProperty("m_AtlasRenderMode").intValue = (int)GlyphRenderMode.SMOOTH;
            serialized.FindProperty("m_AtlasTextureIndex").intValue = 0;
            serialized.FindProperty("m_SourceFontFile").objectReferenceValue = null;
            serialized.FindProperty("m_SourceFontFileGUID").stringValue = string.Empty;
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serialized.FindProperty("m_GetFontFeatures").boolValue = false;
            serialized.FindProperty("m_UsedGlyphRects").arraySize = 0;
            serialized.FindProperty("m_FreeGlyphRects").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static FaceInfo BuildFaceInfo(Layout layout)
        {
            float meanLine = layout.xHeight;
            float thickness = Mathf.Max(1f, layout.underlineThickness);
            return new FaceInfo
            {
                familyName = FamilyName,
                styleName = "Regular",
                pointSize = layout.pointSize,
                scale = 1f,
                lineHeight = layout.lineHeight,
                ascentLine = layout.ascent,
                capLine = layout.capHeight,
                meanLine = meanLine,
                baseline = 0f,
                descentLine = -layout.descent,
                superscriptOffset = layout.ascent,
                superscriptSize = 0.5f,
                subscriptOffset = -layout.descent,
                subscriptSize = 0.5f,
                underlineOffset = layout.underlineOffset,
                underlineThickness = thickness,
                strikethroughOffset = meanLine / 2.5f,
                strikethroughThickness = thickness,
                tabWidth = layout.tabWidth,
            };
        }

        private static bool EnsureFallback(TMP_FontAsset fontAsset)
        {
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            if (fallback == null || fallback == fontAsset) return false;
            fontAsset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            fontAsset.fallbackFontAssetTable.RemoveAll(f => f == null);
            if (fontAsset.fallbackFontAssetTable.Contains(fallback)) return false;
            fontAsset.fallbackFontAssetTable.Add(fallback);
            return true;
        }
    }
}
