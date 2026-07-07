using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates river paths using midpoint displacement and carves them into the heightmap.
    /// Rivers flow from high-elevation source points down to the nearest sea/water cell.
    /// </summary>
    public static class RiverGenerator
    {
        /// <summary>
        /// Generate and carve rivers into the heightmap.
        /// </summary>
        /// <param name="heightMap">The raw elevation grid [0,1]</param>
        /// <param name="width">Map width</param>
        /// <param name="height">Map height</param>
        /// <param name="riverCount">Number of rivers to generate</param>
        /// <param name="riverWidth">Width of river in cells</param>
        /// <param name="seaLevel">Sea level threshold</param>
        /// <param name="seed">Random seed</param>
        /// <returns>List of river paths (each path is a list of grid coordinates)</returns>
        public static List<List<Vector2Int>> GenerateRivers(
            float[,] heightMap, int width, int height,
            int riverCount, int riverWidth, float seaLevel, int seed)
        {
            var rivers = new List<List<Vector2Int>>();
            var rng = new System.Random(seed + 7777);

            for (int i = 0; i < riverCount; i++)
            {
                // Find a high-elevation source point
                Vector2Int source = FindHighestPoint(heightMap, width, height, rng, seaLevel);
                if (source.x < 0) continue;

                // Trace downhill to sea
                var path = TraceDownhill(heightMap, width, height, source, seaLevel, rng);
                if (path.Count > 5) // Only keep meaningful rivers
                {
                    CarveRiver(heightMap, width, height, path, riverWidth, seaLevel);
                    rivers.Add(path);
                }
            }

            return rivers;
        }

        private static Vector2Int FindHighestPoint(
            float[,] heightMap, int w, int h, System.Random rng, float seaLevel)
        {
            // Sample random candidates and pick the highest one above mountain level
            float bestHeight = 0f;
            Vector2Int best = new Vector2Int(-1, -1);

            for (int attempt = 0; attempt < 50; attempt++)
            {
                int x = rng.Next(w / 4, w * 3 / 4);
                int y = rng.Next(h / 4, h * 3 / 4);

                if (heightMap[x, y] > 0.65f && heightMap[x, y] > bestHeight)
                {
                    bestHeight = heightMap[x, y];
                    best = new Vector2Int(x, y);
                }
            }

            return best;
        }

        private static List<Vector2Int> TraceDownhill(
            float[,] heightMap, int mapW, int mapH, Vector2Int start, float seaLevel, System.Random rng)
        {
            var path = new List<Vector2Int>();
            var current = start;
            int maxSteps = mapW + mapH; // Safety limit

            for (int step = 0; step < maxSteps; step++)
            {
                path.Add(current);

                // Already reached water
                if (heightMap[current.x, current.y] < seaLevel)
                    break;

                // Find lowest neighbor
                float minH = heightMap[current.x, current.y];
                Vector2Int next = current;
                bool found = false;

                // 8-directional search
                int[] dx = { -1, 0, 1, -1, 1, -1, 0, 1 };
                int[] dy = { -1, -1, -1, 0, 0, 1, 1, 1 };

                // Shuffle directions slightly for natural curves
                for (int i = 0; i < 8; i++)
                {
                    int j = rng.Next(i, 8);
                    (dx[i], dx[j]) = (dx[j], dx[i]);
                    (dy[i], dy[j]) = (dy[j], dy[i]);
                }

                for (int d = 0; d < 8; d++)
                {
                    int nx = current.x + dx[d];
                    int ny = current.y + dy[d];
                    if (nx < 0 || nx >= mapW || ny < 0 || ny >= mapH) continue;

                    // Prefer downhill, allow slight uphill for natural meandering
                    float neighborH = heightMap[nx, ny];
                    if (neighborH < minH || (neighborH < minH + 0.02f && rng.NextDouble() < 0.3f))
                    {
                        minH = neighborH;
                        next = new Vector2Int(nx, ny);
                        found = true;
                    }
                }

                if (!found || next == current)
                    break;

                current = next;
            }

            return path;
        }

        private static void CarveRiver(
            float[,] heightMap, int w, int h, List<Vector2Int> path, int width, float seaLevel)
        {
            foreach (var cell in path)
            {
                for (int dy = -width; dy <= width; dy++)
                {
                    for (int dx = -width; dx <= width; dx++)
                    {
                        int x = cell.x + dx;
                        int y = cell.y + dy;
                        if (x < 0 || x >= w || y < 0 || y >= h) continue;

                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist > width) continue;

                        // Lower elevation to just below beach level to create shallow water
                        float target = seaLevel - 0.03f;
                        float falloff = 1f - dist / (width + 1f);
                        heightMap[x, y] = Mathf.Lerp(heightMap[x, y], target, falloff * 0.8f);
                    }
                }
            }
        }
    }
}
