using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates high-quality procedural terrain textures with multi-octave noise,
    /// detail layers, and natural color variation per biome.
    /// </summary>
    public static class TerrainTextureGenerator
    {
        private const int TexSize = 256;

        public static Texture2D[] GenerateBiomeTextures(int seed)
        {
            var rng = new System.Random(seed);
            Texture2D[] textures = new Texture2D[8];
            textures[0] = GenerateWater(rng, true);
            textures[1] = GenerateWater(rng, false);
            textures[2] = GenerateSand(rng);
            textures[3] = GenerateGrass(rng);
            textures[4] = GenerateForest(rng);
            textures[5] = GenerateDenseForest(rng);
            textures[6] = GenerateRock(rng);
            textures[7] = GenerateSnow(rng);
            return textures;
        }

        private static Texture2D CreateTex()
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        // Seamless Perlin noise sampling
        private static float SNoise(float x, float y, float scale)
        {
            float nx = x * scale;
            float ny = y * scale;
            float r = TexSize * scale;
            float a = Mathf.PerlinNoise(nx, ny);
            float b = Mathf.PerlinNoise(nx + r, ny);
            float c = Mathf.PerlinNoise(nx, ny + r);
            float d = Mathf.PerlinNoise(nx + r, ny + r);
            float wx = Mathf.Repeat(x * scale, r) / r;
            float wy = Mathf.Repeat(y * scale, r) / r;
            float sx = wx * wx * (3 - 2 * wx);
            float sy = wy * wy * (3 - 2 * wy);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        // Multi-octave noise
        private static float FBM(float x, float y, float baseScale, int octaves, float persistence)
        {
            float total = 0, amp = 1, freq = 1, max = 0;
            for (int i = 0; i < octaves; i++)
            {
                total += SNoise(x, y, baseScale * freq) * amp;
                max += amp;
                amp *= persistence;
                freq *= 2;
            }
            return total / max;
        }

        private static Color MulC(Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, c.a);

        // ─── Grass ───
        private static Texture2D GenerateGrass(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.05f, 4, 0.5f);
                    float detail = SNoise(x + ox, y + oy, 0.3f) * 0.15f;
                    float t = Mathf.Clamp01(n + detail);
                    // Blend between dark green and bright green
                    Color dark = new Color(0.22f, 0.42f, 0.12f);
                    Color bright = new Color(0.42f, 0.62f, 0.24f);
                    Color c = Color.Lerp(dark, bright, t);
                    // Add occasional dry/dirt patches
                    float patch = FBM(x + ox + 500, y + oy + 500, 0.02f, 2, 0.5f);
                    if (patch > 0.7f)
                    {
                        Color dirt = new Color(0.38f, 0.30f, 0.18f);
                        c = Color.Lerp(c, dirt, (patch - 0.7f) * 2f);
                    }
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Forest floor ───
        private static Texture2D GenerateForest(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.04f, 4, 0.5f);
                    float detail = SNoise(x + ox, y + oy, 0.25f) * 0.1f;
                    float t = n + detail;
                    Color dark = new Color(0.14f, 0.32f, 0.10f);
                    Color mid = new Color(0.22f, 0.42f, 0.16f);
                    Color c = Color.Lerp(dark, mid, t);
                    // Leaf litter patches
                    float litter = SNoise(x + ox + 200, y + oy + 200, 0.08f);
                    if (litter > 0.6f)
                        c = Color.Lerp(c, new Color(0.30f, 0.28f, 0.12f), (litter - 0.6f) * 1.5f);
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Dense forest floor ───
        private static Texture2D GenerateDenseForest(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.03f, 5, 0.5f);
                    Color dark = new Color(0.08f, 0.20f, 0.06f);
                    Color mid = new Color(0.14f, 0.30f, 0.10f);
                    Color c = Color.Lerp(dark, mid, n);
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Sand ───
        private static Texture2D GenerateSand(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.06f, 3, 0.4f);
                    float ripple = SNoise(x + ox, y + oy, 0.4f) * 0.1f;
                    float t = Mathf.Clamp01(n + ripple);
                    Color dark = new Color(0.68f, 0.60f, 0.38f);
                    Color bright = new Color(0.88f, 0.80f, 0.55f);
                    Color c = Color.Lerp(dark, bright, t);
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Rock ───
        private static Texture2D GenerateRock(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.04f, 5, 0.55f);
                    float detail = SNoise(x + ox, y + oy, 0.2f) * 0.15f;
                    float t = Mathf.Clamp01(n + detail);
                    Color dark = new Color(0.32f, 0.28f, 0.22f);
                    Color mid = new Color(0.46f, 0.42f, 0.36f);
                    Color bright = new Color(0.58f, 0.54f, 0.48f);
                    Color c;
                    if (t < 0.5f)
                        c = Color.Lerp(dark, mid, t * 2f);
                    else
                        c = Color.Lerp(mid, bright, (t - 0.5f) * 2f);
                    // Add dark crack lines
                    float crack = Mathf.Abs(SNoise(x + ox + 800, y + oy + 800, 0.015f) - 0.5f);
                    if (crack < 0.03f)
                        c = MulC(c, 0.6f);
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Snow ───
        private static Texture2D GenerateSnow(System.Random rng)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.03f, 3, 0.4f);
                    float t = Mathf.Clamp01(n);
                    Color base_ = new Color(0.86f, 0.88f, 0.92f);
                    Color bright = new Color(0.98f, 0.99f, 1.0f);
                    Color c = Color.Lerp(base_, bright, t);
                    px[y * TexSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Water ───
        private static Texture2D GenerateWater(System.Random rng, bool deep)
        {
            var tex = CreateTex();
            Color[] px = new Color[TexSize * TexSize];
            float ox = (float)rng.NextDouble() * 1000;
            float oy = (float)rng.NextDouble() * 1000;
            Color dark, bright;
            if (deep)
            {
                dark = new Color(0.04f, 0.10f, 0.28f);
                bright = new Color(0.08f, 0.18f, 0.42f);
            }
            else
            {
                dark = new Color(0.12f, 0.28f, 0.50f);
                bright = new Color(0.22f, 0.42f, 0.68f);
            }
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = FBM(x + ox, y + oy, 0.02f, 3, 0.4f);
                    float ripple = SNoise(x + ox, y + oy, 0.15f) * 0.1f;
                    float t = Mathf.Clamp01(n + ripple);
                    px[y * TexSize + x] = Color.Lerp(dark, bright, t);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ─── Splat map builder ───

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
            int tileW = biomeTextures[0].width;

            for (int cy = 0; cy < mapH; cy++)
            {
                for (int cx = 0; cx < mapW; cx++)
                {
                    int biomeIdx = (int)grid[cx, cy].terrainType;
                    if (biomeIdx < 0 || biomeIdx >= biomeTextures.Length) biomeIdx = 3;
                    var biomeTex = biomeTextures[biomeIdx];
                    Color[] biomePx = biomeTex.GetPixels();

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

            // Smooth blend at cell boundaries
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
