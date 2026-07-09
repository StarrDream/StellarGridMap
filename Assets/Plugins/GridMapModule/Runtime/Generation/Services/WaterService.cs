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

            // 阶段 07：局部平整 (在湖泊和河流之前)
            TerrainFlattenService.FlattenStartingArea(ctx);

            // 湖泊生成：先识别洼地形成湖泊，再生成河流
            // 管线顺序：噪声地形 → 湖泊雕刻 → 河流雕刻
            LakeService.Generate(ctx);

            // 先统计当前水域占比（不含河流）
            int preWaterCount = 0;
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (hf.HeightMap[x, y] < tc.seaLevel)
                        preWaterCount++;
            float preWaterRatio = preWaterCount / (float)(ctx.Width * ctx.Height);

            // 水域≥50%时不生成河流，天然海岸线足够 — 用户需求
            bool skipRivers = preWaterRatio >= 0.5f;
            if (skipRivers)
            {
                Debug.Log("[WaterService] 水域占比 " + (preWaterRatio * 100).ToString("F1") + "% ≥ 50%，跳过河流生成，使用天然海岸线");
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

            // 河流雕刻后重算 SlopeMap — 文档 §8 注意事项
            HeightMapService.ComputeSlopeMap(ctx);

            // 标记河流格子到 RiverMask（在 WaterMask 生成之前）
            foreach (var river in hf.Rivers)
            {
                foreach (var cell in river)
                {
                    if (cell.x >= 0 && cell.x < ctx.Width && cell.y >= 0 && cell.y < ctx.Height)
                        wm.RiverMask[cell.x, cell.y] = true;
                }
            }

            // 扩展 RiverMask：把河道宽度范围内的格子也标记为 RiverMask
            // 这样填平时不会误填河道
            int channelRadius = Mathf.Max(3, tc.effectiveRiverWidth + 2);
            var riverCells = new List<Vector2Int>();
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (wm.RiverMask[x, y]) riverCells.Add(new Vector2Int(x, y));

            foreach (var cell in riverCells)
            {
                for (int dy = -channelRadius; dy <= channelRadius; dy++)
                    for (int dx = -channelRadius; dx <= channelRadius; dx++)
                    {
                        int nx = cell.x + dx, ny = cell.y + dy;
                        if (nx < 0 || nx >= ctx.Width || ny < 0 || ny >= ctx.Height) continue;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= channelRadius && hf.HeightMap[nx, ny] < tc.seaLevel)
                            wm.RiverMask[nx, ny] = true;
                    }
            }

            // 填平残留水缝：找所有低于海平面但不在 LakeMask/RiverMask 中的格子
            // 先标记所有"紧邻 RiverMask 或 LakeMask"的低于海平面格子为河道/湖泊延伸
            int border = tc.effectiveBorderWidth;
            
            // 迭代扩展：把低于海平面且紧邻已标记水体的格子补标记
            bool changed = true;
            int iterations = 0;
            while (changed && iterations < 20)
            {
                changed = false;
                iterations++;
                for (int y = border; y < ctx.Height - border; y++)
                    for (int x = border; x < ctx.Width - border; x++)
                    {
                        if (hf.HeightMap[x, y] >= tc.seaLevel) continue;
                        if (wm.RiverMask[x, y] || wm.LakeMask[x, y]) continue;
                        // 检查 4 邻域是否有 RiverMask 或 LakeMask
                        int[] dx2 = { 1, -1, 0, 0 };
                        int[] dy2 = { 0, 0, 1, -1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x + dx2[d], ny = y + dy2[d];
                            if (nx < 0 || nx >= ctx.Width || ny < 0 || ny >= ctx.Height) continue;
                            if (wm.RiverMask[nx, ny])
                            {
                                wm.RiverMask[x, y] = true;
                                changed = true;
                                break;
                            }
                            if (wm.LakeMask[nx, ny])
                            {
                                wm.LakeMask[x, y] = true;
                                changed = true;
                                break;
                            }
                        }
                    }
            }

            // 现在填平剩余的孤立小水洼
            var unmarkedWater = new HashSet<Vector2Int>();
            for (int y = border; y < ctx.Height - border; y++)
                for (int x = border; x < ctx.Width - border; x++)
                {
                    if (hf.HeightMap[x, y] < tc.seaLevel && !wm.LakeMask[x, y] && !wm.RiverMask[x, y])
                        unmarkedWater.Add(new Vector2Int(x, y));
                }

            // Flood fill 找连通块，只填平小水洼
            var fillVisited = new HashSet<Vector2Int>();
            int filledCount = 0;
            foreach (var cell in unmarkedWater)
            {
                if (fillVisited.Contains(cell)) continue;
                var blob = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(cell);
                fillVisited.Add(cell);
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    blob.Add(c);
                    int[] dx2 = { 1, -1, 0, 0 };
                    int[] dy2 = { 0, 0, 1, -1 };
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = c.x + dx2[d], ny = c.y + dy2[d];
                        var n = new Vector2Int(nx, ny);
                        if (nx < border || nx >= ctx.Width - border || ny < border || ny >= ctx.Height - border) continue;
                        if (fillVisited.Contains(n) || !unmarkedWater.Contains(n)) continue;
                        fillVisited.Add(n);
                        q.Enqueue(n);
                    }
                }
                if (blob.Count < tc.lakeMinSize)
                {
                    foreach (var c in blob)
                        hf.HeightMap[c.x, c.y] = tc.seaLevel + 0.01f;
                    filledCount += blob.Count;
                }
                else
                {
                    foreach (var c in blob)
                        wm.LakeMask[c.x, c.y] = true;
                }
            }
            if (filledCount > 0)
                Debug.Log("[WaterService] 填平残留水缝: " + filledCount + " 格");

            // 生成 WaterMask：高程低于 seaLevel 的格子 = 水
            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    bool isWater = hf.HeightMap[x, y] < tc.seaLevel;
                    wm.WaterMask[x, y] = isWater;
                }
            }

            // 标记河流格子到 WaterMask
            foreach (var river in hf.Rivers)
            {
                foreach (var cell in river)
                {
                    if (cell.x >= 0 && cell.x < ctx.Width && cell.y >= 0 && cell.y < ctx.Height)
                    {
                        wm.WaterMask[cell.x, cell.y] = true;
                    }
                }
            }

            // 标记湖泊格子到 WaterMask
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (wm.LakeMask[x, y])
                        wm.WaterMask[x, y] = true;

            // 计算 WaterDistanceMap (BFS)
            ComputeWaterDistance(ctx);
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
