using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "TerrainData", menuName = "GridMap/Terrain Data")]
    public class TerrainDataSO : ScriptableObject
    {
        // ════════ 地图尺寸 ════════
        [Header("地图尺寸")]
        public MapSize mapSize = MapSize.Medium;
        public int customWidth = 256;
        public int customHeight = 256;

        // ════════ 地形配置 ════════
        [Header("地形配置")]
        public TerrainPreset terrainType = TerrainPreset.Valley;

        [Tooltip("高程值乘以此系数得到世界 Y 坐标")]
        public float heightScale = 18f;

        [Range(0, 1)]
        [Tooltip("平坦度：0=原始噪声起伏，1=几乎完全平坦")]
        public float flatness = 0.2f;

        [Range(0, 0.5f)]
        [Tooltip("山峦强度：0=无山，0.5=高山环绕")]
        public float mountainStrength = 0.25f;

        [Range(0, 1)]
        [Tooltip("地形平滑度：0=粗糙，1=光滑")]
        public float smoothness = 0.55f;

        [Range(0f, 1f)]
        [Tooltip("全局湿度。0=干燥(沙地/草原)，0.5=正常，1=湿润(雨林/密林)")]
        public float moisture = 0.5f;

        [Tooltip("是否生成边界山脉（仅山谷预设需要）")]
        public bool useBorderWall = true;

        [Range(0, 50)]
        [Tooltip("边界墙宽度（仅 useBorderWall=true 时生效）")]
        public int borderWidth = 14;

        public int effectiveBorderWidth => useBorderWall ? Mathf.Max(borderWidth, Mathf.RoundToInt(coreWidth * 0.1f)) : 0;

        // 噪声内部参数
        [HideInInspector] public float elevationScale = 28f;
        [HideInInspector] public int elevationOctaves = 3;
        [HideInInspector] public float elevationPersistence = 0.30f;
        [HideInInspector] public float elevationLacunarity = 2f;
        [HideInInspector] public bool useFalloff = false;
        [HideInInspector] public float falloffStrength = 2.5f;
        [HideInInspector] public float falloffStart = 0.35f;
        [HideInInspector] public float moistureScale = 28f;
        [HideInInspector] public int moistureOctaves = 3;
        [HideInInspector] public float moisturePersistence = 0.5f;
        [HideInInspector] public float moistureLacunarity = 2f;

        // 兼容旧代码
        public float flatnessBias { get => flatness; set => flatness = value; }
        public float mountainBias { get => mountainStrength; set => mountainStrength = value; }
        public float terrainSmoothness { get => smoothness; set => smoothness = value; }
        public float moistureBias { get => moisture; set => moisture = value; }

        // ════════ 水系统配置 ════════
        public enum WaterMode
        {
            陆地为主,
            水域为主,
        }

        [Header("水系统")]
        public WaterMode waterMode = WaterMode.陆地为主;

        [Tooltip("水域为主模式下的陆地占比")]
        [Range(0.05f, 0.8f)] public float landRatio = 0.3f;

        [Tooltip("水位基准。陆地为主：水面高度基准；水域为主：低于此值为水")]
        [Range(0.1f, 0.6f)] public float seaLevel = 0.18f;

        [Header("河流")]
        [Range(0, 8)] public int riverCount = 2;
        [Range(1, 5)] public int riverWidth = 1;
        public int effectiveRiverWidth => Mathf.Max(riverWidth, Mathf.RoundToInt(coreWidth / 64f));
        [Range(0.5f, 3f)] public float riverMinLength = 1.2f;
        [Range(0.3f, 0.8f)] public float riverMeander = 0.55f;

        [Header("湖泊")]
        public bool generateLakes = true;
        [Range(0, 20)] public int lakeCount = 6;
        [Range(0.02f, 0.12f)] public float lakeMinRadius = 0.03f;
        [Range(0.05f, 0.20f)] public float lakeMaxRadius = 0.08f;
        [Range(0.3f, 0.7f)] public float lakeIrregularity = 0.5f;

        // 兼容旧代码
        public int lakeMinSize => Mathf.RoundToInt(Mathf.PI * Mathf.Pow(lakeMinRadius * Mathf.Min(coreWidth, coreHeight), 2));
        public int lakeMaxSize => Mathf.RoundToInt(Mathf.PI * Mathf.Pow(lakeMaxRadius * Mathf.Min(coreWidth, coreHeight), 2));
        public int lakeMaxCount => lakeCount;
        public float riverMinLengthMultiplier => riverMinLength;
        public float riverMeanderStrength => riverMeander;

        // ════════ 起始区域 ════════
        [Header("起始区域")]
        [Range(3, 100)] public float startingAreaRadius = 10f;
        [Tooltip("水域为主模式下起始区域半径倍率（x地图尺寸）")]
        [Range(0.1f, 0.5f)] public float waterStartAreaRatio = 0.30f;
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
            terrainType = preset;
            switch (preset)
            {
                case TerrainPreset.Valley:
                    // 四周山峦环绕，中间平坦谷底 — 唯一有边界山脉的预设
                    heightScale = 18f; flatness = 0.2f; mountainStrength = 0.25f; smoothness = 0.55f;
                    moisture = 0.5f; seaLevel = 0.18f;
                    useBorderWall = true; borderWidth = 14;
                    waterMode = WaterMode.陆地为主;
                    riverCount = 2; riverWidth = 1; riverMinLength = 1.2f; riverMeander = 0.55f;
                    generateLakes = true; lakeCount = 6; lakeMinRadius = 0.03f; lakeMaxRadius = 0.08f; lakeIrregularity = 0.5f;
                    break;
                case TerrainPreset.Plains:
                    heightScale = 4f; flatness = 0.95f; mountainStrength = 0f; smoothness = 0.9f;
                    moisture = 0.4f; seaLevel = 0.20f;
                    useBorderWall = false;
                    waterMode = WaterMode.陆地为主;
                    riverCount = 1; riverWidth = 1; riverMinLength = 1.0f; riverMeander = 0.45f;
                    generateLakes = true; lakeCount = 4; lakeMinRadius = 0.02f; lakeMaxRadius = 0.06f; lakeIrregularity = 0.4f;
                    break;
                case TerrainPreset.WaterWorld:
                    // 水域为主：大部分是水，起始区域大（30%地图）方便发展
                    heightScale = 18f; flatness = 0.3f; mountainStrength = 0.1f; smoothness = 0.3f;
                    moisture = 0.6f; seaLevel = 0.30f;
                    useBorderWall = false;
                    waterMode = WaterMode.水域为主; landRatio = 0.2f;
                    waterStartAreaRatio = 0.30f;
                    startingAreaRadius = Mathf.RoundToInt(coreWidth * Mathf.Sqrt(waterStartAreaRatio / Mathf.PI));
                    riverCount = 0; riverWidth = 1; riverMinLength = 1f; riverMeander = 0.5f;
                    generateLakes = false; lakeCount = 0; lakeMinRadius = 0.04f; lakeMaxRadius = 0.12f; lakeIrregularity = 0.6f;
                    break;
                case TerrainPreset.Islands:
                    heightScale = 18f; flatness = 0.2f; mountainStrength = 0.15f; smoothness = 0.3f;
                    moisture = 0.5f; seaLevel = 0.30f;
                    useBorderWall = false;
                    waterMode = WaterMode.水域为主; landRatio = 0.35f;
                    waterStartAreaRatio = 0.25f;
                    startingAreaRadius = Mathf.RoundToInt(coreWidth * Mathf.Sqrt(waterStartAreaRatio / Mathf.PI));
                    riverCount = 0; riverWidth = 1; riverMinLength = 1f; riverMeander = 0.5f;
                    generateLakes = false; lakeCount = 0; lakeMinRadius = 0.03f; lakeMaxRadius = 0.08f; lakeIrregularity = 0.5f;
                    break;
                case TerrainPreset.Mountains:
                    heightScale = 22f; flatness = 0f; mountainStrength = 0.2f; smoothness = 0.2f;
                    moisture = 0.3f; seaLevel = 0.16f;
                    useBorderWall = false;
                    waterMode = WaterMode.陆地为主;
                    riverCount = 3; riverWidth = 1; riverMinLength = 1.5f; riverMeander = 0.6f;
                    generateLakes = true; lakeCount = 4; lakeMinRadius = 0.02f; lakeMaxRadius = 0.06f; lakeIrregularity = 0.7f;
                    break;
                case TerrainPreset.Continental:
                    heightScale = 18f; flatness = 0.1f; mountainStrength = 0.05f; smoothness = 0.35f;
                    moisture = 0.5f; seaLevel = 0.22f;
                    useBorderWall = false;
                    waterMode = WaterMode.陆地为主;
                    riverCount = 2; riverWidth = 1; riverMinLength = 1.2f; riverMeander = 0.5f;
                    generateLakes = true; lakeCount = 6; lakeMinRadius = 0.03f; lakeMaxRadius = 0.08f; lakeIrregularity = 0.5f;
                    break;
            }
        }
    }
}
