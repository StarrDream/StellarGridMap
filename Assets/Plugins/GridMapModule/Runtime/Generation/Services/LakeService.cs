using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 湖泊生成 — 文档 §7.5 水源系统
    /// 在河流雕刻之前，识别自然洼地并加深形成湖泊。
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

            // 1. 找所有低于海平面的洼地区域（Flood Fill）
            var visited = new bool[w, h];
            var basins = new List<List<Vector2Int>>();

            for (int y = border; y < h - border; y++)
            {
                for (int x = border; x < w - border; x++)
                {
                    if (visited[x, y]) continue;
                    if (hf.HeightMap[x, y] >= seaLevel) continue;

                    // Flood Fill 找连通区域
                    var basin = new List<Vector2Int>();
                    var queue = new Queue<Vector2Int>();
                    queue.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;

                    while (queue.Count > 0)
                    {
                        var cur = queue.Dequeue();
                        basin.Add(cur);

                        int[] dx = { 1, -1, 0, 0 };
                        int[] dy = { 0, 0, 1, -1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = cur.x + dx[d];
                            int ny = cur.y + dy[d];
                            if (nx < border || nx >= w - border || ny < border || ny >= h - border) continue;
                            if (visited[nx, ny]) continue;
                            if (hf.HeightMap[nx, ny] >= seaLevel) continue;
                            visited[nx, ny] = true;
                            queue.Enqueue(new Vector2Int(nx, ny));
                        }
                    }

                    // 过滤太小的洼地
                    if (basin.Count >= tc.lakeMinSize)
                        basins.Add(basin);
                }
            }

            // 限制湖泊数量
            if (basins.Count > tc.lakeMaxCount)
            {
                // 按面积从大到小排序，只保留最大的 N 个
                basins.Sort((a, b) => b.Count.CompareTo(a.Count));
                basins = basins.GetRange(0, tc.lakeMaxCount);
            }

            // 2. 加深每个湖泊：把湖底挖深，周围扩展形成自然湖岸
            int lakeCount = 0;
            foreach (var basin in basins)
            {
                if (basin.Count > tc.lakeMaxSize)
                {
                    // 太大的洼地缩小：只保留中心区域
                    basin.Sort((a, b) =>
                    {
                        float da = 0, db = 0;
                        foreach (var c in basin) { da += Mathf.Abs(a.x - c.x) + Mathf.Abs(a.y - c.y); }
                        foreach (var c in basin) { db += Mathf.Abs(b.x - c.x) + Mathf.Abs(b.y - c.y); }
                        return da.CompareTo(db);
                    });
                    basin.RemoveRange(tc.lakeMaxSize, basin.Count - tc.lakeMaxSize);
                }

                // 计算湖泊中心
                float cx = 0, cy = 0;
                foreach (var c in basin) { cx += c.x; cy += c.y; }
                cx /= basin.Count; cy /= basin.Count;

                // 湖泊半径
                float maxRadius = 0;
                foreach (var c in basin)
                {
                    float d = Mathf.Sqrt((c.x - cx) * (c.x - cx) + (c.y - cy) * (c.y - cy));
                    if (d > maxRadius) maxRadius = d;
                }
                maxRadius = Mathf.Max(maxRadius, 3f);

                // 加深湖底：中心最深，边缘渐变到海平面
                float lakeDepth = seaLevel - 0.08f;
                int expandRadius = Mathf.Max(2, Mathf.RoundToInt(maxRadius * 0.3f));

                foreach (var cell in basin)
                {
                    float distToCenter = Mathf.Sqrt((cell.x - cx) * (cell.x - cx) + (cell.y - cy) * (cell.y - cy));
                    float t = distToCenter / maxRadius;
                    float targetH = Mathf.Lerp(lakeDepth, seaLevel - 0.01f, t);
                    hf.HeightMap[cell.x, cell.y] = Mathf.Min(hf.HeightMap[cell.x, cell.y], targetH);
                    wm.LakeMask[cell.x, cell.y] = true;
                }

                // 扩展湖岸：周围一圈渐变降低，形成自然缓坡
                foreach (var cell in basin)
                {
                    for (int dy = -expandRadius; dy <= expandRadius; dy++)
                        for (int dx = -expandRadius; dx <= expandRadius; dx++)
                        {
                            int nx = cell.x + dx, ny = cell.y + dy;
                            if (nx < border || nx >= w - border || ny < border || ny >= h - border) continue;
                            if (wm.LakeMask[nx, ny]) continue;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist > expandRadius) continue;
                            float currentH = hf.HeightMap[nx, ny];
                            if (currentH < seaLevel + 0.05f)
                            {
                                // 只降低接近水面的陆地
                                float blend = (1f - dist / expandRadius) * 0.5f;
                                hf.HeightMap[nx, ny] = Mathf.Lerp(currentH, seaLevel - 0.01f, blend);
                                if (hf.HeightMap[nx, ny] < seaLevel)
                                    wm.LakeMask[nx, ny] = true;
                            }
                        }
                }

                lakeCount++;
            }

            if (lakeCount > 0)
                Debug.Log("[LakeService] 生成 " + lakeCount + " 个湖泊 (" + basins.Count + " 个洼地)");
        }
    }
}
