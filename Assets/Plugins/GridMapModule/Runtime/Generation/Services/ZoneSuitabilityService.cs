using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 09：经营区域适宜性分析 — 文档 §7.9
    /// 根据可建造性、水距、坡度、地貌分析住宅/农业/工业/仓储适宜性。
    /// </summary>
    public static class ZoneSuitabilityService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;
            var zones = ctx.Zones;
            var br = ctx.BiomeRegistry;

            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    if (!masks.BuildableMask[x, y])
                    {
                        zones.RestrictedZone[x, y] = masks.BlockedMask[x, y];
                        continue;
                    }

                    float slope = hf.SlopeMap[x, y];
                    int waterDist = wm.WaterDistanceMap[x, y];
                    int biomeId = hf.BiomeMap[x, y];
                    float moisture = hf.MoistureMap[x, y];

                    // ─── 住宅适宜性 ───
                    // 平坦 + 近水但不紧邻 + 非水域
                    float residential = 1f - slope * 3f;
                    if (waterDist < 3) residential *= 0.5f;      // 太近水不好
                    else if (waterDist <= 15) residential *= 1f;  // 适中
                    else residential *= Mathf.Max(0.3f, 1f - (waterDist - 15) * 0.02f);
                    zones.ResidentialSuitability[x, y] = Mathf.Clamp01(residential);

                    // ─── 农业适宜性 ───
                    // 平坦 + 近水 + 湿度高 + 土壤肥力 + 非岩石/雪地
                    float fertility = ctx.Resources.Fertility[x, y];
                    float agriculture = (1f - slope * 2f) * moisture * (0.5f + fertility * 0.5f);
                    if (waterDist <= 8) agriculture *= 1f;
                    else if (waterDist <= 20) agriculture *= 0.7f;
                    else agriculture *= 0.3f;
                    // 岩石和雪地不适合农业
                    if (br != null)
                    {
                        string name = br.GetName(biomeId);
                        if (name == "岩石" || name == "雪地") agriculture *= 0.1f;
                    }
                    zones.AgricultureSuitability[x, y] = Mathf.Clamp01(agriculture);

                    // ─── 工业适宜性 ───
                    // 靠近矿物/岩石 + 中等坡度可接受 + 远离住宅(暂用远离中心)
                    float industrial = (1f - slope * 1.5f);
                    // 岩石区域工业适宜性高
                    if (br != null && br.GetName(biomeId) == "岩石") industrial *= 1.2f;
                    // 远离水源更好(工业不需要太多水但需要矿石)
                    if (waterDist > 10) industrial *= 1.1f;
                    zones.IndustrialSuitability[x, y] = Mathf.Clamp01(industrial);

                    // ─── 仓储适宜性 ───
                    // 平坦 + 居中 + 可建造
                    float storage = 1f - slope * 2f;
                    int cx = ctx.Width / 2, cy = ctx.Height / 2;
                    float distToCenter = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float centerFactor = 1f - distToCenter / (ctx.Width * 0.7f);
                    storage *= Mathf.Max(0.3f, centerFactor);
                    zones.StorageSuitability[x, y] = Mathf.Clamp01(storage);

                    // ─── 扩张评分 ───
                    // 综合可建造 + 适宜性，用于推荐扩张方向
                    float expansion = (zones.ResidentialSuitability[x, y] +
                        zones.AgricultureSuitability[x, y] +
                        zones.IndustrialSuitability[x, y]) / 3f;
                    zones.ExpansionScore[x, y] = Mathf.Clamp01(expansion);
                }
            }
        }
    }
}
