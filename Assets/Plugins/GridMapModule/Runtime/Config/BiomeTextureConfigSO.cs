using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Module.Config
{
    /// <summary>
    /// 地貌贴图配置。每种地貌的颜色、噪声参数、斑点均可自定义。
    /// 驱动 TerrainTextureGenerator 生成程序化贴图。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeTextureConfig", menuName = "GridMap/地貌贴图配置")]
    public class BiomeTextureConfigSO : ScriptableObject
    {
        [System.Serializable]
        public class BiomeEntry
        {
            public TerrainType type;
            public string displayName;
            [Tooltip("拖入自定义贴图后将使用此贴图替代程序化生成")]
            public Texture2D customTexture;
            public Color baseColor;
            public Color variationColor;
            [Range(0.01f, 0.2f)] public float noiseScale;
            [Range(0f, 1f)] public float variationStrength;
            [Range(0, 30)] public int spotCount;
            public Color spotColor;
        }

        [Header("贴图参数")]
        public int textureTileSize = 256;
        [Range(2, 16)] public int pixelsPerCell = 8;

        [Header("地貌定义")]
        public BiomeEntry[] biomes = new BiomeEntry[8];

        public BiomeEntry GetEntry(TerrainType type)
        {
            foreach (var b in biomes)
                if (b.type == type) return b;
            return null;
        }

        public static BiomeTextureConfigSO CreateDefault()
        {
            var config = CreateInstance<BiomeTextureConfigSO>();
            config.biomes = new BiomeEntry[]
            {
                new BiomeEntry { type = TerrainType.DeepWater, displayName = "深水",
                    baseColor = new Color(0.04f, 0.10f, 0.28f), variationColor = new Color(0.08f, 0.18f, 0.42f),
                    noiseScale = 0.02f, variationStrength = 0.35f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.ShallowWater, displayName = "浅水",
                    baseColor = new Color(0.12f, 0.28f, 0.50f), variationColor = new Color(0.22f, 0.42f, 0.68f),
                    noiseScale = 0.02f, variationStrength = 0.35f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.Sand, displayName = "沙地",
                    baseColor = new Color(0.68f, 0.60f, 0.38f), variationColor = new Color(0.88f, 0.80f, 0.55f),
                    noiseScale = 0.06f, variationStrength = 0.30f, spotCount = 0, spotColor = Color.clear },
                new BiomeEntry { type = TerrainType.Grass, displayName = "草地",
                    baseColor = new Color(0.22f, 0.42f, 0.12f), variationColor = new Color(0.42f, 0.62f, 0.24f),
                    noiseScale = 0.05f, variationStrength = 0.45f, spotCount = 15, spotColor = new Color(0.38f, 0.30f, 0.18f) },
                new BiomeEntry { type = TerrainType.Forest, displayName = "森林",
                    baseColor = new Color(0.14f, 0.32f, 0.10f), variationColor = new Color(0.22f, 0.42f, 0.16f),
                    noiseScale = 0.04f, variationStrength = 0.40f, spotCount = 20, spotColor = new Color(0.15f, 0.30f, 0.12f) },
                new BiomeEntry { type = TerrainType.DenseForest, displayName = "密林",
                    baseColor = new Color(0.08f, 0.20f, 0.06f), variationColor = new Color(0.14f, 0.30f, 0.10f),
                    noiseScale = 0.03f, variationStrength = 0.50f, spotCount = 25, spotColor = new Color(0.08f, 0.20f, 0.08f) },
                new BiomeEntry { type = TerrainType.Rock, displayName = "岩石",
                    baseColor = new Color(0.32f, 0.28f, 0.22f), variationColor = new Color(0.58f, 0.54f, 0.48f),
                    noiseScale = 0.04f, variationStrength = 0.50f, spotCount = 10, spotColor = new Color(0.28f, 0.24f, 0.20f) },
                new BiomeEntry { type = TerrainType.Snow, displayName = "雪地",
                    baseColor = new Color(0.86f, 0.88f, 0.92f), variationColor = new Color(0.98f, 0.99f, 1.0f),
                    noiseScale = 0.03f, variationStrength = 0.25f, spotCount = 0, spotColor = Color.clear },
            };
            return config;
        }
    }
}
