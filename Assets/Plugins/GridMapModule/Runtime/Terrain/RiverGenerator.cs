using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 河流生成器。
    /// 起点终点：随机从任意边出发到任意另一条边。
    /// 蜿蜒：用多个控制点 + Catmull-Rom 样条，控制点位置由 Perlin 噪声驱动，
    /// 偏移量可达地图尺寸的 40%，河流可以大幅弯曲（如东北→西→东南）。
    /// 雕刻：宽河道 + 河漫滩 + 平缓过渡。
    /// </summary>
    public static class RiverGenerator
    {
        public static List<List<Vector2Int>> GenerateRivers(
            float[,] heightMap, int width, int height,
            int riverCount, int riverWidth, float seaLevel, int seed,
            float minLengthMultiplier = 1f, float meanderStrengthRatio = 0.5f)
        {
            var rivers = new List<List<Vector2Int>>();
            var rng = new System.Random(seed + 7777);

            // 最低 1 条河流
            int count = Mathf.Max(1, riverCount);
            // 最小路径长度 = 地图长边 × 倍率，最低不低于地图长边的一半
            float minPathLength = Mathf.Max(width, height) * Mathf.Max(0.5f, minLengthMultiplier);
            // 河流面积上限：地图总面积的 80%
            int maxRiverArea = Mathf.FloorToInt(width * height * 0.8f);
            int totalRiverArea = 0;

            for (int i = 0; i < count; i++)
            {
                // 检查是否已达面积上限
                if (totalRiverArea >= maxRiverArea)
                {
                    Debug.Log("[RiverGenerator] 河流总面积已达上限 " + totalRiverArea + "/" + maxRiverArea + "，停止生成");
                    break;
                }

                List<Vector2Int> path = null;

                for (int attempt = 0; attempt < 10; attempt++)
                {
                    float noiseSeed = (float)(rng.NextDouble() * 10000);
                    float baseMeander = meanderStrengthRatio + 0.10f * (float)rng.NextDouble();
                    float meanderBoost = 1f + attempt * 0.12f;
                    float meanderStrength = Mathf.Min(width, height) * baseMeander * meanderBoost;
                    int controlPoints = 7 + rng.Next(4) + attempt;

                    path = GenerateSplinePath(width, height, rng,
                        noiseSeed, meanderStrength, controlPoints);

                    float pathLen = 0;
                    for (int p = 1; p < path.Count; p++)
                        pathLen += Vector2Int.Distance(path[p - 1], path[p]);

                    if (pathLen >= minPathLength)
                        break;
                }

                if (path != null && path.Count > 5)
                {
                    // 检查这条河会增加多少面积
                    int channelRadius = Mathf.Max(3, riverWidth + 2);
                    int estimatedArea = path.Count * (channelRadius * 2 + 1);
                    if (totalRiverArea + estimatedArea > maxRiverArea)
                    {
                        Debug.Log("[RiverGenerator] 河流 " + i + " 面积超限，跳过");
                        break;
                    }

                    CarveRiver(heightMap, width, height, path, riverWidth, seaLevel);
                    rivers.Add(path);
                    totalRiverArea += estimatedArea;
                }
            }

            return rivers;
        }

        /// <summary>
        /// 生成样条蜿蜒路径：
        /// 1. 随机选起点边和终点边
        /// 2. 沿起点→终点生成多个控制点，每个控制点用 Perlin 噪声大幅偏移
        /// 3. 用 Catmull-Rom 样条平滑连接所有控制点
        /// </summary>
        private static List<Vector2Int> GenerateSplinePath(
            int w, int h, System.Random rng,
            float noiseSeed, float meanderStrength, int controlCount)
        {
            // 随机选起点边和终点边
            int startEdge = rng.Next(4);
            int endEdge;
            do { endEdge = rng.Next(4); } while (endEdge == startEdge);

            float margin = 0.12f;
            Vector2 start = PickEdgePoint(startEdge, w, h, margin, rng);
            Vector2 end = PickEdgePoint(endEdge, w, h, margin, rng);

            // 生成控制点
            var ctrlPts = new List<Vector2> { start };
            Vector2 dir = (end - start);
            Vector2 normal = new Vector2(-dir.y, dir.x).normalized;

            for (int i = 1; i < controlCount - 1; i++)
            {
                float t = (float)i / (controlCount - 1);
                Vector2 basePt = Vector2.Lerp(start, end, t);

                // 用 Perlin 噪声决定偏移方向和大小
                float n1 = Mathf.PerlinNoise(t * 3f + noiseSeed, noiseSeed * 0.5f);
                float n2 = Mathf.PerlinNoise(noiseSeed, t * 3f + noiseSeed * 0.5f);
                float offset = (n1 * 2f - 1f) * meanderStrength;

                // 端点收敛
                float falloff = Mathf.Sin(t * Mathf.PI);
                basePt += normal * offset * falloff;

                // 加入第二噪声维度，让偏移不只是垂直于直线
                float sideOffset = (n2 * 2f - 1f) * meanderStrength * 0.3f * falloff;
                basePt += dir.normalized * sideOffset;

                // 限制在地图范围内
                basePt.x = Mathf.Clamp(basePt.x, w * 0.05f, w * 0.95f);
                basePt.y = Mathf.Clamp(basePt.y, h * 0.05f, h * 0.95f);

                ctrlPts.Add(basePt);
            }
            ctrlPts.Add(end);

            // Catmull-Rom 样条插值 — 采样数按地图尺寸缩放
            var path = new List<Vector2Int>();
            var visited = new HashSet<Vector2Int>();
            float pathLength = Vector2.Distance(start, end);
            int subdivisions = Mathf.Max(20, Mathf.CeilToInt(pathLength / 8f));

            for (int i = 0; i < ctrlPts.Count - 1; i++)
            {
                Vector2 p0 = i == 0 ? ctrlPts[0] : ctrlPts[i - 1];
                Vector2 p1 = ctrlPts[i];
                Vector2 p2 = ctrlPts[i + 1];
                Vector2 p3 = i + 2 < ctrlPts.Count ? ctrlPts[i + 2] : ctrlPts[ctrlPts.Count - 1];

                for (int s = 0; s < subdivisions; s++)
                {
                    float t = (float)s / subdivisions;
                    Vector2 pt = CatmullRom(p0, p1, p2, p3, t);
                    int x = Mathf.Clamp(Mathf.RoundToInt(pt.x), 0, w - 1);
                    int y = Mathf.Clamp(Mathf.RoundToInt(pt.y), 0, h - 1);
                    var gridPt = new Vector2Int(x, y);
                    if (!visited.Contains(gridPt))
                    {
                        visited.Add(gridPt);
                        path.Add(gridPt);
                    }
                }
            }
            // 加终点
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(end.x), 0, w - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt(end.y), 0, h - 1);
                var endPt = new Vector2Int(x, y);
                if (!visited.Contains(endPt)) path.Add(endPt);
            }

            return path;
        }

        /// <summary>Catmull-Rom 样条插值</summary>
        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>在指定边上随机选一个点</summary>
        private static Vector2 PickEdgePoint(int edge, int w, int h, float margin, System.Random rng)
        {
            float t = Mathf.Lerp(margin, 1f - margin, (float)rng.NextDouble());
            return edge switch
            {
                0 => new Vector2(t * w, 0),          // 上边 (北)
                1 => new Vector2(w - 1, t * h),       // 右边 (东)
                2 => new Vector2(t * w, h - 1),       // 下边 (南)
                _ => new Vector2(0, t * h),            // 左边 (西)
            };
        }

        /// <summary>
        /// 雕刻河流：宽河道 + 河漫滩 + 外围平缓过渡。
        /// </summary>
        private static void CarveRiver(
            float[,] heightMap, int w, int h, List<Vector2Int> path,
            int riverWidth, float seaLevel)
        {
            float riverTarget = seaLevel - 0.06f;
            float bankTarget = seaLevel + 0.03f;

            int channelRadius = Mathf.Max(3, riverWidth + 2);
            int bankRadius = channelRadius + 6;
            int blendRadius = channelRadius + 14;

            // 使用 float[,] 直接标记距离，避免 Dictionary 开销
            float[,] distMap = new float[w, h];
            bool[,] touched = new bool[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    distMap[x, y] = float.MaxValue;

            foreach (var cell in path)
            {
                int startX = Mathf.Max(0, cell.x - blendRadius);
                int endX = Mathf.Min(w - 1, cell.x + blendRadius);
                int startY = Mathf.Max(0, cell.y - blendRadius);
                int endY = Mathf.Min(h - 1, cell.y + blendRadius);
                for (int y = startY; y <= endY; y++)
                {
                    for (int x = startX; x <= endX; x++)
                    {
                        float dist = Mathf.Sqrt((x - cell.x) * (x - cell.x) + (y - cell.y) * (y - cell.y));
                        if (dist > blendRadius) continue;
                        if (dist < distMap[x, y])
                        {
                            distMap[x, y] = dist;
                            touched[x, y] = true;
                        }
                    }
                }
            }

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!touched[x, y]) continue;
                    float dist = distMap[x, y];
                    float current = heightMap[x, y];

                    if (dist <= channelRadius)
                    {
                        // 河道：强制压到水面以下，保证连续
                        float t = dist / Mathf.Max(1f, channelRadius);
                        float maxH = seaLevel - 0.01f;
                        float targetH = Mathf.Lerp(riverTarget, maxH, t * 0.5f);
                        heightMap[x, y] = Mathf.Min(current, targetH);
                    }
                    else if (dist <= bankRadius)
                    {
                        float t = (dist - channelRadius) / Mathf.Max(1f, bankRadius - channelRadius);
                        float blend = (1f - t) * (1f - t) * 0.85f;
                        heightMap[x, y] = Mathf.Lerp(current, bankTarget, blend);
                    }
                    else
                    {
                        float t = (dist - bankRadius) / Mathf.Max(1f, blendRadius - bankRadius);
                        float blend = (1f - t) * (1f - t) * 0.3f;
                        heightMap[x, y] = Mathf.Lerp(current, bankTarget, blend);
                    }
                }
            }
        }
    }
}
