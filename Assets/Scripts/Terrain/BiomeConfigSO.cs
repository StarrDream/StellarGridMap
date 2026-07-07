using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Modular biome definition. Each entry configures a single biome's
    /// color, texture noise parameters, and elevation/moisture thresholds.
    /// Drop a BiomeConfigSO asset into TerrainDataSO to drive the entire system.
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeConfig", menuName = "GridMap/Biome Config")]
    public class BiomeConfigSO : ScriptableObject
    {
        [System.Serializable]
        public struct BiomeEntry
        {
            public TerrainType type;
            public string displayName;
            public Color baseColor;
            public Color variationColor;
            [Range(0.01f, 0.2f)]
            public float noiseScale;
            [Range(0f, 1f)]
            public float variationStrength;
            public int spotCount;
            public Color spotColor;
        }

        [Header("Biome Definitions")]
        public BiomeEntry[] biomes = new BiomeEntry[8];

        [Header("Texture Settings")]
        public int textureTileSize = 128;
        public int pixelsPerCell = 8;

        [Header("Terrain Thresholds")]
        [Range(0, 1)] public float seaLevel = 0.22f;
        [Range(0, 1)] public float beachLevel = 0.27f;
        [Range(0, 1)] public float mountainLevel = 0.78f;
        [Range(0, 1)] public float snowLevel = 0.90f;

        [Header("Forest Thresholds")]
        [Range(0, 1)] public float forestMoistureThreshold = 0.45f;
        [Range(0, 1)] public float denseForestMoistureThreshold = 0.65f;

        public BiomeEntry GetEntry(TerrainType type)
        {
            foreach (var b in biomes)
                if (b.type == type) return b;
            return default;
        }

        public Color GetColor(TerrainType type)
        {
            foreach (var b in biomes)
                if (b.type == type) return b.baseColor;
            return Color.white;
        }

        public void InitializeDefaults()
        {
            biomes = new BiomeEntry[]
            {
                new BiomeEntry { type = TerrainType.DeepWater, displayName = "Deep Water",
                    baseColor = new Color(0.06f, 0.14f, 0.35f), variationColor = new Color(0.10f, 0.22f, 0.48f),
                    noiseScale = 0.04f, variationStrength = 0.35f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.ShallowWater, displayName = "Shallow Water",
                    baseColor = new Color(0.16f, 0.34f, 0.58f), variationColor = new Color(0.24f, 0.44f, 0.70f),
                    noiseScale = 0.04f, variationStrength = 0.35f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.Sand, displayName = "Sand",
                    baseColor = new Color(0.78f, 0.72f, 0.50f), variationColor = new Color(0.88f, 0.82f, 0.60f),
                    noiseScale = 0.10f, variationStrength = 0.30f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.Grass, displayName = "Grass",
                    baseColor = new Color(0.32f, 0.55f, 0.20f), variationColor = new Color(0.45f, 0.68f, 0.30f),
                    noiseScale = 0.08f, variationStrength = 0.45f, spotCount = 15, spotColor = new Color(0.28f, 0.38f, 0.15f) },
                new BiomeEntry { type = TerrainType.Forest, displayName = "Forest",
                    baseColor = new Color(0.20f, 0.40f, 0.16f), variationColor = new Color(0.28f, 0.48f, 0.20f),
                    noiseScale = 0.06f, variationStrength = 0.40f, spotCount = 20, spotColor = new Color(0.15f, 0.30f, 0.12f) },
                new BiomeEntry { type = TerrainType.DenseForest, displayName = "Dense Forest",
                    baseColor = new Color(0.12f, 0.28f, 0.10f), variationColor = new Color(0.18f, 0.38f, 0.14f),
                    noiseScale = 0.05f, variationStrength = 0.50f, spotCount = 25, spotColor = new Color(0.08f, 0.20f, 0.08f) },
                new BiomeEntry { type = TerrainType.Rock, displayName = "Rock",
                    baseColor = new Color(0.40f, 0.36f, 0.30f), variationColor = new Color(0.52f, 0.48f, 0.42f),
                    noiseScale = 0.07f, variationStrength = 0.50f, spotCount = 10, spotColor = new Color(0.28f, 0.24f, 0.20f) },
                new BiomeEntry { type = TerrainType.Snow, displayName = "Snow",
                    baseColor = new Color(0.88f, 0.90f, 0.94f), variationColor = new Color(0.98f, 0.99f, 1.0f),
                    noiseScale = 0.05f, variationStrength = 0.25f, spotCount = 0, spotColor = Color.clear },
            };
        }

        void Reset()
        {
            InitializeDefaults();
        }
    }
}
