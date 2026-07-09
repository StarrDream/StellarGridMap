using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 湖泊生成 — 水系统阶段 1
    /// 在核心区域内生成不规则形状的湖泊。
    /// 湖岸线由多频 Perlin 噪声扰动半径产生，模拟自然侵蚀形成的有机轮廓。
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

                float minR = Mathf.Max(4f, coreW * 0.03f);
                float maxR = Mathf.Max(8f, coreW * 0.08f);
                float baseRadius = minR + (float)rng.NextDouble() * (maxR - minR);
                float maxAllowedR = Mathf.Sqrt(tc.lakeMaxSize / Mathf.PI);
                baseRadius = Mathf.Min(baseRadius, maxAllowedR);

                // 噪声参数：每个湖泊独立
                float noiseOffX = (float)(rng.NextDouble() * 1000);
                float noiseOffY = (float)(rng.NextDouble() * 1000);
                // 高频率：让湖岸线有明显的凹凸曲折
                float noiseFreq = 2f + (float)rng.NextDouble() * 2f;
                // 大振幅：让半径变化幅度达到 ±50%
                float noiseAmp = 0.4f + (float)rng.NextDouble() * 0.2f;

                int ir = Mathf.CeilToInt(baseRadius * (1f + noiseAmp) + 3);
                bool hasLand = false;

                // 先检查是否有足够的陆地
                for (int dy = -ir; dy <= ir; dy++)
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = cx + dx, ly = cy + dy;
                        if (lx < border || lx >= w - border || ly < border || ly >= h - border) continue;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float r = GetIrregularRadius(dx, dy, baseRadius, noiseOffX, noiseOffY, noiseFreq, noiseAmp);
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

                        float r = GetIrregularRadius(dx, dy, baseRadius, noiseOffX, noiseOffY, noiseFreq, noiseAmp);
                        float currentH = hf.HeightMap[lx, ly];

                        if (dist <= r)
                        {
                            float t = dist / Mathf.Max(1f, r);
                            float targetH = Mathf.Lerp(lakeDepth, seaLevel - 0.01f, t);
                            hf.HeightMap[lx, ly] = Mathf.Min(currentH, targetH);
                            wm.LakeMask[lx, ly] = true;
                        }
                        else if (dist <= r + 2f)
                        {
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
        /// 根据格子相对位置计算不规则湖岸半径。
        /// 用 3 频率 Perlin 噪声直接在 (dx,dy) 空间采样，
        /// 产生连贯但曲折的湖岸线。
        /// </summary>
        private static float GetIrregularRadius(int dx, int dy, float baseRadius,
            float offX, float offY, float freq, float amp)
        {
            // 直接在 dx/dy 空间采样噪声，保证空间连贯性
            float nx = dx * 0.15f + offX;
            float ny = dy * 0.15f + offY;

            // 3 层噪声叠加：大尺度形状 + 中尺度曲折 + 小尺度锯齿
            float n1 = Mathf.PerlinNoise(nx, ny) * 2f - 1f;           // 大尺度
            float n2 = Mathf.PerlinNoise(nx * 2.5f, ny * 2.5f) * 2f - 1f;  // 中尺度
            float n3 = Mathf.PerlinNoise(nx * 5f, ny * 5f) * 2f - 1f;      // 小尺度

            float distortion = (n1 * 0.5f + n2 * 0.3f + n3 * 0.2f) * amp;

            return baseRadius * (1f + distortion);
        }
    }
}
