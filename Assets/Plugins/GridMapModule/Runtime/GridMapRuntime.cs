using System.Collections.Generic;
using UnityEngine;
using GridMap.Module.Config;
using GridMap.Module.Data;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.Module
{
    /// <summary>
    /// GridMap 模块运行时入口。实现 IGridMapModule 接口，
    /// 统一管理地形、建筑、资源系统。可挂在任何 GameObject 上。
    /// </summary>
    public class GridMapRuntime : MonoBehaviour, IGridMapModule
    {
        [SerializeField] private GridMapConfigSO config;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private TerrainEditor terrainEditor;
        [SerializeField] private ResourceScatterer resourceScatterer;
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private CameraController.TopDownCameraController cameraController;

        public int MapWidth => terrainGenerator?.Width ?? 0;
        public int MapHeight => terrainGenerator?.Height ?? 0;

        // ─── 地形 ───

        public void GenerateTerrain(TerrainConfigSO terrainConfig)
        {
            if (terrainGenerator == null || terrainConfig == null) return;
            // Assign terrain config
            var field = typeof(TerrainGenerator).GetField("terrainData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(terrainGenerator, terrainConfig);

            // Assign biome registry from config
            if (config?.biomeRegistry != null)
            {
                var brField = typeof(TerrainGenerator).GetField("biomeRegistry",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                brField?.SetValue(terrainGenerator, config.biomeRegistry);
            }

            terrainGenerator.Generate();
            if (terrainMesh != null)
            {
                terrainMesh.seaLevel = terrainConfig.seaLevel;
                terrainMesh.heightScale = terrainConfig.heightScale;
                terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, terrainConfig.seed);
            }
        }

        public int GetBiomeAt(int x, int y) => terrainGenerator?.GetBiomeId(x, y) ?? 0;

        public bool CanBuildAt(int x, int y, int[] allowedBiomes) => terrainGenerator?.IsBuildable(x, y, allowedBiomes) ?? false;

        // ─── 地图数据 ───

        public MapDataSO SaveMapData()
        {
            var data = ScriptableObject.CreateInstance<MapDataSO>();
            if (terrainGenerator != null && terrainGenerator.IsGenerated)
                data.SaveFromGenerator(terrainGenerator);
            return data;
        }

        public void LoadMapData(MapDataSO data)
        {
            if (data == null || !data.HasData) return;
            // Rebuild mesh from loaded data
            if (terrainMesh != null)
                terrainMesh.RebuildMesh();
        }

        // ─── 建筑 ───

        public void PlaceBuilding(BuildingDataSO building, Vector2Int pos, bool rotated)
        {
            if (buildingSystem == null || building == null) return;
            buildingSystem.StartPlacement(building);
            // Place directly
            var placeMethod = typeof(GridBuildingSystem).GetMethod("PlaceBuilding",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            placeMethod?.Invoke(buildingSystem, new object[] { pos });
        }

        public void RemoveBuilding(Vector2Int pos) => buildingSystem?.RemoveBuilding(pos);

        public List<BuildingPlacementData> GetAllBuildings()
        {
            var result = new List<BuildingPlacementData>();
            // Would iterate buildingSystem.placedBuildings
            return result;
        }

        public BuildingSaveDataSO SaveBuildings()
        {
            var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            // Would call data.SaveFromSystem(buildingSystem.placedBuildings)
            return data;
        }

        public void LoadBuildings(BuildingSaveDataSO data)
        {
            if (data == null || !data.HasData) return;
            // Would iterate placements and recreate buildings
        }

        // ─── 资源 ───

        public void ScatterResources()
        {
            if (resourceScatterer != null)
            {
                resourceScatterer.SetSeed(config?.terrainConfig?.seed ?? 1337);
                resourceScatterer.Scatter();
            }
        }

        public void ClearResources() => resourceScatterer?.Clear();

        // ─── 配置 ───

        public GridMapConfigSO GetConfig() => config;

        public void ApplyConfig(GridMapConfigSO newConfig)
        {
            config = newConfig;
            if (config?.terrainConfig != null)
                GenerateTerrain(config.terrainConfig);

            // Wire biome registry to mesh generator
            if (config?.biomeRegistry != null && terrainMesh != null)
            {
                var brField = typeof(TerrainMeshGenerator).GetField("biomeRegistry",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                brField?.SetValue(terrainMesh, config.biomeRegistry);
                terrainMesh.seaLevel = config.terrainConfig.seaLevel;
                terrainMesh.heightScale = config.terrainConfig.heightScale;
            }

            ScatterResources();
        }
    }
}
