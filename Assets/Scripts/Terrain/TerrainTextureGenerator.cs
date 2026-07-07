using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates procedural seamless tileable textures for each biome type.
    /// Each texture has multi-layer noise for natural surface variation.
    /// </summary>
    public static class TerrainTextureGenerator
    {
        private const int TexSize = 128;

        /// <summary>Generate all 8 biome textures as a single atlas (8 tiles in a row).</summary>
        public static Texture2D[] GenerateBiomeTextures(int seed)
        {
            var rng = new System.Random(seed);
            Texture2D[] textures = new Texture2D[8];

            textures[0] = GenerateWaterTexture(rng, deep: true);
            textures[1] = GenerateWaterTexture(rng, deep: false);
            textures[2] = GenerateSandTexture(rng);
            textures[3] = GenerateGrassTexture(rng);
            textures[4] = GenerateForestFloorTexture(rng);
            textures[5] = GenerateDenseForestFloorTexture(rng);
            textures[6] = GenerateRockTexture(rng);
            textures[7] = GenerateSnowTexture(rng);

            return textures;
        }

        // ─── Seamless noise helpers ───

        private static float SeamlessNoise(float x, float y, int size)
        {
            // Wrap coordinates for seamless tiling
            float nx = x / size * Mathf.PI * 2f;
            float ny = y / size * Mathf.PI * 2f;
            return (Mathf.PerlinNoise(Mathf.Cos(nx) * 0.5f + 0.5f, Mathf.Cos(ny) * 0.5f + 0.5f)
                  + Mathf.PerlinNoise(Mathf.Sin(nx) * 0.5f + 0.5f, Mathf.Sin(ny) * 0.5f + 0.5f)) * 0.5f;
        }

        private static Texture2D CreateTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        private static void FillNoise(Texture2D tex, System.Random rng,
            Color baseColor, Color variationColor, float noiseScale, float variationStrength)
        {
            int size = tex.width;
            float offsetX = (float)rng.NextDouble() * 1000;
            float offsetY = (float)rng.NextDouble() * 1000;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = SeamlessNoise(x * noiseScale + offsetX, y * noiseScale + offsetY, size);
                    float n2 = SeamlessNoise(x * noiseScale * 3f + offsetX, y * noiseScale * 3f + offsetY, size) * 0.3f;
                    float n = Mathf.Clamp01(n1 + n2);

                    Color c = Color.Lerp(baseColor, variationColor, n * variationStrength);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
        }

        // ─── Biome-specific texture generators ───

        private static Texture2D GenerateGrassTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.32f, 0.55f, 0.20f),  // base green
                new Color(0.45f, 0.68f, 0.30f),  // lighter grass highlight
                0.08f, 0.45f);
            // Add small dark patches for dirt
            AddSpots(tex, rng, new Color(0.28f, 0.38f, 0.15f), 15, 0.15f, 0.3f);
            return tex;
        }

        private static Texture2D GenerateForestFloorTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.20f, 0.40f, 0.16f),  // darker forest floor
                new Color(0.28f, 0.48f, 0.20f),
                0.06f, 0.4f);
            AddSpots(tex, rng, new Color(0.15f, 0.30f, 0.12f), 20, 0.1f, 0.35f);
            return tex;
        }

        private static Texture2D GenerateDenseForestFloorTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.12f, 0.28f, 0.10f),
                new Color(0.18f, 0.38f, 0.14f),
                0.05f, 0.5f);
            AddSpots(tex, rng, new Color(0.08f, 0.20f, 0.08f), 25, 0.08f, 0.4f);
            return tex;
        }

        private static Texture2D GenerateSandTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.78f, 0.72f, 0.50f),
                new Color(0.88f, 0.82f, 0.60f),
                0.10f, 0.3f);
            return tex;
        }

        private static Texture2D GenerateRockTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.40f, 0.36f, 0.30f),
                new Color(0.52f, 0.48f, 0.42f),
                0.07f, 0.5f);
            // Cracks
            AddSpots(tex, rng, new Color(0.28f, 0.24f, 0.20f), 10, 0.2f, 0.4f);
            return tex;
        }

        private static Texture2D GenerateSnowTexture(System.Random rng)
        {
            var tex = CreateTex(TexSize);
            FillNoise(tex, rng,
                new Color(0.88f, 0.90f, 0.94f),
                new Color(0.98f, 0.99f, 1.0f),
                0.05f, 0.25f);
            return tex;
        }

        private static Texture2D GenerateWaterTexture(System.Random rng, bool deep)
        {
            var tex = CreateTex(TexSize);
            Color baseC = deep ? new Color(0.06f, 0.14f, 0.35f) : new Color(0.16f, 0.34f, 0.58f);
            Color varC = deep ? new Color(0.10f, 0.22f, 0.48f) : new Color(0.24f, 0.44f, 0.70f);
            FillNoise(tex, rng, baseC, varC, 0.04f, 0.35f);
            return tex;
        }

        private static void AddSpots(Texture2D tex, System.Random rng,
            Color spotColor, int count, float minRadius, float maxRadius)
        {
            int size = tex.width;
            Color[] pixels = tex.GetPixels();

            for (int i = 0; i < count; i++)
            {
                int cx = rng.Next(size);
                int cy = rng.Next(size);
                float radius = (float)(rng.NextDouble() * (maxRadius - minRadius) + minRadius) * size;
                float r2 = radius * radius;

                int range = Mathf.CeilToInt(radius);
                for (int dy = -range; dy <= range; dy++)
                {
                    for (int dx = -range; dx <= range; dx++)
                    {
                        float d2 = dx * dx + dy * dy;
                        if (d2 > r2) continue;
                        float blend = 1f - d2 / r2;
                        int px = (cx + dx + size) % size;
                        int py = (cy + dy + size) % size;
                        int idx = py * size + px;
                        pixels[idx] = Color.Lerp(pixels[idx], spotColor, blend * 0.5f);
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
        }

        /// <summary>Build a single large terrain splat texture from biome tiles + cell data.</summary>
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
            int tileSize = biomeTextures[0].width;

            for (int cy = 0; cy < mapH; cy++)
            {
                for (int cx = 0; cx < mapW; cx++)
                {
                    int biomeIdx = (int)grid[cx, cy].terrainType;
                    if (biomeIdx < 0 || biomeIdx >= biomeTextures.Length) biomeIdx = 3;
                    var biomeTex = biomeTextures[biomeIdx];

                    for (int py = 0; py < pixelsPerCell; py++)
                    {
                        for (int px = 0; px < pixelsPerCell; px++)
                        {
                            // Sample from biome texture with tiling
                            float u = (float)px / pixelsPerCell * tileSize;
                            float v = (float)py / pixelsPerCell * tileSize;
                            Color c = biomeTex.GetPixelBilinear(u / tileSize, v / tileSize);

                            // Grid lines
                            if (showGrid && (px == 0 || py == 0))
                            {
                                c = Color.Lerp(c, new Color(0.1f, 0.1f, 0.1f, 1f), 0.35f);
                            }

                            int dstX = cx * pixelsPerCell + px;
                            int dstY = cy * pixelsPerCell + py;
                            pixels[dstY * texW + dstX] = c;
                        }
                    }
                }
            }

            // Bilinear blend between adjacent cells for smooth transitions
            // (simple 1-pass blur on cell boundaries)
            if (pixelsPerCell >= 4)
            {
                var blended = new Color[texW * texH];
                for (int y = 0; y < texH; y++)
                {
                    for (int x = 0; x < texW; x++)
                    {
                        blended[y * texW + x] = pixels[y * texW + x];
                    }
                }
                // Blend only at cell boundaries
                for (int cy = 0; cy < mapH; cy++)
                {
                    for (int cx = 0; cx < mapW; cx++)
                    {
                        // Right boundary
                        if (cx < mapW - 1)
                        {
                            int bx = cx * pixelsPerCell + pixelsPerCell - 1;
                            for (int py = 0; py < pixelsPerCell; py++)
                            {
                                int by = cy * pixelsPerCell + py;
                                int idx = by * texW + bx;
                                int idxR = by * texW + bx + 1;
                                Color avg = (pixels[idx] + pixels[idxR]) * 0.5f;
                                blended[idx] = avg;
                                blended[idxR] = avg;
                            }
                        }
                        // Bottom boundary
                        if (cy < mapH - 1)
                        {
                            int by = cy * pixelsPerCell + pixelsPerCell - 1;
                            for (int px = 0; px < pixelsPerCell; px++)
                            {
                                int bx = cx * pixelsPerCell + px;
                                int idx = by * texW + bx;
                                int idxD = (by + 1) * texW + bx;
                                Color avg = (pixels[idx] + pixels[idxD]) * 0.5f;
                                blended[idx] = avg;
                                blended[idxD] = avg;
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
