using System.Collections.Generic;
using System.Linq;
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
            terrainGenerator.SetTerrainData(terrainConfig);

            if (config?.biomeRegistry != null)
                terrainGenerator.SetBiomeRegistry(config.biomeRegistry);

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
            if (data == null || !data.HasData || terrainGenerator == null) return;
            terrainGenerator.LoadFromMapData(data);
            if (terrainMesh != null)
                terrainMesh.RebuildMesh();
        }

        // ─── 建筑 ───

        public void PlaceBuilding(BuildingDataSO building, Vector2Int pos, bool rotated)
        {
            if (buildingSystem == null || building == null) return;
            buildingSystem.StartPlacement(building);
            buildingSystem.PlaceBuilding(pos);
        }

        public void RemoveBuilding(Vector2Int pos) => buildingSystem?.RemoveBuilding(pos);

        public List<BuildingPlacementData> GetAllBuildings()
        {
            var result = new List<BuildingPlacementData>();
            if (buildingSystem == null) return result;
            var placed = buildingSystem.GetPlacedBuildings();
            foreach (var kvp in placed)
            {
                if (kvp.Value == null) continue;
                var holder = kvp.Value.GetComponent<BuildingDataHolder>();
                if (holder == null) continue;
                result.Add(new BuildingPlacementData
                {
                    originX = kvp.Key.x,
                    originY = kvp.Key.y,
                    sizeX = holder.placedSize.x,
                    sizeY = holder.placedSize.y,
                    rotated = holder.placedSize != holder.data.size,
                    buildingName = holder.data.buildingName,
                    category = holder.data.categoryId.ToString()
                });
            }
            return result;
        }

        public BuildingSaveDataSO SaveBuildings()
        {
            var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            if (buildingSystem != null)
                data.SaveFromSystem(buildingSystem.GetPlacedBuildings());
            return data;
        }

        public void LoadBuildings(BuildingSaveDataSO data)
        {
            if (data == null || !data.HasData || buildingSystem == null) return;
            buildingSystem.ClearAllBuildings();
            foreach (var p in data.placements)
            {
                var building = buildingSystem.AvailableBuildings?.FirstOrDefault(b => b.buildingName == p.buildingName);
                if (building == null) continue;
                buildingSystem.StartPlacement(building);
                buildingSystem.PlaceBuilding(new Vector2Int(p.originX, p.originY));
            }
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

            if (config?.biomeRegistry != null && terrainMesh != null)
            {
                terrainMesh.SetBiomeRegistry(config.biomeRegistry);
                terrainMesh.seaLevel = config.terrainConfig.seaLevel;
                terrainMesh.heightScale = config.terrainConfig.heightScale;
            }

            ScatterResources();
        }
    }
}
