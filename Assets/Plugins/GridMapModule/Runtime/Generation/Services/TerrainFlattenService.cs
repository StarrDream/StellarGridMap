using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 07：局部平整与地块修整 — 文档 §7.7
    /// 出生区平整：用 Perlin 噪声扰动半径，产生不规则形状的起始区域。
    /// </summary>
    public static class TerrainFlattenService
    {
        public static void FlattenStartingArea(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;

            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            float baseRadius = tc.startingAreaRadius;
            float targetElev = tc.startingAreaElevation;

            // 每张地图独立的噪声偏移
            float noiseOffX = (ctx.WorldSeed % 999) * 0.7f;
            float noiseOffY = (ctx.WorldSeed % 777) * 0.9f;

            int ir = Mathf.CeilToInt(baseRadius * 1.5f);
            for (int y = Mathf.Max(0, cy - ir); y <= Mathf.Min(ctx.Height - 1, cy + ir); y++)
            {
                for (int x = Mathf.Max(0, cx - ir); x <= Mathf.Min(ctx.Width - 1, cx + ir); x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > baseRadius * 1.5f) continue;

                    // 用噪声扰动半径，产生不规则边界
                    float nx = dx * 0.12f + noiseOffX;
                    float ny = dy * 0.12f + noiseOffY;
                    float n1 = Mathf.PerlinNoise(nx, ny) * 2f - 1f;
                    float n2 = Mathf.PerlinNoise(nx * 2.5f, ny * 2.5f) * 2f - 1f;
                    float distortion = (n1 * 0.6f + n2 * 0.4f) * baseRadius * 0.35f;
                    float effectiveRadius = baseRadius + distortion;

                    if (dist < effectiveRadius)
                    {
                        float t = 1f - (dist / Mathf.Max(1f, effectiveRadius));
                        t = t * t * (3f - 2f * t);
                        hf.HeightMap[x, y] = Mathf.Lerp(hf.HeightMap[x, y], targetElev, t);
                        hf.MoistureMap[x, y] = Mathf.Lerp(hf.MoistureMap[x, y], 0.3f, t);
                        // 输出 StartAreaMask
                        ctx.Masks.StartAreaMask[x, y] = true;
                    }
                }
            }
        }
    }
}
