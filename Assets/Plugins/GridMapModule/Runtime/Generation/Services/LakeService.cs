using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 湖泊生成 — 水系统阶段 1
    /// 在核心区域内生成不规则形状的湖泊。
    /// 湖岸线由 Perlin 噪声扰动半径产生，模拟自然侵蚀形成的有机轮廓。
    /// 管线顺序：地形噪声 → 湖泊雕刻 → 河流雕刻 → 填平残留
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
            int targetCount = Mathf.Clamp(Mathf.RoundToInt(coreW / 64f * tc.lakeMaxCount / 6f), 1, tc.lakeMaxCount);

            float lakeDepth = seaLevel - 0.08f;
            int lakeCount = 0;

            for (int i = 0; i < targetCount * 3; i++)
            {
                if (lakeCount >= targetCount) break;

                // 在核心区域内随机选位置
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

                // 随机湖泊基础半径
                float minR = Mathf.Max(4f, coreW * 0.03f);
                float maxR = Mathf.Max(8f, coreW * 0.08f);
                float baseRadius = minR + (float)rng.NextDouble() * (maxR - minR);
                float maxAllowedR = Mathf.Sqrt(tc.lakeMaxSize / Mathf.PI);
                baseRadius = Mathf.Min(baseRadius, maxAllowedR);

                // 每个湖泊独立的噪声偏移，用于扰动湖岸线
                float noiseOffX = (float)(rng.NextDouble() * 1000);
                float noiseOffY = (float)(rng.NextDouble() * 1000);
                // 噪声频率：控制湖岸线曲折程度
                float noiseFreq = 0.15f + (float)rng.NextDouble() * 0.15f;
                // 噪声振幅：控制湖岸线起伏程度（0.3=轻微不规则，0.6=非常曲折）
                float noiseAmp = 0.3f + (float)rng.NextDouble() * 0.3f;

                int ir = Mathf.CeilToInt(baseRadius * (1f + noiseAmp) + 2);
                bool hasLand = false;

                // 先检查是否有足够的陆地可以挖湖
                for (int dy = -ir; dy <= ir; dy++)
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = cx + dx, ly = cy + dy;
                        if (lx < border || lx >= w - border || ly < border || ly >= h - border) continue;
                        float angle = Mathf.Atan2(dy, dx);
                        float r = GetIrregularRadius(angle, baseRadius, noiseOffX, noiseOffY, noiseFreq, noiseAmp);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= r && hf.HeightMap[lx, ly] >= seaLevel)
                            hasLand = true;
                    }
                if (!hasLand) continue;

                // 不规则形状雕刻
                for (int dy = -ir; dy <= ir; dy++)
                {
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = cx + dx, ly = cy + dy;
                        if (lx < border || lx >= w - border || ly < border || ly >= h - border) continue;

                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist > ir) continue;

                        float angle = Mathf.Atan2(dy, dx);
                        float r = GetIrregularRadius(angle, baseRadius, noiseOffX, noiseOffY, noiseFreq, noiseAmp);
                        float currentH = hf.HeightMap[lx, ly];

                        if (dist <= r)
                        {
                            // 湖内：压到水面以下，中心最深
                            float t = dist / Mathf.Max(1f, r);
                            float targetH = Mathf.Lerp(lakeDepth, seaLevel - 0.01f, t);
                            hf.HeightMap[lx, ly] = Mathf.Min(currentH, targetH);
                            wm.LakeMask[lx, ly] = true;
                        }
                        else if (dist <= r + 2f)
                        {
                            // 湖岸：2 格缓坡过渡
                            float shoreDist = dist - r;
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

            if (lakeCount > 0)
                Debug.Log("[LakeService] 生成 " + lakeCount + " 个湖泊");
        }

        /// <summary>
        /// 根据角度计算不规则湖岸半径。
        /// 用多频率 Perlin 噪声扰动基础半径，模拟自然侵蚀形成的不规则轮廓。
        /// </summary>
        private static float GetIrregularRadius(float angle, float baseRadius,
            float offX, float offY, float freq, float amp)
        {
            // 将角度转为采样坐标
            float sx = Mathf.Cos(angle) * freq + offX;
            float sy = Mathf.Sin(angle) * freq + offY;

            // 主噪声：大尺度形状变化
            float n1 = Mathf.PerlinNoise(sx, sy) * 2f - 1f;
            // 次噪声：小尺度锯齿
            float n2 = Mathf.PerlinNoise(sx * 2.5f, sy * 2.5f) * 2f - 1f;

            // 组合：大尺度为主，小尺度为辅
            float distortion = (n1 * 0.7f + n2 * 0.3f) * amp;

            return baseRadius * (1f + distortion);
        }
    }
}
