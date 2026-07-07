using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Generates and stores terrain grid data using multi-octave Perlin noise.
    /// Supports rivers, starting area flattening, and runtime terrain editing.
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

            float[,] rawElev = NoiseGenerator.GenerateNoiseMap(
                cachedWidth, cachedHeight,
                terrainData.elevationScale, terrainData.elevationOctaves,
                terrainData.elevationPersistence, terrainData.elevationLacunarity,
                terrainData.seed, Vector2.zero);

            float[,] rawMoist = NoiseGenerator.GenerateNoiseMap(
                cachedWidth, cachedHeight,
                terrainData.moistureScale, terrainData.moistureOctaves,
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

            // Generate rivers
            if (terrainData.riverCount > 0)
            {
                rivers = RiverGenerator.GenerateRivers(
                    heightMap, cachedWidth, cachedHeight,
                    terrainData.riverCount, terrainData.riverWidth,
                    terrainData.seaLevel, terrainData.seed);
                Debug.Log($"[TerrainGenerator] Generated {rivers.Count} rivers.");
            }
            else
            {
                rivers = new List<List<Vector2Int>>();
            }

            // Flatten starting area
            FlattenStartingArea();

            // Build grid cells from heightmap
            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float elevation = heightMap[x, y];
                    float moisture = moistureMap[x, y];
                    TerrainType type = DetermineTerrainType(elevation, moisture);
                    grid[x, y] = new TerrainCell(x, y, elevation, moisture, elevation)
                    {
                        terrainType = type
                    };
                }
            }

            Debug.Log($"[TerrainGenerator] Generated {cachedWidth}x{cachedHeight} terrain grid.");
        }

        private void FlattenStartingArea()
        {
            int cx = cachedWidth / 2;
            int cy = cachedHeight / 2;
            float r = terrainData.startingAreaRadius;
            float targetElev = terrainData.startingAreaElevation;

            for (int y = 0; y < cachedHeight; y++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist < r)
                    {
                        // Smooth lerp towards target elevation
                        float t = 1f - (dist / r);
                        t = t * t * (3f - 2f * t); // Smoothstep
                        heightMap[x, y] = Mathf.Lerp(heightMap[x, y], targetElev, t);
                        // Also reduce moisture so the area becomes Grass, not Forest
                        moistureMap[x, y] = Mathf.Lerp(moistureMap[x, y], 0.3f, t);
                    }
                }
            }

            Debug.Log($"[TerrainGenerator] Flattened starting area at ({cx},{cy}), radius={r}, target={targetElev}");
        }

        public void Regenerate(TerrainPreset preset, MapSize mapSize, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.mapSize = mapSize;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        // Keep old signature for compatibility
        public void Regenerate(TerrainPreset preset, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        // ─── Terrain Editing API ───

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

        public float GetHeight(int x, int y)
        {
            if (!InBounds(x, y)) return 0f;
            return heightMap[x, y];
        }

        public void FlattenTowards(int x, int y, float targetHeight, float lerp)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = Mathf.Lerp(heightMap[x, y], targetHeight, lerp);
            UpdateCell(x, y);
        }

        public void SmoothCell(int x, int y, float lerp)
        {
            if (!InBounds(x, y)) return;
            float avg = 0f;
            int count = 0;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    if (InBounds(x + dx, y + dy))
                    {
                        avg += heightMap[x + dx, y + dy];
                        count++;
                    }
                }
            }
            if (count > 0)
            {
                avg /= count;
                heightMap[x, y] = Mathf.Lerp(heightMap[x, y], avg, lerp);
                UpdateCell(x, y);
            }
        }

        public void FloodCell(int x, int y)
        {
            if (!InBounds(x, y)) return;
            heightMap[x, y] = terrainData.seaLevel - 0.05f;
            UpdateCell(x, y);
        }

        public void RecalculateAllTerrainTypes()
        {
            if (grid == null) return;
            for (int y = 0; y < cachedHeight; y++)
                for (int x = 0; x < cachedWidth; x++)
                    UpdateCell(x, y);
        }

        private void UpdateCell(int x, int y)
        {
            float elevation = heightMap[x, y];
            float moisture = moistureMap[x, y];
            TerrainType type = DetermineTerrainType(elevation, moisture);
            grid[x, y] = new TerrainCell(x, y, elevation, moisture, elevation)
            {
                terrainType = type
            };
        }

        // ─── Query API ───

        private bool InBounds(int x, int y) =>
            grid != null && x >= 0 && x < cachedWidth && y >= 0 && y < cachedHeight;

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
            if (elevation < terrainData.seaLevel)
                return TerrainType.DeepWater;
            if (elevation < terrainData.beachLevel)
                return TerrainType.ShallowWater;
            if (elevation < terrainData.beachLevel + 0.04f)
                return TerrainType.Sand;
            if (elevation > terrainData.snowLevel)
                return TerrainType.Snow;
            if (elevation > terrainData.mountainLevel)
                return TerrainType.Rock;

            if (moisture > terrainData.denseForestMoistureThreshold)
                return TerrainType.DenseForest;
            if (moisture > terrainData.forestMoistureThreshold)
                return TerrainType.Forest;

            return TerrainType.Grass;
        }

        public TerrainType GetTerrainType(int x, int y)
        {
            if (!InBounds(x, y)) return TerrainType.DeepWater;
            return grid[x, y].terrainType;
        }

        public TerrainCell GetCell(int x, int y)
        {
            if (!InBounds(x, y)) return default;
            return grid[x, y];
        }

        public bool IsBuildable(int x, int y, TerrainType[] allowedTypes)
        {
            TerrainType t = GetTerrainType(x, y);
            if (allowedTypes == null || allowedTypes.Length == 0) return true;
            foreach (var allowed in allowedTypes)
                if (t == allowed) return true;
            return false;
        }

        public bool IsWater(int x, int y)
        {
            TerrainType t = GetTerrainType(x, y);
            return t == TerrainType.DeepWater || t == TerrainType.ShallowWater;
        }
    }
}
