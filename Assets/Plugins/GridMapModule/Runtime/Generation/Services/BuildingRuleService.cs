using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 13：建筑放置规则数据生成 — 文档 §7.13 / §10
    /// 生成建筑适宜性图 + 放置校验接口。
    /// </summary>
    public static class BuildingRuleService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var masks = ctx.Masks;
            var bm = ctx.Buildings;
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var zones = ctx.Zones;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    if (!masks.BuildableMask[x, y])
                    {
                        bm.BuildingSuitability[x, y] = 0f;
                        bm.PlacementBlocked[x, y] = true;
                        continue;
                    }

                    float slope = hf.SlopeMap[x, y];
                    int waterDist = wm.WaterDistanceMap[x, y];

                    // 综合适宜性：低坡度 + 近水 + 住宅适宜性
                    float suit = (1f - slope * 3f) * 0.5f +
                                 zones.ResidentialSuitability[x, y] * 0.3f +
                                 Mathf.Max(0, 1f - waterDist * 0.05f) * 0.2f;
                    bm.BuildingSuitability[x, y] = Mathf.Clamp01(suit);
                }
            }
        }

        /// <summary>
        /// 校验建筑是否可放置 — 文档 §10
        /// </summary>
        public static PlacementResult CheckPlacement(
            WorldGenerationContext ctx, BuildingDataSO building,
            Vector2Int pos, bool rotated)
        {
            var result = new PlacementResult { CanPlace = true };
            var size = rotated ? new Vector2Int(building.size.y, building.size.x) : building.size;

            // 检查足迹内每个格子
            for (int dy = 0; dy < size.y; dy++)
            {
                for (int dx = 0; dx < size.x; dx++)
                {
                    int x = pos.x + dx;
                    int y = pos.y + dy;
                    var cell = new Vector2Int(x, y);
                    result.FlattenCost += ctx.Masks.FlattenCostMap[
                        Mathf.Clamp(x, 0, ctx.Width - 1), Mathf.Clamp(y, 0, ctx.Height - 1)];
                    result.FoundationCost += 0.1f;

                    // 越界
                    if (x < 0 || x >= ctx.Width || y < 0 || y >= ctx.Height)
                    {
                        result.CanPlace = false;
                        result.FailureReason = "越界";
                        return result;
                    }

                    result.FootprintCells.Add(cell);

                    // 水域
                    if (ctx.Water.WaterMask[x, y] && building.zoneRule != BuildZoneRule.必须水域)
                    {
                        result.CanPlace = false;
                        result.FailureReason = "位于水域";
                        return result;
                    }

                    // 不可建造
                    if (!ctx.Masks.BuildableMask[x, y] && building.zoneRule != BuildZoneRule.必须水域)
                    {
                        result.CanPlace = false;
                        result.FailureReason = "地形不可建造";
                        return result;
                    }

                    // 已占用
                    if (ctx.Buildings.FootprintOccupancy[x, y])
                    {
                        result.CanPlace = false;
                        result.FailureReason = "与已有建筑冲突";
                        return result;
                    }

                    // 坡度差过大
                    float slope = ctx.HeightField.SlopeMap[x, y];
                    if (slope > building.maxSlopeDiff * 0.1f)
                    {
                        result.CanPlace = false;
                        result.FailureReason = "坡度过大";
                        return result;
                    }
                }
            }

            // 地貌规则检查
            if (!CheckBiomeRule(ctx, building, pos, size))
            {
                result.CanPlace = false;
                result.FailureReason = "地貌规则不匹配";
            }

            return result;
        }

        private static bool CheckBiomeRule(
            WorldGenerationContext ctx, BuildingDataSO building,
            Vector2Int pos, Vector2Int size)
        {
            var br = ctx.BiomeRegistry;
            if (br == null) return true;

            switch (building.zoneRule)
            {
                case BuildZoneRule.任一匹配:
                    foreach (var cell in GetFootprint(pos, size))
                    {
                        if (InBounds(ctx, cell) && BiomeRegistrySO.Contains(ctx.HeightField.BiomeMap[cell.x, cell.y], building.requiredBiomes))
                            return true;
                    }
                    return false;

                case BuildZoneRule.全部匹配:
                    foreach (var cell in GetFootprint(pos, size))
                    {
                        if (!InBounds(ctx, cell) || !BiomeRegistrySO.Contains(ctx.HeightField.BiomeMap[cell.x, cell.y], building.requiredBiomes))
                            return false;
                    }
                    return true;

                case BuildZoneRule.排除地貌:
                    foreach (var cell in GetFootprint(pos, size))
                    {
                        if (InBounds(ctx, cell) && BiomeRegistrySO.Contains(ctx.HeightField.BiomeMap[cell.x, cell.y], building.forbiddenBiomes))
                            return false;
                    }
                    return true;

                case BuildZoneRule.必须水域:
                    foreach (var cell in GetFootprint(pos, size))
                    {
                        if (!InBounds(ctx, cell) || !ctx.Water.WaterMask[cell.x, cell.y])
                            return false;
                    }
                    return true;

                case BuildZoneRule.必须邻水:
                    foreach (var cell in GetFootprint(pos, size))
                    {
                        if (!InBounds(ctx, cell)) return false;
                        // 检查相邻是否有水
                        bool hasWaterNeighbor = false;
                        int[] dx = { 1, -1, 0, 0 };
                        int[] dy = { 0, 0, 1, -1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = cell.x + dx[d], ny = cell.y + dy[d];
                            if (nx >= 0 && nx < ctx.Width && ny >= 0 && ny < ctx.Height)
                                if (ctx.Water.WaterMask[nx, ny]) { hasWaterNeighbor = true; break; }
                        }
                        if (!hasWaterNeighbor) return false;
                    }
                    return true;
            }
            return true;
        }

        private static IEnumerable<Vector2Int> GetFootprint(Vector2Int pos, Vector2Int size)
        {
            for (int dy = 0; dy < size.y; dy++)
                for (int dx = 0; dx < size.x; dx++)
                    yield return new Vector2Int(pos.x + dx, pos.y + dy);
        }

        private static bool InBounds(WorldGenerationContext ctx, Vector2Int cell) =>
            cell.x >= 0 && cell.x < ctx.Width && cell.y >= 0 && cell.y < ctx.Height;
    }
}
