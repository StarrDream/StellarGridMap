using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 11：资源分布 — 文档 §7.11
    /// 拆分为两步：密度图生成（ZoneSuitability 之前）+ 节点散布（ZoneSuitability 之后）。
    /// </summary>
    public static class ResourceScatterService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            GenerateDensityMaps(ctx);
            ScatterNodes(ctx);
        }

        /// <summary>
        /// 阶段 11a：资源密度图生成。
        /// 在 ZoneSuitability 之前运行，生成森林密度、土壤肥力、矿物权重。
        /// ZoneSuitabilityService 读取这些密度图进行经营区域选址。
        /// </summary>
        public static void GenerateDensityMaps(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var res = ctx.Resources;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    int biomeId = hf.BiomeMap[x, y];
                    float slope = hf.SlopeMap[x, y];
                    bool isWater = wm.WaterMask[x, y];

                    string biomeName = ctx.BiomeRegistry?.GetName(biomeId) ?? "";

                    // 森林密度
                    float forest = 0f;
                    if (biomeName == "森林") forest = 0.7f;
                    else if (biomeName == "密林") forest = 0.9f;
                    else if (biomeName == "雨林") forest = 0.95f;
                    else if (biomeName == "草地") forest = 0.2f;
                    forest *= (1f - slope * 2f) * (isWater ? 0f : 1f);
                    res.ForestDensity[x, y] = Mathf.Clamp01(forest);

                    // 土壤肥力
                    float fertility = 0f;
                    if (!isWater)
                    {
                        fertility = MoistureFactor(wm.WaterDistanceMap[x, y]) * (1f - slope * 2f);
                        if (biomeName == "草地") fertility *= 1.2f;
                        else if (biomeName == "沙地" || biomeName == "岩石") fertility *= 0.2f;
                    }
                    res.Fertility[x, y] = Mathf.Clamp01(fertility);

                    // 矿物权重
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
        }

        /// <summary>
        /// 阶段 11b：资源节点散布。
        /// 在 ZoneSuitability 之后运行，根据密度图和配置在选定区域放置资源节点。
        /// </summary>
        public static void ScatterNodes(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var masks = ctx.Masks;
            var res = ctx.Resources;
            var rng = new System.Random(ctx.GetStageSeed("Resource"));

            float globalDensity = ctx.TerrainConfig.resourceDensity;
            var visited = new HashSet<Vector2Int>();
            var zones = ctx.Zones;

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
                        // 区域适宜性加成：树木( proceduralMeshType==0 )偏农业区，石头( ==1 )偏工业区
                        if (resConfig.proceduralMeshType == 0)
                            cellDensity *= (0.5f + zones.AgricultureSuitability[x, y] * 0.5f);
                        else if (resConfig.proceduralMeshType == 1)
                            cellDensity *= (0.5f + zones.IndustrialSuitability[x, y] * 0.5f);

                        if ((float)rng.NextDouble() < cellDensity)
                        {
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
                                Renewable = resConfig.proceduralMeshType == 0,
                            };
                            res.Nodes.Add(node);
                        }
                    }
                }
            }
        }

        private static float MoistureFactor(int waterDist)
        {
            if (waterDist <= 5) return 1f;
            if (waterDist <= 15) return 0.7f;
            if (waterDist <= 30) return 0.3f;
            return 0.1f;
        }
    }
}