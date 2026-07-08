using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 11：资源生产链分布 — 文档 §7.11
    /// 根据 Biome + 坡度 + 水距 + 配置生成资源密度图和资源节点。
    /// </summary>
    public static class ResourceScatterService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;
            var res = ctx.Resources;
            var rng = new System.Random(ctx.GetStageSeed("Resource"));

            // ─── 生成基础密度图 ───
            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    int biomeId = hf.BiomeMap[x, y];
                    float slope = hf.SlopeMap[x, y];
                    bool isWater = wm.WaterMask[x, y];

                    // 森林密度：森林+密林地貌 + 低坡度 + 非水域
                    string biomeName = ctx.BiomeRegistry?.GetName(biomeId) ?? "";
                    float forest = 0f;
                    if (biomeName == "森林") forest = 0.7f;
                    else if (biomeName == "密林") forest = 0.9f;
                    else if (biomeName == "草地") forest = 0.2f;
                    forest *= (1f - slope * 2f) * (isWater ? 0f : 1f);
                    res.ForestDensity[x, y] = Mathf.Clamp01(forest);

                    // 土壤肥力：近水 + 低坡度 + 草地/森林
                    float fertility = 0f;
                    if (!isWater)
                    {
                        fertility = moistureFactor(wm.WaterDistanceMap[x, y]) * (1f - slope * 2f);
                        if (biomeName == "草地") fertility *= 1.2f;
                        else if (biomeName == "沙地" || biomeName == "岩石") fertility *= 0.2f;
                    }
                    res.Fertility[x, y] = Mathf.Clamp01(fertility);

                    // 矿物权重：岩石/山区 + 高坡度
                    float ore = 0f;
                    if (biomeName == "岩石") ore = 0.8f;
                    else if (biomeName == "雪地") ore = 0.3f;
                    else if (biomeName == "沙地") ore = 0.1f;
                    res.OreWeight[x, y] = Mathf.Clamp01(ore);

                    // 综合资源密度
                    res.ResourceDensityMap[x, y] = Mathf.Clamp01(
                        res.ForestDensity[x, y] * 0.4f +
                        res.Fertility[x, y] * 0.3f +
                        res.OreWeight[x, y] * 0.3f);
                }
            }

            // ─── 生成资源节点 ───
            float globalDensity = ctx.TerrainConfig.resourceDensity;
            var visited = new HashSet<Vector2Int>();

            foreach (var resConfig in ctx.ResourceConfigs)
            {
                if (resConfig == null || resConfig.validBiomes == null) continue;

                for (int y = 0; y < ctx.Height; y++)
                {
                    for (int x = 0; x < ctx.Width; x++)
                    {
                        int biomeId = hf.BiomeMap[x, y];
                        if (!BiomeRegistrySO.Contains(biomeId, resConfig.validBiomes)) continue;
                        if (masks.BlockedMask[x, y]) continue;
                        if (visited.Contains(new Vector2Int(x, y))) continue;

                        float cellDensity = resConfig.density * globalDensity;
                        // 密度修正：坡度大减少
                        cellDensity *= (1f - hf.SlopeMap[x, y] * 0.5f);

                        if ((float)rng.NextDouble() < cellDensity)
                        {
                            // 聚类检查：避免太密
                            bool tooClose = false;
                            foreach (var v in visited)
                            {
                                if (Mathf.Abs(v.x - x) + Mathf.Abs(v.y - y) < 2)
                                { tooClose = true; break; }
                            }
                            if (tooClose) continue;

                            visited.Add(new Vector2Int(x, y));
                            var node = new ResourceNodeData
                            {
                                ResourceId = resConfig.typeId,
                                DisplayName = resConfig.displayName,
                                Position = new Vector2Int(x, y),
                                Amount = 50 + rng.Next(50),
                                Renewable = resConfig.proceduralMeshType == 0, // 树木可再生
                            };
                            res.Nodes.Add(node);
                        }
                    }
                }
            }
        }

        private static float moistureFactor(int waterDist)
        {
            if (waterDist <= 5) return 1f;
            if (waterDist <= 15) return 0.7f;
            if (waterDist <= 30) return 0.3f;
            return 0.1f;
        }
    }
}
