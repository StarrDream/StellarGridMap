using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 湖泊生成 — 文档 §7.5 水源系统
    /// 在河流雕刻之前，主动在核心区域内生成圆形湖泊。
    /// 管线顺序：噪声地形 → 湖泊雕刻 → 河流雕刻
    /// </summary>
    public static class LakeService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            if (!tc.generateLakes) return;

            var hf = ctx.HeightField;
            var wm = ctx.Water;
            int w = ctx.Width, h = ctx.Height;
            float seaLevel = tc.seaLevel;
            int border = tc.effectiveBorderWidth;
            var rng = new System.Random(ctx.GetStageSeed("Lake"));

            int coreW = tc.coreWidth, coreH = tc.coreHeight;
            // 湖泊数量：按地图尺寸缩放
            int targetCount = Mathf.Clamp(Mathf.RoundToInt(coreW / 64f * tc.lakeMaxCount / 6f), 1, tc.lakeMaxCount);

            float lakeDepth = seaLevel - 0.08f;
            int lakeCount = 0;

            for (int i = 0; i < targetCount * 3; i++) // 多次尝试
            {
                if (lakeCount >= targetCount) break;

                // 在核心区域内随机选位置（避开边界墙和起始区）
                int cx = border + rng.Next(coreW / 4, coreW * 3 / 4);
                int cy = border + rng.Next(coreH / 4, coreH * 3 / 4);

                // 检查是否离已有湖泊太近
                bool tooClose = false;
                for (int dy = -20; dy <= 20 && !tooClose; dy++)
                    for (int dx = -20; dx <= 20 && !tooClose; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                        if (wm.LakeMask[nx, ny]) tooClose = true;
                    }
                if (tooClose) continue;

                // 随机湖泊半径（按地图尺寸缩放）
                float minR = Mathf.Max(4f, coreW * 0.03f);
                float maxR = Mathf.Max(8f, coreW * 0.08f);
                float lakeRadius = minR + (float)rng.NextDouble() * (maxR - minR);

                // 限制最大尺寸
                float maxAllowedR = Mathf.Sqrt(tc.lakeMaxSize / Mathf.PI);
                lakeRadius = Mathf.Min(lakeRadius, maxAllowedR);

                int ir = Mathf.CeilToInt(lakeRadius + 2);
                bool hasLand = false;

                // 先检查：这个位置是否有足够的陆地可以挖湖
                for (int dy = -ir; dy <= ir; dy++)
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = cx + dx, ly = cy + dy;
                        if (lx < border || lx >= w - border || ly < border || ly >= h - border) continue;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= lakeRadius && hf.HeightMap[lx, ly] >= seaLevel)
                            hasLand = true;
                    }
                if (!hasLand) continue;

                // 圆形雕刻：中心最深，边缘渐变到水面
                for (int dy = -ir; dy <= ir; dy++)
                {
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = cx + dx, ly = cy + dy;
                        if (lx < border || lx >= w - border || ly < border || ly >= h - border) continue;

                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist > lakeRadius + 2) continue;

                        float currentH = hf.HeightMap[lx, ly];

                        if (dist <= lakeRadius)
                        {
                            // 湖内：压到水面以下
                            float t = dist / lakeRadius;
                            float targetH = Mathf.Lerp(lakeDepth, seaLevel - 0.01f, t);
                            hf.HeightMap[lx, ly] = Mathf.Min(currentH, targetH);
                            wm.LakeMask[lx, ly] = true;
                        }
                        else
                        {
                            // 湖岸：2 格缓坡过渡
                            float shoreDist = dist - lakeRadius;
                            float blend = Mathf.Clamp01(1f - shoreDist / 2f) * 0.4f;
                            if (currentH < seaLevel + 0.08f)
                            {
                                hf.HeightMap[lx, ly] = Mathf.Lerp(currentH, seaLevel - 0.01f, blend);
                                if (hf.HeightMap[lx, ly] < seaLevel)
                                    wm.LakeMask[lx, ly] = true;
                            }
                        }
                    }
                }

                lakeCount++;
            }

            // 填平所有未被选为湖泊的残留水缝（噪声产生的细小洼地）
            for (int y = border; y < h - border; y++)
                for (int x = border; x < w - border; x++)
                {
                    if (!wm.LakeMask[x, y] && hf.HeightMap[x, y] < seaLevel)
                        hf.HeightMap[x, y] = seaLevel + 0.01f;
                }

            if (lakeCount > 0)
                Debug.Log("[LakeService] 生成 " + lakeCount + " 个湖泊");
        }
    }
}
