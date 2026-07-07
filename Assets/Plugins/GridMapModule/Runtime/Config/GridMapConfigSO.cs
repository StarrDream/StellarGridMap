using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.Module.Config
{
    [CreateAssetMenu(fileName = "GridMapConfig", menuName = "GridMap/总配置")]
    public class GridMapConfigSO : ScriptableObject
    {
        [Header("地貌注册表")]
        [Tooltip("管理所有地貌定义，ID自动生成。建筑和资源通过此注册表的ID关联地貌。")]
        public BiomeRegistrySO biomeRegistry;

        [Header("地形配置")]
        public TerrainConfigSO terrainConfig;

        [Header("地貌贴图配置")]
        public BiomeTextureConfigSO biomeTextureConfig;

        [Header("建筑列表")]
        public BuildingDataSO[] buildings;

        [Header("资源列表")]
        public ResourceNodeSO[] resources;

        [Header("预设列表")]
        public PresetConfigSO[] presets;

        /// <summary>创建带默认值的新配置</summary>
        public static GridMapConfigSO CreateDefault()
        {
            var config = CreateInstance<GridMapConfigSO>();
            config.terrainConfig = CreateInstance<TerrainConfigSO>();
            config.biomeRegistry = BiomeRegistrySO.CreateDefault();
            config.biomeTextureConfig = BiomeTextureConfigSO.CreateDefault(config.biomeRegistry);
            config.buildings = new BuildingDataSO[0];
            config.resources = new ResourceNodeSO[0];
            config.presets = new PresetConfigSO[0];
            return config;
        }
    }
}
