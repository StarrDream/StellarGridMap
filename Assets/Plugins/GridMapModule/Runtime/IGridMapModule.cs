using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Module
{
    /// <summary>
    /// GridMap 模块公开接口。开发者可通过此接口控制地形、建筑、资源系统。
    /// </summary>
    public interface IGridMapModule
    {
        // ─── 地形 ───
        /// <summary>使用指定配置生成地形</summary>
        void GenerateTerrain(Config.TerrainConfigSO config);
        /// <summary>获取指定坐标的地貌类型</summary>
        Terrain.TerrainType GetTerrainAt(int x, int y);
        /// <summary>获取地图宽度</summary>
        int MapWidth { get; }
        /// <summary>获取地图高度</summary>
        int MapHeight { get; }
        /// <summary>是否可建造</summary>
        bool CanBuildAt(int x, int y, Terrain.TerrainType[] allowedTypes);

        // ─── 地图数据 ───
        /// <summary>保存当前地图数据到 SO</summary>
        Data.MapDataSO SaveMapData();
        /// <summary>从 SO 加载地图数据</summary>
        void LoadMapData(Data.MapDataSO data);

        // ─── 建筑 ───
        /// <summary>放置建筑</summary>
        void PlaceBuilding(Building.BuildingDataSO building, Vector2Int pos, bool rotated);
        /// <summary>移除建筑</summary>
        void RemoveBuilding(Vector2Int pos);
        /// <summary>获取所有已放置建筑数据</summary>
        List<Data.BuildingPlacementData> GetAllBuildings();
        /// <summary>保存建筑数据到 SO</summary>
        Data.BuildingSaveDataSO SaveBuildings();
        /// <summary>从 SO 加载建筑数据</summary>
        void LoadBuildings(Data.BuildingSaveDataSO data);

        // ─── 资源 ───
        /// <summary>散布资源</summary>
        void ScatterResources();
        /// <summary>清除所有资源</summary>
        void ClearResources();

        // ─── 配置 ───
        /// <summary>获取当前总配置</summary>
        Config.GridMapConfigSO GetConfig();
        /// <summary>应用新配置</summary>
        void ApplyConfig(Config.GridMapConfigSO config);
    }
}
