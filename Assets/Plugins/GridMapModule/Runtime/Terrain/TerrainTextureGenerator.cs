using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates procedural terrain textures from BiomeRegistrySO data.
    /// All colors, noise params, spots read from BiomeDef — zero hardcoded values.
    /// </summary>
    public static class TerrainTextureGenerator
    {
        /// <summary>从注册表生成所有地貌贴图，按 biomeId 索引</summary>
        public static Dictionary<int, Texture2D> GenerateBiomeTextures(BiomeRegistrySO registry, int seed)
        {
            var result = new Dictionary<int, Texture2D>();
            if (registry == null) return result;

            var rng = new System.Random(seed);
            foreach (var def in registry.biomes)
            {
                if (def == null) continue;

                Texture2D tex;
                if (def.customTexture != null)
                {
                    tex = def.customTexture;
                }
                else
                {
                    tex = GenerateFromDef(def, rng);
                }
                result[def.id] = tex;
            }
            return result;
        }

        /// <summary>旧版兼容：按数组索引生成</summary>
        public static Texture2D[] GenerateBiomeTextures(int seed)
        {
            var rng = new System.Random(seed);
            var textures = new Texture2D[8];
            // 使用默认参数生成
            for (int i = 0; i < 8; i++)
                textures[i] = GenerateDefault(rng, i);
            return textures;
        }

        /// <summary>旧版兼容（字典版）：无注册表时用默认参数生成，key 为 0~7</summary>
        public static Dictionary<int, Texture2D> GenerateBiomeTexturesDict(int seed)
        {
            var rng = new System.Random(seed);
            var result = new Dictionary<int, Texture2D>();
            for (int i = 0; i < 8; i++)
                result[i] = GenerateDefault(rng, i);
            return result;
        }

        private static Texture2D CreateTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        /// <summary>从 BiomeDef 配置生成贴图</summary>
        private static Texture2D GenerateFromDef(BiomeDef def, System.Random rng)
        {
            int size = 256;
            var tex = CreateTex(size);
            Color[] px = new Color[size * size];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // FBM noise using def params
                    float n = FBM(x + ox, y + oy, def.noiseScale, 4, 0.5f);
                    float detail = SNoise(x + ox, y + oy, def.noiseScale * 3f) * 0.15f;
                    float t = Mathf.Clamp01(n + detail);

                    // Blend between base color and variation color
                    Color c = Color.Lerp(def.color, def.variationColor, t * def.variationStrength);

                    px[y * size + x] = c;
                }
            }

            // Add spots if configured
            if (def.spotCount > 0)
            {
                AddSpots(px, size, def.spotColor, def.spotCount, rng, def.variationStrength);
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static void AddSpots(Color[] px, int size, Color spotColor, int count, System.Random rng, float strength)
        {
            for (int i = 0; i < count; i++)
            {
                int cx = rng.Next(size);
                int cy = rng.Next(size);
                float radius = (float)(rng.NextDouble() * 0.15 + 0.05) * size;
                float r2 = radius * radius;
                int range = Mathf.CeilToInt(radius);
                for (int dy = -range; dy <= range; dy++)
                {
                    for (int dx = -range; dx <= range; dx++)
                    {
                        float d2 = dx * dx + dy * dy;
                        if (d2 > r2) continue;
                        float blend = (1f - d2 / r2) * strength;
                        int pxIdx = (cy + dy + size) % size * size + (cx + dx + size) % size;
                        px[pxIdx] = Color.Lerp(px[pxIdx], spotColor, blend * 0.5f);
                    }
                }
            }
        }

        // ─── Noise helpers ───
        private static float SNoise(float x, float y, float scale)
        {
            return Mathf.PerlinNoise(x * scale, y * scale);
        }

        private static float FBM(float x, float y, float baseScale, int octaves, float persistence)
        {
            float total = 0, amp = 1, freq = 1, max = 0;
            for (int i = 0; i < octaves; i++)
            {
                total += Mathf.PerlinNoise(x * baseScale * freq, y * baseScale * freq) * amp;
                max += amp;
                amp *= persistence;
                freq *= 2;
            }
            return total / max;
        }

        /// <summary>旧版默认贴图生成（兼容无注册表的情况）</summary>
        private static Texture2D GenerateDefault(System.Random rng, int index)
        {
            var colors = new Color[] {
                new Color(0.04f, 0.10f, 0.28f), new Color(0.12f, 0.28f, 0.50f),
                new Color(0.68f, 0.60f, 0.38f), new Color(0.22f, 0.42f, 0.12f),
                new Color(0.14f, 0.32f, 0.10f), new Color(0.08f, 0.20f, 0.06f),
                new Color(0.32f, 0.28f, 0.22f), new Color(0.86f, 0.88f, 0.92f),
            };
            var variations = new Color[] {
                Color.Lerp(colors[0], Color.white, 0.1f), Color.Lerp(colors[1], Color.white, 0.1f),
                Color.Lerp(colors[2], Color.white, 0.15f), Color.Lerp(colors[3], Color.white, 0.2f),
                Color.Lerp(colors[4], Color.white, 0.15f), Color.Lerp(colors[5], Color.white, 0.1f),
                Color.Lerp(colors[6], Color.white, 0.2f), Color.Lerp(colors[7], Color.white, 0.1f),
            };
            Color baseC = colors[Mathf.Min(index, 7)];
            Color varC = variations[Mathf.Min(index, 7)];
            int size = 256;
            var tex = CreateTex(size);
            Color[] px = new Color[size * size];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.05f, 4, 0.5f);
                    px[y * size + x] = Color.Lerp(baseC, varC, n * 0.4f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Build splat texture from grid data</summary>
        public static Texture2D BuildSplatTexture(
            TerrainCell[,] grid, int mapW, int mapH,
            Dictionary<int, Texture2D> biomeTextures, int pixelsPerCell, bool showGrid)
        {
            int texW = mapW * pixelsPerCell;
            int texH = mapH * pixelsPerCell;
            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[texW * texH];

            for (int cy = 0; cy < mapH; cy++)
            {
                for (int cx = 0; cx < mapW; cx++)
                {
                    int biomeId = grid[cx, cy].biomeId;
                    Texture2D biomeTex = null;
                    if (biomeTextures != null && biomeTextures.ContainsKey(biomeId))
                        biomeTex = biomeTextures[biomeId];

                    for (int py = 0; py < pixelsPerCell; py++)
                    {
                        for (int px = 0; px < pixelsPerCell; px++)
                        {
                            Color c = Color.white;
                            if (biomeTex != null)
                            {
                                int tileW = biomeTex.width;
                                int sx = Mathf.RoundToInt((float)px / pixelsPerCell * tileW) % tileW;
                                int sy = Mathf.RoundToInt((float)py / pixelsPerCell * tileW) % tileW;
                                c = biomeTex.GetPixel(sx, sy);
                            }

                            if (showGrid && (px == 0 || py == 0))
                                c = Color.Lerp(c, new Color(0.1f, 0.1f, 0.1f, 1f), 0.35f);

                            int dstX = cx * pixelsPerCell + px;
                            int dstY = cy * pixelsPerCell + py;
                            pixels[dstY * texW + dstX] = c;
                        }
                    }
                }
            }

            // Multi-pixel boundary blending for smooth transitions
            if (pixelsPerCell >= 4)
            {
                var blended = (Color[])pixels.Clone();
                int blendRange = Mathf.Max(2, pixelsPerCell / 3);
                for (int cy = 0; cy < mapH; cy++)
                {
                    for (int cx = 0; cx < mapW; cx++)
                    {
                        // Right neighbor
                        if (cx < mapW - 1)
                        {
                            for (int py = 0; py < pixelsPerCell; py++)
                            {
                                for (int b = 0; b < blendRange; b++)
                                {
                                    int leftIdx = cy * pixelsPerCell * texW + py * texW + cx * pixelsPerCell + pixelsPerCell - 1 - b;
                                    int rightIdx = cy * pixelsPerCell * texW + py * texW + (cx + 1) * pixelsPerCell + b;
                                    float t = (float)(b + 1) / (blendRange + 1);
                                    blended[leftIdx] = Color.Lerp(pixels[leftIdx], pixels[rightIdx], t * 0.5f);
                                    blended[rightIdx] = Color.Lerp(pixels[rightIdx], pixels[leftIdx], t * 0.5f);
                                }
                            }
                        }
                        // Bottom neighbor
                        if (cy < mapH - 1)
                        {
                            for (int px = 0; px < pixelsPerCell; px++)
                            {
                                for (int b = 0; b < blendRange; b++)
                                {
                                    int topIdx = (cy * pixelsPerCell + pixelsPerCell - 1 - b) * texW + cx * pixelsPerCell + px;
                                    int botIdx = ((cy + 1) * pixelsPerCell + b) * texW + cx * pixelsPerCell + px;
                                    float t = (float)(b + 1) / (blendRange + 1);
                                    blended[topIdx] = Color.Lerp(pixels[topIdx], pixels[botIdx], t * 0.5f);
                                    blended[botIdx] = Color.Lerp(pixels[botIdx], pixels[topIdx], t * 0.5f);
                                }
                            }
                        }
                    }
                }
                pixels = blended;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // ─── 旧版数组版 BuildSplatTexture（兼容）──
        public static Texture2D BuildSplatTexture(
            TerrainCell[,] grid, int mapW, int mapH,
            Texture2D[] biomeTextures, int pixelsPerCell, bool showGrid)
        {
            int texW = mapW * pixelsPerCell;
            int texH = mapH * pixelsPerCell;
            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[texW * texH];

            for (int cy = 0; cy < mapH; cy++)
            {
                for (int cx = 0; cx < mapW; cx++)
                {
                    int biomeIdx = grid[cx, cy].biomeId;
                    if (biomeIdx < 0 || biomeIdx >= biomeTextures.Length) biomeIdx = 3;
                    var biomeTex = biomeTextures[biomeIdx];
                    Color[] biomePx = biomeTex.GetPixels();
                    int tileW = biomeTex.width;

                    for (int py = 0; py < pixelsPerCell; py++)
                    {
                        for (int px = 0; px < pixelsPerCell; px++)
                        {
                            float u = (float)px / pixelsPerCell * tileW;
                            float v = (float)py / pixelsPerCell * tileW;
                            int sx = Mathf.RoundToInt(u) % tileW;
                            int sy = Mathf.RoundToInt(v) % tileW;
                            Color c = biomePx[sy * tileW + sx];

                            int dstX = cx * pixelsPerCell + px;
                            int dstY = cy * pixelsPerCell + py;
                            pixels[dstY * texW + dstX] = c;
                        }
                    }
                }
            }

            if (pixelsPerCell >= 4)
            {
                var blended = (Color[])pixels.Clone();
                for (int cy = 0; cy < mapH; cy++)
                {
                    for (int cx = 0; cx < mapW; cx++)
                    {
                        if (cx < mapW - 1)
                        {
                            int bx = cx * pixelsPerCell + pixelsPerCell - 1;
                            for (int py = 0; py < pixelsPerCell; py++)
                            {
                                int by = cy * pixelsPerCell + py;
                                int i = by * texW + bx, ir = by * texW + bx + 1;
                                Color avg = (pixels[i] + pixels[ir]) * 0.5f;
                                blended[i] = avg; blended[ir] = avg;
                            }
                        }
                        if (cy < mapH - 1)
                        {
                            int by = cy * pixelsPerCell + pixelsPerCell - 1;
                            for (int px = 0; px < pixelsPerCell; px++)
                            {
                                int bx = cx * pixelsPerCell + px;
                                int i = by * texW + bx, id = (by + 1) * texW + bx;
                                Color avg = (pixels[i] + pixels[id]) * 0.5f;
                                blended[i] = avg; blended[id] = avg;
                            }
                        }
                    }
                }
                pixels = blended;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
