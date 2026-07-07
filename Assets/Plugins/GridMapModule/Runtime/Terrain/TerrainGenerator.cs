using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates terrain grid from multi-octave Perlin noise with smoothing,
    /// distribution biases, rivers, and starting area flattening.
    /// Uses int biomeId instead of enum — fully data-driven via BiomeRegistrySO.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private BiomeRegistrySO biomeRegistry;

        // 硬编码的默认地貌 ID (与 BiomeRegistrySO.CreateDefault 一致)
        public const int BiomeDeepWater = 0;
        public const int BiomeShallowWater = 1;
        public const int BiomeSand = 2;
        public const int BiomeGrass = 3;
        public const int BiomeForest = 4;
        public const int BiomeDenseForest = 5;
        public const int BiomeRock = 6;
        public const int BiomeSnow = 7;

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
        public BiomeRegistrySO BiomeRegistry => biomeRegistry;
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

            float elevScale = Mathf.Max(terrainData.elevationScale, cachedWidth / 3.5f);
            float moistScale = Mathf.Max(terrainData.moistureScale, cachedWidth / 4f);

            float[,] rawElev = NoiseGenerator.GenerateNoiseMap(
                cachedWidth, cachedHeight,
                elevScale, terrainData.elevationOctaves,
                terrainData.elevationPersistence, terrainData.elevationLacunarity,
                terrainData.seed, Vector2.zero);

            if (terrainData.terrainSmoothness > 0f)
                rawElev = NoiseGenerator.ApplySmoothing(rawElev, cachedWidth, cachedHeight, terrainData.terrainSmoothness);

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

            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float elevation = heightMap[x, y];
                    float moisture = moistureMap[x, y];
                    int biomeId = DetermineBiome(elevation, moisture);
                    grid[x, y] = new TerrainCell { x = x, y = y, height = elevation, moisture = moisture, biomeId = biomeId };
                }
            }

            Debug.Log("[TerrainGenerator] Generated " + cachedWidth + "x" + cachedHeight + " terrain grid.");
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

        public void SetHeight(int x, int y, float height) { if (InBounds(x, y)) { heightMap[x, y] = Mathf.Clamp01(height); UpdateCell(x, y); } }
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
            int biomeId = DetermineBiome(elevation, moisture);
            grid[x, y] = new TerrainCell { x = x, y = y, height = elevation, moisture = moisture, biomeId = biomeId };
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

        /// <summary>根据高度和湿度判定地貌 ID</summary>
        private int DetermineBiome(float elevation, float moisture)
        {
            if (elevation < terrainData.seaLevel) return BiomeDeepWater;
            if (elevation < terrainData.beachLevel) return BiomeShallowWater;
            if (elevation < terrainData.beachLevel + 0.04f) return BiomeSand;
            if (elevation > terrainData.snowLevel) return BiomeSnow;
            if (elevation > terrainData.mountainLevel) return BiomeRock;
            if (moisture > terrainData.denseForestMoistureThreshold) return BiomeDenseForest;
            if (moisture > terrainData.forestMoistureThreshold) return BiomeForest;
            return BiomeGrass;
        }

        public int GetBiomeId(int x, int y) => InBounds(x, y) ? grid[x, y].biomeId : BiomeDeepWater;
        public TerrainCell GetCell(int x, int y) => InBounds(x, y) ? grid[x, y] : default;

        /// <summary>检查地貌 ID 是否在给定的 ID 列表中</summary>
        public bool IsBuildable(int x, int y, int[] allowedBiomes)
        {
            int id = GetBiomeId(x, y);
            return BiomeRegistrySO.Contains(id, allowedBiomes);
        }

        public bool IsWater(int x, int y)
        {
            int id = GetBiomeId(x, y);
            // 检查 registry
            if (biomeRegistry != null) return biomeRegistry.IsWater(id);
            return id == BiomeDeepWater || id == BiomeShallowWater;
        }

        /// <summary>获取指定坐标的寻路成本 (0=最佳 255=不可通行)</summary>
        public int GetPathfindingCost(int x, int y)
        {
            if (!InBounds(x, y)) return 255;
            int id = grid[x, y].biomeId;
            if (biomeRegistry != null) return biomeRegistry.GetPathCost(id);
            // fallback to old hardcoded values
            return id switch
            {
                BiomeDeepWater => terrainData.pathCostDeepWater,
                BiomeShallowWater => terrainData.pathCostShallowWater,
                BiomeSand => terrainData.pathCostSand,
                BiomeGrass => terrainData.pathCostGrass,
                BiomeForest => terrainData.pathCostForest,
                BiomeDenseForest => terrainData.pathCostDenseForest,
                BiomeRock => terrainData.pathCostRock,
                BiomeSnow => terrainData.pathCostSnow,
                _ => 255
            };
        }

        public bool IsWalkable(int x, int y) => GetPathfindingCost(x, y) < 255;
    }
}
