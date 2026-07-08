using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 07：局部平整与地块修整 — 文档 §7.7
    /// 出生区平整、核心区缓坡。
    /// 此阶段在河流雕刻之前执行，河流最后挖不可覆盖。
    /// </summary>
    public static class TerrainFlattenService
    {
        public static void FlattenStartingArea(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;

            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            float r = tc.startingAreaRadius;
            float targetElev = tc.startingAreaElevation;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < r)
                    {
                        float t = 1f - (dist / r);
                        t = t * t * (3f - 2f * t);
                        hf.HeightMap[x, y] = Mathf.Lerp(hf.HeightMap[x, y], targetElev, t);
                        hf.MoistureMap[x, y] = Mathf.Lerp(hf.MoistureMap[x, y], 0.3f, t);
                    }
                }
            }
        }
    }
}
