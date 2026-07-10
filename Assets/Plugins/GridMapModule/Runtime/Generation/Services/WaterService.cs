using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 05：水源系统生成 — 文档 §7.5
    /// 阶段 06：河流雕刻 — 文档 §7.5
    /// 生成 WaterMask + RiverMask + WaterDistanceMap。
    /// 河流在高度冻结前最后雕刻，确保不可被覆盖。
    /// </summary>
    public static class WaterService
    {
        public static void Generate(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;
            var wm = ctx.Water;

            if (tc.waterMode == TerrainDataSO.WaterMode.水域为主)
            {
                // ═══ 水域为主模式：先铺满水，噪声生成陆地岛屿 ═══
                GenerateWaterDominant(ctx);
            }
            else
            {
                // ═══ 陆地为主模式：地形噪声生成陆地，水系统挖河流和湖泊 ═══
                GenerateLandDominant(ctx);
            }

            // 计算 WaterDistanceMap (BFS) — 两种模式都需要
            ComputeWaterDistance(ctx);
        }

        /// <summary>
        /// 陆地为主模式：地形噪声生成陆地，水系统在陆地上挖河流和湖泊。
        /// 水只能由水系统产生（湖泊+河流），地形噪声不自动产生水。
        /// </summary>
        private static void GenerateLandDominant(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;
            var wm = ctx.Water;

            TerrainFlattenService.FlattenStartingArea(ctx);

            // 填平噪声凹陷：在水系统雕刻之前，先把地形清理干净
            // 此时 LakeMask 和 RiverMask 都为空，所有低于 seaLevel 的格子都是噪声凹陷
            int filledCount = 0;
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                {
                    if (hf.HeightMap[x, y] < tc.seaLevel)
                    {
                        hf.HeightMap[x, y] = tc.seaLevel + 0.02f;
                        filledCount++;
                    }
                }
            if (filledCount > 0)
                Debug.Log("[WaterService] 清理噪声凹陷: " + filledCount + " 格");

            // 湖泊雕刻：在干净的地形上主动生成湖泊
            LakeService.Generate(ctx);

            // 河流雕刻：在湖泊之后生成河流

            // 统计水域占比
            int preWaterCount = 0;
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (hf.HeightMap[x, y] < tc.seaLevel)
                        preWaterCount++;
            float preWaterRatio = preWaterCount / (float)(ctx.Width * ctx.Height);

            bool skipRivers = preWaterRatio >= 0.5f;
            if (skipRivers)
            {
                hf.Rivers = new List<List<Vector2Int>>();
            }
            else if (tc.riverCount > 0)
            {
                hf.Rivers = RiverGenerator.GenerateRivers(
                    hf.HeightMap, ctx.Width, ctx.Height,
                    tc.riverCount, tc.effectiveRiverWidth,
                    tc.seaLevel, ctx.GetStageSeed("River"),
                    tc.riverMinLengthMultiplier, tc.riverMeanderStrength);
            }
            else
            {
                hf.Rivers = new List<List<Vector2Int>>();
            }

            // SlopeMap 由 BuildableAnalysisService 统一计算（在所有水系统雕刻完成后）

            // 标记 RiverMask
            foreach (var river in hf.Rivers)
                foreach (var cell in river)
                    if (cell.x >= 0 && cell.x < ctx.Width && cell.y >= 0 && cell.y < ctx.Height)
                        wm.RiverMask[cell.x, cell.y] = true;

            // 扩展 RiverMask 到河道宽度
            int channelRadius = Mathf.Max(3, tc.effectiveRiverWidth + 2);
            var riverCells = new List<Vector2Int>();
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (wm.RiverMask[x, y]) riverCells.Add(new Vector2Int(x, y));

            foreach (var cell in riverCells)
                for (int dy = -channelRadius; dy <= channelRadius; dy++)
                    for (int dx = -channelRadius; dx <= channelRadius; dx++)
                    {
                        int nx = cell.x + dx, ny = cell.y + dy;
                        if (nx < 0 || nx >= ctx.Width || ny < 0 || ny >= ctx.Height) continue;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= channelRadius && hf.HeightMap[nx, ny] < tc.seaLevel)
                            wm.RiverMask[nx, ny] = true;
                    }

            // WaterMask = LakeMask | RiverMask
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    wm.WaterMask[x, y] = wm.LakeMask[x, y] || wm.RiverMask[x, y];
        }

        /// <summary>
        /// 水域为主模式：地形噪声值高的地方 = 陆地，低的地方 = 水。
        /// 不是以高度阈值区分，而是以噪声值排序区分。
        /// 陆地占比由 landRatio 控制。
        /// </summary>
        private static void GenerateWaterDominant(WorldGenerationContext ctx)
        {
            var tc = ctx.TerrainConfig;
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            float seaLevel = tc.seaLevel;
            int border = tc.effectiveBorderWidth;

            // 收集所有核心区域格子的噪声值，排序找 landRatio 分位点
            var cells = new List<(int x, int y, float noise)>();
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                {
                    if (border > 0 && (x < border || x >= ctx.Width - border || y < border || y >= ctx.Height - border))
                    {
                        // 边界墙（如果有）：强制为陆地
                        hf.HeightMap[x, y] = Mathf.Max(hf.HeightMap[x, y], 0.9f);
                        continue;
                    }
                    cells.Add((x, y, hf.HeightMap[x, y]));
                }

            // 按噪声值从高到低排序，前 landRatio% 是陆地
            cells.Sort((a, b) => b.noise.CompareTo(a.noise));
            int landCellCount = Mathf.RoundToInt(cells.Count * tc.landRatio);
            float landThreshold = landCellCount > 0 && landCellCount < cells.Count
                ? cells[landCellCount - 1].noise
                : 0.5f;

            // 分配：噪声 > landThreshold = 陆地，否则 = 水
            int actualLand = 0;
            foreach (var (x, y, noise) in cells)
            {
                if (noise >= landThreshold)
                {
                    // 陆地：映射到 seaLevel 以上
                    float t = (noise - landThreshold) / Mathf.Max(0.01f, 1f - landThreshold);
                    hf.HeightMap[x, y] = Mathf.Lerp(seaLevel + 0.05f, 0.9f, t);
                    actualLand++;
                }
                else
                {
                    // 水域：映射到 seaLevel 以下
                    float t = noise / Mathf.Max(0.01f, landThreshold);
                    hf.HeightMap[x, y] = Mathf.Lerp(seaLevel - 0.12f, seaLevel - 0.01f, t);
                    wm.WaterMask[x, y] = true;
                }
            }

            // 起始区域强制为陆地（不规则形状）
            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            float baseRadius = tc.startingAreaRadius;
            float noiseOffX = (ctx.WorldSeed % 999) * 0.7f;
            float noiseOffY = (ctx.WorldSeed % 777) * 0.9f;
            int ir = Mathf.CeilToInt(baseRadius * 1.5f);
            for (int y = Mathf.Max(0, cy - ir); y <= Mathf.Min(ctx.Height - 1, cy + ir); y++)
                for (int x = Mathf.Max(0, cx - ir); x <= Mathf.Min(ctx.Width - 1, cx + ir); x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > baseRadius * 1.5f) continue;

                    float nx = dx * 0.12f + noiseOffX;
                    float ny = dy * 0.12f + noiseOffY;
                    float n1 = Mathf.PerlinNoise(nx, ny) * 2f - 1f;
                    float n2 = Mathf.PerlinNoise(nx * 2.5f, ny * 2.5f) * 2f - 1f;
                    float distortion = (n1 * 0.6f + n2 * 0.4f) * baseRadius * 0.35f;
                    float effectiveRadius = baseRadius + distortion;

                    if (dist < effectiveRadius)
                    {
                        float t = 1f - (dist / Mathf.Max(1f, effectiveRadius));
                        t = t * t * (3f - 2f * t);
                        float targetH = tc.startingAreaElevation;
                        hf.HeightMap[x, y] = Mathf.Lerp(hf.HeightMap[x, y], targetH, t);
                        wm.WaterMask[x, y] = false;
                        ctx.Masks.StartAreaMask[x, y] = true;
                    }
                }

            // 河流生成（如果配置了）
            if (tc.riverCount > 0)
            {
                hf.Rivers = RiverGenerator.GenerateRivers(
                    hf.HeightMap, ctx.Width, ctx.Height,
                    tc.riverCount, tc.effectiveRiverWidth,
                    tc.seaLevel, ctx.GetStageSeed("River"),
                    tc.riverMinLengthMultiplier, tc.riverMeanderStrength);

                foreach (var river in hf.Rivers)
                    foreach (var cell in river)
                        if (cell.x >= 0 && cell.x < ctx.Width && cell.y >= 0 && cell.y < ctx.Height)
                        {
                            wm.RiverMask[cell.x, cell.y] = true;
                            wm.WaterMask[cell.x, cell.y] = true;
                        }
            }
            else
            {
                hf.Rivers = new List<List<Vector2Int>>();
            }

            // SlopeMap 由 BuildableAnalysisService 统一计算（在所有水系统雕刻完成后）

            float waterRatio = (ctx.Width * ctx.Height - actualLand) * 100f / (ctx.Width * ctx.Height);
            Debug.Log("[WaterService] 水域为主模式: 陆地=" + actualLand + "格 (" + (100f - waterRatio).ToString("F1") + "%) 水=" + waterRatio.ToString("F1") + "%");
        }

        /// <summary>
        /// BFS 计算每个格子到最近水源的距离 — 文档 §5.2
        /// </summary>
        private static void ComputeWaterDistance(WorldGenerationContext ctx)
        {
            var wm = ctx.Water;
            int w = ctx.Width, h = ctx.Height;
            int maxDist = w + h;

            // 初始化
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    wm.WaterDistanceMap[x, y] = wm.WaterMask[x, y] ? 0 : maxDist;

            // BFS (从所有水源同时扩散)
            var queue = new Queue<Vector2Int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (wm.WaterMask[x, y])
                        queue.Enqueue(new Vector2Int(x, y));

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                int curDist = wm.WaterDistanceMap[cur.x, cur.y];
                for (int d = 0; d < 4; d++)
                {
                    int nx = cur.x + dx[d];
                    int ny = cur.y + dy[d];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    if (wm.WaterDistanceMap[nx, ny] > curDist + 1)
                    {
                        wm.WaterDistanceMap[nx, ny] = curDist + 1;
                        queue.Enqueue(new Vector2Int(nx, ny));
                    }
                }
            }
        }
    }
}
