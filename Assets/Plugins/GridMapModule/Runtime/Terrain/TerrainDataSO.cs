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

        [Header("噪声参数")]
        public float elevationScale = 35f;
        [Range(1, 8)] public int elevationOctaves = 5;
        [Range(0, 1)] public float elevationPersistence = 0.45f;
        [Range(1, 4)] public float elevationLacunarity = 2f;
        [Range(0, 1)] public float terrainSmoothness = 0.4f; // 0=原始噪声 1=完全平滑

        [Header("湿度噪声")]
        public float moistureScale = 28f;
        [Range(1, 8)] public int moistureOctaves = 3;
        [Range(0, 1)] public float moisturePersistence = 0.5f;
        [Range(1, 4)] public float moistureLacunarity = 2f;

        [Header("地貌阈值")]
        [Range(0, 1)] public float seaLevel = 0.22f;
        [Range(0, 1)] public float beachLevel = 0.27f;
        [Range(0, 1)] public float mountainLevel = 0.78f;
        [Range(0, 1)] public float snowLevel = 0.90f;

        [Header("森林")]
        [Range(0, 1)] public float forestMoistureThreshold = 0.45f;
        [Range(0, 1)] public float denseForestMoistureThreshold = 0.65f;

        [Header("分布倾向")]
        [Range(-0.3f, 0.3f)] public float waterBias = 0f;     // 正值=更多水域
        [Range(-0.3f, 0.3f)] public float mountainBias = 0f;   // 正值=更多山脉
        [Range(0, 1f)] public float flatnessBias = 0f;          // 正值=更平坦

        [Header("种子")]
        public int seed = 1337;

        [Header("衰减")]
        public bool useFalloff = true;
        public float falloffStrength = 2.5f;
        public float falloffStart = 0.35f;

        [Header("河流")]
        [Range(0, 8)] public int riverCount = 2;
        [Range(1, 3)] public int riverWidth = 1;

        [Header("起始区域")]
        [Range(3, 30)] public float startingAreaRadius = 10f;
        public float startingAreaElevation = 0.5f;

        [Header("资源")]
        [Range(0f, 1f)] public float resourceDensity = 0.4f;

        [Header("寻路成本 (0=最佳 255=不可通行)")]
        public int pathCostDeepWater = 255;
        public int pathCostShallowWater = 200;
        public int pathCostSand = 120;
        public int pathCostGrass = 50;
        public int pathCostForest = 80;
        public int pathCostDenseForest = 120;
        public int pathCostRock = 150;
        public int pathCostSnow = 180;

        public int mapWidth => GetMapWidth();
        public int mapHeight => GetMapHeight();

        public int GetMapWidth()
        {
            return mapSize switch
            {
                MapSize.Tiny => 64,
                MapSize.Small => 128,
                MapSize.Medium => 256,
                MapSize.Large => 512,
                MapSize.Huge => 1024,
                MapSize.Giant => 2048,
                MapSize.Colossal => 4096,
                MapSize.Mega => 8192,
                MapSize.Custom => customWidth,
                _ => 256
            };
        }

        public int GetMapHeight()
        {
            return mapSize == MapSize.Custom ? customHeight : GetMapWidth();
        }

        public void ApplyPreset(TerrainPreset preset)
        {
            switch (preset)
            {
                case TerrainPreset.Valley:
                    elevationScale = 35f; elevationOctaves = 4;
                    elevationPersistence = 0.40f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.4f;
                    seaLevel = 0.20f; beachLevel = 0.25f;
                    mountainLevel = 0.80f; snowLevel = 0.92f;
                    useFalloff = false; riverCount = 2;
                    waterBias = 0f; mountainBias = 0f; flatnessBias = 0.1f;
                    break;
                case TerrainPreset.Plains:
                    elevationScale = 55f; elevationOctaves = 3;
                    elevationPersistence = 0.30f; elevationLacunarity = 1.8f;
                    terrainSmoothness = 0.6f;
                    seaLevel = 0.12f; beachLevel = 0.16f;
                    mountainLevel = 0.88f; snowLevel = 0.95f;
                    useFalloff = false; riverCount = 1;
                    waterBias = -0.1f; mountainBias = -0.1f; flatnessBias = 0.3f;
                    break;
                case TerrainPreset.WaterWorld:
                    elevationScale = 30f; elevationOctaves = 4;
                    elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f;
                    seaLevel = 0.42f; beachLevel = 0.46f;
                    mountainLevel = 0.82f; snowLevel = 0.92f;
                    useFalloff = true; falloffStrength = 2.5f; falloffStart = 0.28f;
                    riverCount = 0;
                    waterBias = 0.2f; mountainBias = -0.1f; flatnessBias = 0f;
                    break;
                case TerrainPreset.Islands:
                    elevationScale = 28f; elevationOctaves = 4;
                    elevationPersistence = 0.40f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.3f;
                    seaLevel = 0.35f; beachLevel = 0.39f;
                    mountainLevel = 0.82f; snowLevel = 0.92f;
                    useFalloff = true; falloffStrength = 2.2f; falloffStart = 0.26f;
                    riverCount = 0;
                    waterBias = 0.1f; mountainBias = 0f; flatnessBias = 0f;
                    break;
                case TerrainPreset.Mountains:
                    elevationScale = 25f; elevationOctaves = 5;
                    elevationPersistence = 0.45f; elevationLacunarity = 2.2f;
                    terrainSmoothness = 0.2f;
                    seaLevel = 0.16f; beachLevel = 0.21f;
                    mountainLevel = 0.60f; snowLevel = 0.78f;
                    useFalloff = false; riverCount = 3;
                    waterBias = -0.1f; mountainBias = 0.2f; flatnessBias = 0f;
                    break;
                case TerrainPreset.Continental:
                    elevationScale = 40f; elevationOctaves = 5;
                    elevationPersistence = 0.42f; elevationLacunarity = 2f;
                    terrainSmoothness = 0.35f;
                    seaLevel = 0.22f; beachLevel = 0.27f;
                    mountainLevel = 0.75f; snowLevel = 0.88f;
                    useFalloff = true; falloffStrength = 3.5f; falloffStart = 0.40f;
                    riverCount = 2;
                    waterBias = 0f; mountainBias = 0.05f; flatnessBias = 0.1f;
                    break;
            }
        }
    }
}
