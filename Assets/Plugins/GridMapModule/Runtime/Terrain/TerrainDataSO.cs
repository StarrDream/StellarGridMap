using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "TerrainData", menuName = "GridMap/Terrain Data")]
    public class TerrainDataSO : ScriptableObject
    {
        // ════════ 地形噪声配置 ════════
        [Header("地图尺寸")]
        public MapSize mapSize = MapSize.Medium;
        public int customWidth = 256;
        public int customHeight = 256;

        [Header("地形高度")]
        [Tooltip("高程值乘以此系数得到世界 Y 坐标")]
        public float heightScale = 18f;
        public float elevationScale = 35f;
        [Range(1, 8)] public int elevationOctaves = 5;
        [Range(0, 1)] public float elevationPersistence = 0.45f;
        [Range(1, 4)] public float elevationLacunarity = 2f;
        [Range(0, 1)] public float terrainSmoothness = 0.4f;
        [Range(0, 1)] public float flatnessBias = 0f;
        [Range(0, 0.5f)] public float mountainBias = 0f;
        public bool useFalloff = true;
        public float falloffStrength = 2.5f;
        public float falloffStart = 0.35f;

        [Header("湿度")]
        public float moistureScale = 28f;
        [Range(1, 8)] public int moistureOctaves = 3;
        [Range(0, 1)] public float moisturePersistence = 0.5f;
        [Range(1, 4)] public float moistureLacunarity = 2f;
        [Range(0f, 1f)]
        [Tooltip("全局湿度。0=干燥(沙地/草原)，0.5=正常，1=湿润(雨林/密林)")]
        public float moistureBias = 0.5f;

        [Header("边界墙")]
        [Range(0, 50)] public int borderWidth = 14;
        public int effectiveBorderWidth => Mathf.Max(borderWidth, Mathf.RoundToInt(coreWidth * 0.1f));

        // ════════ 水系统配置 ════════
        [Header("水系统")]
        [Tooltip("水位阈值（归一化高度）。地形低于此值不代表是水，仅用于水面高度和河流/湖泊雕刻基准")]
        public float seaLevel = 0.22f;

        [Header("河流")]
        [Range(0, 8)] public int riverCount = 2;
        [Range(1, 3)] public int riverWidth = 1;
        public int effectiveRiverWidth => Mathf.Max(riverWidth, Mathf.RoundToInt(coreWidth / 64f));
        [Range(0.5f, 3f)] public float riverMinLengthMultiplier = 1f;
        [Range(0.3f, 0.8f)] public float riverMeanderStrength = 0.5f;

        [Header("湖泊")]
        public bool generateLakes = true;
        [Range(5, 500)] public int lakeMinSize = 30;
        [Range(50, 10000)] public int lakeMaxSize = 800;
        [Range(0, 20)] public int lakeMaxCount = 6;

        // ════════ 起始区域 ════════
        [Header("起始区域")]
        [Range(3, 30)] public float startingAreaRadius = 10f;
        public float startingAreaElevation = 0.5f;

        // ════════ 种子 ════════
        [Header("种子")]
        public string seedString = "";
        public int seed = 1337;
        public int effectiveSeed => string.IsNullOrEmpty(seedString) ? seed : seedString.GetHashCode();

        // ════════ 资源 ════════
        [Header("资源")]
        [Range(0f, 1f)] public float resourceDensity = 0.4f;

        // ════════ 计算属性 ════════
        public int mapWidth => GetMapWidth();
        public int mapHeight => GetMapHeight();
        public int coreWidth => GetMapWidth();
        public int coreHeight => GetMapHeight();
        public int totalWidth => coreWidth + effectiveBorderWidth * 2;
        public int totalHeight => coreHeight + effectiveBorderWidth * 2;

        public int GetMapWidth() => mapSize switch
        {
            MapSize.Tiny => 64, MapSize.Small => 128, MapSize.Medium => 256,
            MapSize.Large => 512, MapSize.Huge => 1024, MapSize.Giant => 2048,
            MapSize.Colossal => 4096, MapSize.Mega => 8192, MapSize.Custom => customWidth,
            _ => 256
        };
        public int GetMapHeight() => mapSize == MapSize.Custom ? customHeight : GetMapWidth();

        public void ApplyPreset(TerrainPreset preset)
        {
            switch (preset)
            {
                case TerrainPreset.Valley:
                    heightScale = 18f; elevationScale = 28f; elevationOctaves = 3; elevationPersistence = 0.30f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.55f; flatnessBias = 0.2f; mountainBias = 0.25f;
                    useFalloff = false; seaLevel = 0.18f;
                    riverCount = 2; riverMinLengthMultiplier = 1.2f; riverMeanderStrength = 0.55f;
                    moistureBias = 0.5f; break;
                case TerrainPreset.Plains:
                    heightScale = 4f; elevationScale = 12f; elevationOctaves = 2; elevationPersistence = 0.12f; elevationLacunarity = 1.5f;
                    terrainSmoothness = 0.9f; flatnessBias = 0.95f; mountainBias = 0f;
                    useFalloff = false; seaLevel = 0.20f;
                    riverCount = 1; riverMinLengthMultiplier = 1.0f; riverMeanderStrength = 0.45f;
                    moistureBias = 0.4f; break;
                case TerrainPreset.WaterWorld:
                    heightScale = 18f; elevationScale = 30f; elevationOctaves = 4; elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f; flatnessBias = 0f; mountainBias = 0f;
                    useFalloff = true; falloffStrength = 2.5f; falloffStart = 0.28f; seaLevel = 0.42f;
                    riverCount = 0; riverMinLengthMultiplier = 1f; riverMeanderStrength = 0.5f;
                    moistureBias = 0.6f; break;
                case TerrainPreset.Islands:
                    heightScale = 18f; elevationScale = 28f; elevationOctaves = 4; elevationPersistence = 0.40f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f; flatnessBias = 0f; mountainBias = 0f;
                    useFalloff = true; falloffStrength = 2.2f; falloffStart = 0.26f; seaLevel = 0.35f;
                    riverCount = 0; riverMinLengthMultiplier = 1f; riverMeanderStrength = 0.5f;
                    moistureBias = 0.5f; break;
                case TerrainPreset.Mountains:
                    heightScale = 22f; elevationScale = 25f; elevationOctaves = 5; elevationPersistence = 0.45f; elevationLacunarity = 2.2f;
                    terrainSmoothness = 0.2f; flatnessBias = 0f; mountainBias = 0.2f;
                    useFalloff = false; seaLevel = 0.16f;
                    riverCount = 3; riverMinLengthMultiplier = 1.5f; riverMeanderStrength = 0.6f;
                    moistureBias = 0.3f; break;
                case TerrainPreset.Continental:
                    heightScale = 18f; elevationScale = 40f; elevationOctaves = 5; elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.35f; flatnessBias = 0.1f; mountainBias = 0.05f;
                    useFalloff = true; falloffStrength = 3.5f; falloffStart = 0.40f; seaLevel = 0.22f;
                    riverCount = 2; riverMinLengthMultiplier = 1.2f; riverMeanderStrength = 0.5f;
                    moistureBias = 0.5f; break;
            }
        }
    }
}
