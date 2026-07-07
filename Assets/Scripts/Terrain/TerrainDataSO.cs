using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "TerrainData", menuName = "GridMap/Terrain Data")]
    public class TerrainDataSO : ScriptableObject
    {
        [Header("Map Size")]
        public MapSize mapSize = MapSize.Medium;

        [Header("Elevation Noise")]
        public float elevationScale = 25f;
        [Range(1, 8)]
        public int elevationOctaves = 5;
        [Range(0, 1)]
        public float elevationPersistence = 0.5f;
        [Range(1, 4)]
        public float elevationLacunarity = 2f;

        [Header("Moisture Noise")]
        public float moistureScale = 20f;
        [Range(1, 8)]
        public int moistureOctaves = 3;
        [Range(0, 1)]
        public float moisturePersistence = 0.5f;
        [Range(1, 4)]
        public float moistureLacunarity = 2f;

        [Header("Terrain Thresholds")]
        [Range(0, 1)] public float seaLevel = 0.30f;
        [Range(0, 1)] public float beachLevel = 0.38f;
        [Range(0, 1)] public float mountainLevel = 0.70f;
        [Range(0, 1)] public float snowLevel = 0.85f;

        [Header("Forest")]
        [Range(0, 1)] public float forestMoistureThreshold = 0.45f;
        [Range(0, 1)] public float denseForestMoistureThreshold = 0.65f;

        [Header("Seed")]
        public int seed = 1337;

        [Header("Falloff (Island Mode)")]
        public bool useFalloff = true;
        public float falloffStrength = 2.5f;
        public float falloffStart = 0.35f;

        [Header("Rivers")]
        [Range(0, 5)]
        public int riverCount = 2;
        [Range(1, 3)]
        public int riverWidth = 1;

        [Header("Starting Area")]
        [Range(3, 20)]
        public float startingAreaRadius = 8f;
        public float startingAreaElevation = 0.5f;

        [Header("Resources")]
        [Range(0f, 1f)]
        public float resourceDensity = 0.4f;

        // Runtime-only: actual dimensions (derived from MapSize)
        public int mapWidth => GetMapWidth();
        public int mapHeight => GetMapHeight();

        public int GetMapWidth()
        {
            return mapSize switch
            {
                MapSize.Small => 60,
                MapSize.Medium => 100,
                MapSize.Large => 140,
                MapSize.Huge => 180,
                _ => 100
            };
        }

        public int GetMapHeight()
        {
            return GetMapWidth(); // Square maps for now
        }

        public void ApplyPreset(TerrainPreset preset)
        {
            switch (preset)
            {
                case TerrainPreset.Valley:
                    // Rolling hills with a broad central valley — lots of buildable land
                    elevationScale = 28f;
                    elevationOctaves = 4;
                    elevationPersistence = 0.42f;
                    elevationLacunarity = 2f;
                    seaLevel = 0.22f;
                    beachLevel = 0.27f;
                    mountainLevel = 0.78f;
                    snowLevel = 0.90f;
                    useFalloff = false;
                    riverCount = 2;
                    break;

                case TerrainPreset.Plains:
                    // Vast flat buildable area, minimal water
                    elevationScale = 50f;
                    elevationOctaves = 3;
                    elevationPersistence = 0.30f;
                    elevationLacunarity = 1.6f;
                    seaLevel = 0.12f;
                    beachLevel = 0.16f;
                    mountainLevel = 0.88f;
                    snowLevel = 0.95f;
                    useFalloff = false;
                    riverCount = 1;
                    break;

                case TerrainPreset.WaterWorld:
                    // Archipelago with moderate buildable islands
                    elevationScale = 26f;
                    elevationOctaves = 4;
                    elevationPersistence = 0.45f;
                    elevationLacunarity = 2f;
                    seaLevel = 0.45f;
                    beachLevel = 0.49f;
                    mountainLevel = 0.80f;
                    snowLevel = 0.92f;
                    useFalloff = true;
                    falloffStrength = 2.5f;
                    falloffStart = 0.30f;
                    riverCount = 0;
                    break;

                case TerrainPreset.Islands:
                    // Scattered islands with gentle terrain
                    elevationScale = 24f;
                    elevationOctaves = 4;
                    elevationPersistence = 0.42f;
                    elevationLacunarity = 2f;
                    seaLevel = 0.35f;
                    beachLevel = 0.39f;
                    mountainLevel = 0.80f;
                    snowLevel = 0.92f;
                    useFalloff = true;
                    falloffStrength = 2.2f;
                    falloffStart = 0.28f;
                    riverCount = 0;
                    break;

                case TerrainPreset.Mountains:
                    // Mountainous but with valleys and plateaus for building
                    elevationScale = 22f;
                    elevationOctaves = 5;
                    elevationPersistence = 0.48f;
                    elevationLacunarity = 2.2f;
                    seaLevel = 0.18f;
                    beachLevel = 0.23f;
                    mountainLevel = 0.65f;
                    snowLevel = 0.82f;
                    useFalloff = false;
                    riverCount = 3;
                    break;

                case TerrainPreset.Continental:
                    // Large landmass with coastline, varied terrain
                    elevationScale = 35f;
                    elevationOctaves = 5;
                    elevationPersistence = 0.45f;
                    elevationLacunarity = 2f;
                    seaLevel = 0.25f;
                    beachLevel = 0.30f;
                    mountainLevel = 0.75f;
                    snowLevel = 0.88f;
                    useFalloff = true;
                    falloffStrength = 3.5f;
                    falloffStart = 0.40f;
                    riverCount = 2;
                    break;
            }
        }
    }
}
