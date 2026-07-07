using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates terrain grid from multi-octave Perlin noise with smoothing,
    /// distribution biases, rivers, and starting area flattening.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [SerializeField] private TerrainDataSO terrainData;

        private TerrainCell[,] grid;
        private float[,] heightMap;
        private float[,] moistureMap;
        private int cachedWidth;
        private int cachedHeight;
        private List<List<Vector2Int>> rivers;

        public int Width => cachedWidth;
        public int Height => cachedHeight;
        public TerrainCell[,] Grid => grid;
        public float[,] HeightMap => heightMap;
        public float[,] MoistureMap => moistureMap;
        public bool IsGenerated => grid != null;
        public TerrainDataSO Data => terrainData;
        public List<List<Vector2Int>> Rivers => rivers;

        public void Generate()
        {
            if (terrainData == null)
            {
                Debug.LogError("[TerrainGenerator] terrainData is not assigned!");
                return;
            }

            cachedWidth = terrainData.mapWidth;
            cachedHeight = terrainData.mapHeight;
            grid = new TerrainCell[cachedWidth, cachedHeight];
            heightMap = new float[cachedWidth, cachedHeight];
            moistureMap = new float[cachedWidth, cachedHeight];

            // 噪声 scale 跟地图尺寸成比例，保证大地图也有连续的地貌群系
            // 大约 3-4 个主要地貌特征跨越整张地图
            float elevScale = Mathf.Max(terrainData.elevationScale, cachedWidth / 3.5f);
            float moistScale = Mathf.Max(terrainData.moistureScale, cachedWidth / 4f);

            float[,] rawElev = NoiseGenerator.GenerateNoiseMap(
                cachedWidth, cachedHeight,
                elevScale, terrainData.elevationOctaves,
                terrainData.elevationPersistence, terrainData.elevationLacunarity,
                terrainData.seed, Vector2.zero);

            // Apply smoothing
            if (terrainData.terrainSmoothness > 0f)
                rawElev = NoiseGenerator.ApplySmoothing(rawElev, cachedWidth, cachedHeight, terrainData.terrainSmoothness);

            // Apply distribution biases
            rawElev = NoiseGenerator.ApplyBiases(rawElev, cachedWidth, cachedHeight,
                terrainData.waterBias, terrainData.mountainBias, terrainData.flatnessBias);

            float[,] rawMoist = NoiseGenerator.GenerateNoiseMap(
                cachedWidth, cachedHeight,
                moistScale, terrainData.moistureOctaves,
                terrainData.moisturePersistence, terrainData.moistureLacunarity,
                terrainData.seed + 1000, Vector2.zero);

            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float elevation = rawElev[x, y];
                    float moisture = rawMoist[x, y];

                    if (terrainData.useFalloff)
                        elevation = ApplyFalloff(x, y, elevation);

                    heightMap[x, y] = elevation;
                    moistureMap[x, y] = moisture;
                }
            }

            // Rivers
            if (terrainData.riverCount > 0)
            {
                rivers = RiverGenerator.GenerateRivers(
                    heightMap, cachedWidth, cachedHeight,
                    terrainData.riverCount, terrainData.riverWidth,
                    terrainData.seaLevel, terrainData.seed);
            }
            else
                rivers = new List<List<Vector2Int>>();

            FlattenStartingArea();

            // Build grid
            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float elevation = heightMap[x, y];
                    float moisture = moistureMap[x, y];
                    TerrainType type = DetermineTerrainType(elevation, moisture);
                    grid[x, y] = new TerrainCell { x = x, y = y, height = elevation, moisture = moisture, terrainType = type };
                }
            }

            Debug.Log($"[TerrainGenerator] Generated {cachedWidth}x{cachedHeight} terrain grid.");
        }

        public void Regenerate(TerrainPreset preset, MapSize mapSize, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.mapSize = mapSize;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        public void Regenerate(TerrainPreset preset, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        // ─── Editing API ───

        public void ModifyHeight(int x, int y, float delta)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = Mathf.Clamp01(heightMap[x, y] + delta);
            UpdateCell(x, y);
        }

        public void SetHeight(int x, int y, float height)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = Mathf.Clamp01(height);
            UpdateCell(x, y);
        }

        public float GetHeight(int x, int y) => InBounds(x, y) ? heightMap[x, y] : 0f;

        public void FlattenTowards(int x, int y, float targetHeight, float lerp)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = Mathf.Lerp(heightMap[x, y], targetHeight, lerp);
            UpdateCell(x, y);
        }

        public void SmoothCell(int x, int y, float lerp)
        {
            if (!InBounds(x, y)) return;
            float avg = 0f; int count = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    if (InBounds(x + dx, y + dy)) { avg += heightMap[x + dx, y + dy]; count++; }
                }
            if (count > 0) { avg /= count; heightMap[x, y] = Mathf.Lerp(heightMap[x, y], avg, lerp); UpdateCell(x, y); }
        }

        public void FloodCell(int x, int y)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = terrainData.seaLevel - 0.05f;
            UpdateCell(x, y);
        }

        private void UpdateCell(int x, int y)
        {
            float elevation = heightMap[x, y];
            float moisture = moistureMap[x, y];
            TerrainType type = DetermineTerrainType(elevation, moisture);
            grid[x, y] = new TerrainCell { x = x, y = y, height = elevation, moisture = moisture, terrainType = type };
        }

        private bool InBounds(int x, int y) => grid != null && x >= 0 && x < cachedWidth && y >= 0 && y < cachedHeight;

        private void FlattenStartingArea()
        {
            int cx = cachedWidth / 2, cy = cachedHeight / 2;
            float r = terrainData.startingAreaRadius, targetElev = terrainData.startingAreaElevation;
            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < r)
                    {
                        float t = 1f - (dist / r);
                        t = t * t * (3f - 2f * t);
                        heightMap[x, y] = Mathf.Lerp(heightMap[x, y], targetElev, t);
                        moistureMap[x, y] = Mathf.Lerp(moistureMap[x, y], 0.3f, t);
                    }
                }
            }
        }

        private float ApplyFalloff(int x, int y, float elevation)
        {
            float dx = Mathf.Abs(x / (float)cachedWidth * 2f - 1f);
            float dy = Mathf.Abs(y / (float)cachedHeight * 2f - 1f);
            float d = Mathf.Max(dx, dy);
            float falloff = Mathf.Clamp01(Mathf.Pow(d, terrainData.falloffStrength) - terrainData.falloffStart);
            return elevation - falloff * 0.6f;
        }

        private TerrainType DetermineTerrainType(float elevation, float moisture)
        {
            if (elevation < terrainData.seaLevel) return TerrainType.DeepWater;
            if (elevation < terrainData.beachLevel) return TerrainType.ShallowWater;
            if (elevation < terrainData.beachLevel + 0.04f) return TerrainType.Sand;
            if (elevation > terrainData.snowLevel) return TerrainType.Snow;
            if (elevation > terrainData.mountainLevel) return TerrainType.Rock;
            if (moisture > terrainData.denseForestMoistureThreshold) return TerrainType.DenseForest;
            if (moisture > terrainData.forestMoistureThreshold) return TerrainType.Forest;
            return TerrainType.Grass;
        }

        public TerrainType GetTerrainType(int x, int y) => InBounds(x, y) ? grid[x, y].terrainType : TerrainType.DeepWater;
        public TerrainCell GetCell(int x, int y) => InBounds(x, y) ? grid[x, y] : default;

        public bool IsBuildable(int x, int y, TerrainType[] allowedTypes)
        {
            TerrainType t = GetTerrainType(x, y);
            if (allowedTypes == null || allowedTypes.Length == 0) return true;
            foreach (var allowed in allowedTypes) if (t == allowed) return true;
            return false;
        }

        public bool IsWater(int x, int y)
        {
            TerrainType t = GetTerrainType(x, y);
            return t == TerrainType.DeepWater || t == TerrainType.ShallowWater;
        }

        /// <summary>获取指定坐标的寻路成本 (0=最佳 255=不可通行)</summary>
        public int GetPathfindingCost(int x, int y)
        {
            if (!InBounds(x, y) || terrainData == null) return 255;
            return grid[x, y].terrainType switch
            {
                TerrainType.DeepWater => terrainData.pathCostDeepWater,
                TerrainType.ShallowWater => terrainData.pathCostShallowWater,
                TerrainType.Sand => terrainData.pathCostSand,
                TerrainType.Grass => terrainData.pathCostGrass,
                TerrainType.Forest => terrainData.pathCostForest,
                TerrainType.DenseForest => terrainData.pathCostDenseForest,
                TerrainType.Rock => terrainData.pathCostRock,
                TerrainType.Snow => terrainData.pathCostSnow,
                _ => 255
            };
        }

        /// <summary>该格子是否可通行 (寻路成本 < 255)</summary>
        public bool IsWalkable(int x, int y) => GetPathfindingCost(x, y) < 255;
    }
}
