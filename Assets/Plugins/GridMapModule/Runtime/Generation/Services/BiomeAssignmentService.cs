using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 10：Biome / 地表类型分配 — 文档 §7.10
    /// 基于 HeightMap + MoistureMap + WaterDistanceMap + SlopeMap 分配 BiomeMap。
    /// WaterMask 强制覆盖为水体 Biome。
    /// </summary>
    public static class BiomeAssignmentService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var br = ctx.BiomeRegistry;
            if (br == null) return;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    float elevation = hf.HeightMap[x, y];
                    float moisture = hf.MoistureMap[x, y];

                    // 河流附近湿度加成 + 陡坡排水惩罚
                    if (wm.WaterDistanceMap[x, y] < 4)
                        moisture = Mathf.Clamp01(moisture + 0.15f * (1f - wm.WaterDistanceMap[x, y] / 4f));
                    // 陡坡降低有效湿度（排水快，实际湿度低）
                    float slope = hf.SlopeMap[x, y];
                    if (slope > 0.3f)
                        moisture = Mathf.Lerp(moisture, moisture * 0.5f, (slope - 0.3f) * 2f);

                    int biomeId;
                    if (wm.WaterMask[x, y])
                    {
                        // 水域格子：强制分配水域地貌
                        // 优先匹配 DetermineBiome，如果返回非水域则找第一个水域
                        biomeId = br.DetermineBiome(elevation, moisture);
                        if (!br.IsWater(biomeId))
                        {
                            foreach (var b in br.biomes)
                            {
                                if (b.isWater) { biomeId = b.id; break; }
                            }
                        }
                    }
                    else
                    {
                        // 非水域格子：用 DetermineBiome 但跳过水域地貌
                        // 按 priority 从高到低找第一个匹配的非水域地貌
                        biomeId = -1;
                        int bestPriority = int.MinValue;
                        foreach (var b in br.biomes)
                        {
                            if (b.isWater) continue;
                            if (b.Matches(elevation, moisture) && b.priority > bestPriority)
                            {
                                bestPriority = b.priority;
                                biomeId = b.id;
                            }
                        }
                        // fallback: 第一个非水域地貌
                        if (biomeId < 0)
                        {
                            foreach (var b in br.biomes)
                            {
                                if (!b.isWater) { biomeId = b.id; break; }
                            }
                        }
                    }

                    hf.BiomeMap[x, y] = biomeId;
                }
            }
        }
    }
}
