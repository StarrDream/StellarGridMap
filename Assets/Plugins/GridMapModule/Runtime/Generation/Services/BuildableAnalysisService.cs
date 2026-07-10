using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 06：坡度与可建造性分析 — 文档 §7.6
    /// 计算 SlopeMap（基于最终高度），生成 BuildableMask + BlockedMask + FlattenCostMap。
    /// SlopeMap 在此计算而非 HeightMapService，因为需要在水系统雕刻后基于最终高度计算。
    /// </summary>
    public static class BuildableAnalysisService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;

            // 计算 SlopeMap（基于最终高度，包括河流/湖泊雕刻后的结果）
            ComputeSlopeMap(ctx);

            float maxSlope = 0.15f;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    bool isWater = wm.WaterMask[x, y];
                    float slope = hf.SlopeMap[x, y];

                    bool buildable = !isWater && slope <= maxSlope;
                    masks.BuildableMask[x, y] = buildable;

                    masks.BlockedMask[x, y] = isWater || slope > maxSlope * 3f;

                    masks.FlattenCostMap[x, y] = Mathf.Clamp01(slope / maxSlope);

                    masks.NavigationCandidateMask[x, y] = !isWater && slope < 0.5f;
                }
            }
        }

        /// <summary>计算坡度图</summary>
        private static void ComputeSlopeMap(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    float h = hf.HeightMap[x, y];
                    float hL = x > 0 ? hf.HeightMap[x - 1, y] : h;
                    float hR = x < ctx.Width - 1 ? hf.HeightMap[x + 1, y] : h;
                    float hD = y > 0 ? hf.HeightMap[x, y - 1] : h;
                    float hU = y < ctx.Height - 1 ? hf.HeightMap[x, y + 1] : h;
                    float dx = (hR - hL) * 0.5f;
                    float dy = (hU - hD) * 0.5f;
                    hf.SlopeMap[x, y] = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 5f);
                }
            }
        }
    }
}
