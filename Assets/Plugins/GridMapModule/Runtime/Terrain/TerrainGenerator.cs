using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates terrain grid from multi-octave Perlin noise with smoothing,
    /// distribution biases, rivers, and starting area flattening.
    /// Biome determination is fully data-driven via BiomeRegistrySO.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private BiomeRegistrySO biomeRegistry;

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

        /// <summary>从注册表数据驱动判定地貌 ID</summary>
        private int DetermineBiome(float elevation, float moisture)
        {
            if (biomeRegistry != null)
                return biomeRegistry.DetermineBiome(elevation, moisture);

            // fallback: 如果没有注册表，返回0
            return 0;
        }

        // ─── Editing API ───

        public void ModifyHeight(int x, int y, float delta) { if (InBounds(x, y)) { heightMap[x, y] = Mathf.Clamp01(heightMap[x, y] + delta); UpdateCell(x, y); } }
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
                { if (dx == 0 && dy == 0) continue; if (InBounds(x + dx, y + dy)) { avg += heightMap[x + dx, y + dy]; count++; } }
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

        public int GetBiomeId(int x, int y) => InBounds(x, y) ? grid[x, y].biomeId : 0;
        public TerrainCell GetCell(int x, int y) => InBounds(x, y) ? grid[x, y] : default;

        public bool IsBuildable(int x, int y, int[] allowedBiomes)
        {
            int id = GetBiomeId(x, y);
            return BiomeRegistrySO.Contains(id, allowedBiomes);
        }

        public bool IsWater(int x, int y)
        {
            int id = GetBiomeId(x, y);
            if (biomeRegistry != null) return biomeRegistry.IsWater(id);
            return false;
        }

        public int GetPathfindingCost(int x, int y)
        {
            if (!InBounds(x, y)) return 255;
            int id = grid[x, y].biomeId;
            if (biomeRegistry != null) return biomeRegistry.GetPathCost(id);
            return 255;
        }

        public bool IsWalkable(int x, int y) => GetPathfindingCost(x, y) < 255;
    }
}
