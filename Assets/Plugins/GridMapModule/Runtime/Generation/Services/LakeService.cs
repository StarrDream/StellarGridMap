using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 湖泊生成 — 文档 §7.5 水源系统
    /// 在河流雕刻之前，识别自然洼地并加深形成圆形湖泊。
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

                    var basin = new List<Vector2Int>();
                    var queue = new Queue<Vector2Int>();
                    queue.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;
                    int minX = x, maxX = x, minY = y, maxY = y;

                    while (queue.Count > 0)
                    {
                        var cur = queue.Dequeue();
                        basin.Add(cur);
                        if (cur.x < minX) minX = cur.x; if (cur.x > maxX) maxX = cur.x;
                        if (cur.y < minY) minY = cur.y; if (cur.y > maxY) maxY = cur.y;

                        int[] dx = { 1, -1, 0, 0 };
                        int[] dy = { 0, 0, 1, -1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = cur.x + dx[d], ny = cur.y + dy[d];
                            if (nx < border || nx >= w - border || ny < border || ny >= h - border) continue;
                            if (visited[nx, ny]) continue;
                            if (hf.HeightMap[nx, ny] >= seaLevel) continue;
                            visited[nx, ny] = true;
                            queue.Enqueue(new Vector2Int(nx, ny));
                        }
                    }

                    if (basin.Count < tc.lakeMinSize) continue;

                    // 形状过滤：长宽比和填充率，避免细长水缝
                    int bw = maxX - minX + 1, bh = maxY - minY + 1;
                    float aspect = (float)Mathf.Max(bw, bh) / Mathf.Max(1, Mathf.Min(bw, bh));
                    if (aspect > 2.5f) continue;
                    float fillRatio = (float)basin.Count / (bw * bh);
                    if (fillRatio < 0.3f) continue;

                    basins.Add(basin);
                }
            }

            // 限制湖泊数量
            if (basins.Count > tc.lakeMaxCount)
            {
                basins.Sort((a, b) => b.Count.CompareTo(a.Count));
                basins = basins.GetRange(0, tc.lakeMaxCount);
            }

            // 2. 加深每个湖泊为圆形水体
            int lakeCount = 0;
            foreach (var basin in basins)
            {
                // 计算湖泊中心和半径
                float cx = 0, cy = 0;
                foreach (var c in basin) { cx += c.x; cy += c.y; }
                cx /= basin.Count; cy /= basin.Count;

                // 用平均距离作为湖泊半径（比 maxRadius 更稳定，避免细长突出）
                float avgRadius = 0;
                foreach (var c in basin)
                    avgRadius += Mathf.Sqrt((c.x - cx) * (c.x - cx) + (c.y - cy) * (c.y - cy));
                avgRadius /= basin.Count;
                float lakeRadius = Mathf.Max(avgRadius * 1.2f, 4f);

                // 限制最大尺寸
                float maxAllowedRadius = Mathf.Sqrt(tc.lakeMaxSize / Mathf.PI);
                lakeRadius = Mathf.Min(lakeRadius, maxAllowedRadius);

                float lakeDepth = seaLevel - 0.08f;
                int ir = Mathf.CeilToInt(lakeRadius + 2);

                // 圆形雕刻：中心最深，边缘渐变
                for (int dy = -ir; dy <= ir; dy++)
                {
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int lx = Mathf.RoundToInt(cx) + dx, ly = Mathf.RoundToInt(cy) + dy;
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
                            // 湖岸：缓坡过渡（2 格范围）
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

            // 3. 填平未被选为湖泊的残留水域（消除噪音细缝）
            for (int y = border; y < h - border; y++)
                for (int x = border; x < w - border; x++)
                {
                    if (!wm.LakeMask[x, y] && hf.HeightMap[x, y] < seaLevel)
                    {
                        hf.HeightMap[x, y] = seaLevel + 0.01f;
                    }
                }

            if (lakeCount > 0)
                Debug.Log("[LakeService] 生成 " + lakeCount + " 个湖泊 (" + basins.Count + " 个洼地)");
        }
    }
}
