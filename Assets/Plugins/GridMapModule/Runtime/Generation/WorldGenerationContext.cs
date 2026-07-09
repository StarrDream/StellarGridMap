using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Generation
{
    /// <summary>
    /// 世界生成上下文 — 统一管理所有生成阶段的 Model 和配置。
    /// 所有 Service 通过此 Context 访问和修改数据。
    /// 文档 §4.2 / §7.2
    /// </summary>
    public class WorldGenerationContext
    {
        // ─── 配置 ───
        public TerrainDataSO TerrainConfig { get; }
        public BiomeRegistrySO BiomeRegistry { get; }
        public int WorldSeed { get; }
        public int Width { get; }
        public int Height { get; }

        // ─── Model ───
        public HeightFieldModel HeightField { get; }
        public WaterModel Water { get; }
        public SemanticMaskModel Masks { get; }
        public ZoneModel Zones { get; }
        public ResourceModel Resources { get; }
        public BuildingModel Buildings { get; }
        public ChunkModel Chunks { get; set; }
        public RuntimeModificationLayer RuntimeMod { get; }
        public GenerationReportModel Report { get; }

        // ─── 资源/建筑配置 ───
        public GridMap.Terrain.ResourceNodeSO[] ResourceConfigs { get; }
        public GridMap.Building.BuildingDataSO[] BuildingConfigs { get; }

        // ─── 阶段种子 ───
        private readonly Dictionary<string, int> _stageSeeds = new();

        public WorldGenerationContext(TerrainDataSO terrainConfig, BiomeRegistrySO biomeRegistry,
            GridMap.Terrain.ResourceNodeSO[] resourceConfigs = null,
            GridMap.Building.BuildingDataSO[] buildingConfigs = null)
        {
            TerrainConfig = terrainConfig;
            BiomeRegistry = biomeRegistry;
            WorldSeed = terrainConfig.effectiveSeed;
            Width = terrainConfig.totalWidth;
            Height = terrainConfig.totalHeight;

            HeightField = new HeightFieldModel(Width, Height);
            Water = new WaterModel(Width, Height);
            Masks = new SemanticMaskModel(Width, Height);
            Zones = new ZoneModel(Width, Height);
            Resources = new ResourceModel(Width, Height);
            Buildings = new BuildingModel(Width, Height);
            RuntimeMod = new RuntimeModificationLayer(Width, Height);
            Report = new GenerationReportModel();

            ResourceConfigs = resourceConfigs ?? System.Array.Empty<GridMap.Terrain.ResourceNodeSO>();
            BuildingConfigs = buildingConfigs ?? System.Array.Empty<GridMap.Building.BuildingDataSO>();

            // 预生成阶段种子 (文档 §3.4)
            _stageSeeds["Height"] = WorldSeed;
            _stageSeeds["Moisture"] = WorldSeed + 1000;
            _stageSeeds["River"] = WorldSeed + 7777;
            _stageSeeds["Water"] = WorldSeed + 5000;
            _stageSeeds["Buildable"] = WorldSeed + 3000;
            _stageSeeds["Zone"] = WorldSeed + 4000;
            _stageSeeds["Resource"] = WorldSeed + 6000;
            _stageSeeds["Building"] = WorldSeed + 8000;
        }

        public int GetStageSeed(string stageName) =>
            _stageSeeds.TryGetValue(stageName, out var s) ? s : WorldSeed + stageName.GetHashCode();
    }
}
