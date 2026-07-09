using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "TerrainData", menuName = "GridMap/Terrain Data")]
    public class TerrainDataSO : ScriptableObject
    {
        [Header("地图尺寸")]
        public MapSize mapSize = MapSize.Medium;
        public int customWidth = 256;
        public int customHeight = 256;

        [Header("世界高度")]
        [Tooltip("高程值乘以此系数得到世界 Y 坐标。平原用低值，山区用高值")]
        public float heightScale = 18f;

        [Header("边界墙")]
        [Tooltip("地图外围环境墙最小宽度。实际宽度 = Max(此值, coreWidth * 0.1)")]
        [Range(0, 50)] public int borderWidth = 14;

        /// <summary>实际边界墙宽度（按地图尺寸缩放）</summary>
        public int effectiveBorderWidth => Mathf.Max(borderWidth, Mathf.RoundToInt(coreWidth * 0.1f));

        /// <summary>实际河道宽度（按地图尺寸缩放）</summary>
        public int effectiveRiverWidth => Mathf.Max(riverWidth, Mathf.RoundToInt(coreWidth / 64f));

        [Header("噪声参数")]
        public float elevationScale = 35f;
        [Range(1, 8)] public int elevationOctaves = 5;
        [Range(0, 1)] public float elevationPersistence = 0.45f;
        [Range(1, 4)] public float elevationLacunarity = 2f;
        [Range(0, 1)] public float terrainSmoothness = 0.4f;

        [Header("湿度噪声")]
        public float moistureScale = 28f;
        [Range(1, 8)] public int moistureOctaves = 3;
        [Range(0, 1)] public float moisturePersistence = 0.5f;
        [Range(1, 4)] public float moistureLacunarity = 2f;
        [Range(0f, 1f)]
        [Tooltip("全局湿度偏移。0=干燥(沙漠/草原)，0.5=正常，1=湿润(雨林/沼泽)")]
        public float moistureBias = 0.5f;

        [Header("分布倾向")]
        [Range(-0.3f, 0.3f)] public float waterBias = 0f;
        [Range(-0.3f, 0.3f)] public float mountainBias = 0f;
        [Range(0, 1f)] public float flatnessBias = 0f;

        [Header("种子")]
        [Tooltip("字符串种子，留空则使用数字 seed。输入如 MyWorld、Adventure2024 等")]
        public string seedString = "";
        public int seed = 1337;

        [Header("衰减")]
        public bool useFalloff = true;
        public float falloffStrength = 2.5f;
        public float falloffStart = 0.35f;

        // 用于河流生成的水位阈值
        public float seaLevel = 0.22f;

        [Header("河流")]
        [Range(0, 8)] public int riverCount = 2;
        [Range(1, 3)] public int riverWidth = 1;
        [Range(0.5f, 3f)]
        [Tooltip("河流路径最小长度倍率。1.0=地图边长，0.5=半边长，2.0=两倍边长。蜿蜒越大河流越长")]
        public float riverMinLengthMultiplier = 1f;
        [Range(0.3f, 0.8f)]
        [Tooltip("河道蜿蜒强度（占地图短边比例）。越大越弯曲")]
        public float riverMeanderStrength = 0.5f;

        [Header("湖泊")]
        [Tooltip("是否生成天然湖泊（洼地集水形成的湖泊）")]
        public bool generateLakes = true;
        [Tooltip("湖泊最小面积（格数），小于此值的洼地不会形成湖泊")]
        [Range(5, 500)] public int lakeMinSize = 30;
        [Tooltip("湖泊最大面积（格数），超过则缩小")]
        [Range(50, 10000)] public int lakeMaxSize = 800;
        [Tooltip("湖泊数量上限")]
        [Range(0, 20)] public int lakeMaxCount = 6;

        [Header("起始区域")]
        [Range(3, 30)] public float startingAreaRadius = 10f;
        public float startingAreaElevation = 0.5f;

        [Header("资源")]
        [Range(0f, 1f)] public float resourceDensity = 0.4f;

        public int mapWidth => GetMapWidth();
        public int mapHeight => GetMapHeight();

        /// <summary>核心区域宽度（不含边界墙）</summary>
        public int coreWidth => GetMapWidth();
        /// <summary>核心区域高度（不含边界墙）</summary>
        public int coreHeight => GetMapHeight();

        /// <summary>实际生成宽度（含边界墙）</summary>
        public int totalWidth => coreWidth + effectiveBorderWidth * 2;
        /// <summary>实际生成高度（含边界墙）</summary>
        public int totalHeight => coreHeight + effectiveBorderWidth * 2;

        /// <summary>有效种子：如果 seedString 非空则用字符串哈希，否则用数字 seed</summary>
        public int effectiveSeed =>
            string.IsNullOrEmpty(seedString) ? seed : seedString.GetHashCode();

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
                    // 四周山峦环绕，中间平坦谷底 — 低 flatness 让边缘保留山势，HeightMapService 做中心平坦+边缘提升
                    heightScale = 18f; elevationScale = 28f; elevationOctaves = 3; elevationPersistence = 0.30f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.55f; seaLevel = 0.18f; useFalloff = false; riverCount = 2;
                    riverMinLengthMultiplier = 1.2f; riverMeanderStrength = 0.55f;
                    waterBias = 0f; mountainBias = 0.25f; flatnessBias = 0.2f; break;
                case TerrainPreset.Plains:
                    // 几乎全平，只有极小起伏 — 超低 heightScale + 超高 flatness
                    heightScale = 4f; elevationScale = 12f; elevationOctaves = 2; elevationPersistence = 0.12f; elevationLacunarity = 1.5f;
                    terrainSmoothness = 0.9f; seaLevel = 0.20f; useFalloff = false; riverCount = 1;
                    riverMinLengthMultiplier = 1.0f; riverMeanderStrength = 0.45f;
                    waterBias = -0.02f; mountainBias = -0.05f; flatnessBias = 0.95f; break;
                case TerrainPreset.WaterWorld:
                    heightScale = 18f; elevationScale = 30f; elevationOctaves = 4; elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f; seaLevel = 0.42f; useFalloff = true; falloffStrength = 2.5f; falloffStart = 0.28f; riverCount = 0;
                    riverMinLengthMultiplier = 1f; riverMeanderStrength = 0.5f;
                    waterBias = 0.2f; mountainBias = -0.1f; flatnessBias = 0f; break;
                case TerrainPreset.Islands:
                    heightScale = 18f; elevationScale = 28f; elevationOctaves = 4; elevationPersistence = 0.40f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f; seaLevel = 0.35f; useFalloff = true; falloffStrength = 2.2f; falloffStart = 0.26f; riverCount = 0;
                    riverMinLengthMultiplier = 1f; riverMeanderStrength = 0.5f;
                    waterBias = 0.1f; mountainBias = 0f; flatnessBias = 0f; break;
                case TerrainPreset.Mountains:
                    heightScale = 22f; elevationScale = 25f; elevationOctaves = 5; elevationPersistence = 0.45f; elevationLacunarity = 2.2f;
                    terrainSmoothness = 0.2f; seaLevel = 0.16f; useFalloff = false; riverCount = 3;
                    riverMinLengthMultiplier = 1.5f; riverMeanderStrength = 0.6f;
                    waterBias = -0.1f; mountainBias = 0.2f; flatnessBias = 0f; break;
                case TerrainPreset.Continental:
                    heightScale = 18f; elevationScale = 40f; elevationOctaves = 5; elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.35f; seaLevel = 0.22f; useFalloff = true; falloffStrength = 3.5f; falloffStart = 0.40f; riverCount = 2;
                    riverMinLengthMultiplier = 1.2f; riverMeanderStrength = 0.5f;
                    waterBias = 0f; mountainBias = 0.05f; flatnessBias = 0.1f; break;
            }
        }
    }
}
