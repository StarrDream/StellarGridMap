using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 03：基础地形高度生成 — 文档 §7.3
    /// 阶段 04：高度场预处理 — 文档 §7.6 (部分)
    /// 生成 HeightMap + MoistureMap + SlopeMap。
    /// </summary>
    public static class HeightMapService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;

            float elevScale = Mathf.Max(tc.elevationScale, ctx.Width / 3.5f);
            float moistScale = Mathf.Max(tc.moistureScale, ctx.Width / 4f);

            // 阶段 03：基础噪声
            float[,] rawElev = NoiseGenerator.GenerateNoiseMap(
                ctx.Width, ctx.Height,
                elevScale, tc.elevationOctaves,
                tc.elevationPersistence, tc.elevationLacunarity,
                ctx.GetStageSeed("Height"), Vector2.zero);

            // 阶段 04：预处理 — 平滑
            if (tc.terrainSmoothness > 0f)
                rawElev = NoiseGenerator.ApplySmoothing(rawElev, ctx.Width, ctx.Height, tc.terrainSmoothness);

            // 预处理 — 分布偏移（只有 flatness 和 mountain，没有 waterBias）
            rawElev = NoiseGenerator.ApplyBiases(rawElev, ctx.Width, ctx.Height,
                0f, tc.mountainBias, tc.flatnessBias, tc.seaLevel);

            // 湿度噪声 + 全局湿度偏移
            float[,] rawMoist = NoiseGenerator.GenerateNoiseMap(
                ctx.Width, ctx.Height,
                moistScale, tc.moistureOctaves,
                tc.moisturePersistence, tc.moistureLacunarity,
                ctx.GetStageSeed("Moisture"), Vector2.zero);

            // 写入 HeightMap + 衰减 + 中心平坦权重 + 边界墙
            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            float centerRadius = Mathf.Min(ctx.TerrainConfig.coreWidth, ctx.TerrainConfig.coreHeight) * 0.80f;
            int border = ctx.TerrainConfig.effectiveBorderWidth;
            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    float elevation = rawElev[x, y];
                    float moisture = rawMoist[x, y];
                    if (tc.useFalloff)
                        elevation = ApplyFalloff(x, y, elevation, ctx.Width, ctx.Height,
                            tc.falloffStrength, tc.falloffStart);

                    // 判断是否在边界墙区域
                    bool inBorder = x < border || x >= ctx.Width - border || y < border || y >= ctx.Height - border;

                    if (inBorder && border > 0)
                    {
                        // 边界墙：高耸山脉，越高越好
                        float distToEdge = Mathf.Min(x, y, ctx.Width - 1 - x, ctx.Height - 1 - y);
                        float wallWeight = 1f - Mathf.Clamp01(distToEdge / border);
                        wallWeight = wallWeight * wallWeight;
                        // 强制推到 1.0，再叠加噪声让山峦有起伏
                        float wallNoise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.1f;
                        elevation = Mathf.Lerp(elevation, 1.0f, wallWeight * 0.95f + 0.05f);
                        elevation += wallNoise * wallWeight;
                    }
                    else
                    {
                        // 核心区域：中心平坦 + 边缘山峦
                        float distToCenter = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float centerWeight = Mathf.Clamp01(1f - distToCenter / centerRadius);
                        centerWeight = centerWeight * centerWeight * (3f - 2f * centerWeight);

                        float flatTarget = tc.seaLevel + 0.15f;
                        // 中心区域几乎完全平坦
                        elevation = Mathf.Lerp(elevation, flatTarget, centerWeight * 0.98f);

                        // 边缘提升：三次方让中心不受影响
                        float edgeWeight = 1f - centerWeight;
                        if (tc.mountainBias > 0.05f)
                        {
                            float edgeBoost = edgeWeight * edgeWeight * edgeWeight * tc.mountainBias;
                            elevation += edgeBoost * 0.8f;
                        }

                        // 核心区域内限制最大高度 — 让边界墙明显高出
                        float coreMaxHeight = flatTarget + 0.10f;
                        float coreCap = Mathf.Lerp(coreMaxHeight, 1f, (1f - centerWeight) * (1f - centerWeight) * (1f - centerWeight));
                        elevation = Mathf.Min(elevation, coreCap);
                    }

                    hf.HeightMap[x, y] = Mathf.Clamp01(elevation);
                    // 湿度：噪声值偏移到 [0,1] 后叠加全局湿度偏移
                    float moist = Mathf.Clamp01(rawMoist[x, y] + (tc.moistureBias - 0.5f) * 2f);
                    hf.MoistureMap[x, y] = moist;
                }
            }

            // 阶段 04：计算 SlopeMap
            ComputeSlopeMap(ctx);

            ctx.Report.SeaLevel = tc.seaLevel;
        }

        /// <summary>计算坡度图 — 文档 §7.6</summary>
        public static void ComputeSlopeMap(WorldGenerationContext ctx)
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

        private static float ApplyFalloff(int x, int y, float elevation, int w, int h,
            float falloffStrength, float falloffStart)
        {
            float dx = Mathf.Abs(x / (float)w * 2f - 1f);
            float dy = Mathf.Abs(y / (float)h * 2f - 1f);
            float d = Mathf.Max(dx, dy);
            float falloff = Mathf.Clamp01(Mathf.Pow(d, falloffStrength) - falloffStart);
            return elevation - falloff * 0.6f;
        }
    }
}
