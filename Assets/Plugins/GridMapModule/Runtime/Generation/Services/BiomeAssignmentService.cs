using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 10：Biome / 地表类型分配 — 文档 §7.10
    /// 阶段 08：语义 Mask 补充 — 文档 §7.8
    /// 根据 HeightMap + MoistureMap + WaterMask 分配 BiomeMap。
    /// </summary>
    public static class BiomeAssignmentService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var br = ctx.BiomeRegistry;
            if (br == null) return;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    float elevation = hf.HeightMap[x, y];
                    float moisture = hf.MoistureMap[x, y];

                    // 河流附近湿度加成
                    if (ctx.Water.WaterDistanceMap[x, y] < 4)
                        moisture = Mathf.Clamp01(moisture + 0.15f * (1f - ctx.Water.WaterDistanceMap[x, y] / 4f));

                    hf.BiomeMap[x, y] = br.DetermineBiome(elevation, moisture);
                }
            }
        }
    }
}
