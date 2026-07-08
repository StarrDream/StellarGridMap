using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 06：坡度与可建造性分析 — 文档 §7.6
    /// 阶段 08：语义 Mask 生成 — 文档 §7.8
    /// 生成 BuildableMask + BlockedMask + FlattenCostMap + NavigationCandidateMask。
    /// </summary>
    public static class BuildableAnalysisService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;

            // 文档 §6.3: MaxSlopeForBuild — 默认 0.15 (约 8.5°)
            float maxSlope = 0.15f;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    bool isWater = wm.WaterMask[x, y];
                    float slope = hf.SlopeMap[x, y];

                    // 可建造：非水域 + 坡度足够小
                    bool buildable = !isWater && slope <= maxSlope;
                    masks.BuildableMask[x, y] = buildable;

                    // 阻挡：水域 或 坡度过大
                    masks.BlockedMask[x, y] = isWater || slope > maxSlope * 3f;

                    // 平整成本：坡度越大成本越高
                    masks.FlattenCostMap[x, y] = Mathf.Clamp01(slope / maxSlope);

                    // 导航候选：非水域 + 坡度不极端
                    masks.NavigationCandidateMask[x, y] = !isWater && slope < 0.5f;
                }
            }
        }
    }
}
