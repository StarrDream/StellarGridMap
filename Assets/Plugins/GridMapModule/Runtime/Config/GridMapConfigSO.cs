using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.Module.Config
{
    [CreateAssetMenu(fileName = "GridMapConfig", menuName = "GridMap/总配置")]
    public class GridMapConfigSO : ScriptableObject
    {
        [Header("注册表")]
        [Tooltip("地貌注册表 — 地貌类型、颜色、贴图、寻路成本")]
        public BiomeRegistrySO biomeRegistry;
        [Tooltip("资源类型注册表 — 资源分类（树木/石头/铁矿...）")]
        public TypeDefRegistrySO resourceTypeRegistry;
        [Tooltip("建筑分类注册表 — 建筑分类（住房/食物/生产...）")]
        public TypeDefRegistrySO buildingCategoryRegistry;

        [Header("配置")]
        public TerrainConfigSO terrainConfig;
        public BiomeTextureConfigSO biomeTextureConfig;

        [Header("建筑列表")]
        public BuildingDataSO[] buildings;

        [Header("资源列表")]
        public ResourceNodeSO[] resources;

        [Header("预设列表")]
        public PresetConfigSO[] presets;

        public static GridMapConfigSO CreateDefault()
        {
            var config = CreateInstance<GridMapConfigSO>();
            config.terrainConfig = CreateInstance<TerrainConfigSO>();
            config.biomeRegistry = BiomeRegistrySO.CreateDefault();
            config.biomeTextureConfig = CreateInstance<BiomeTextureConfigSO>();
            config.resourceTypeRegistry = TypeDefRegistrySO.CreateDefault(
                ("树木", new Color(0.18f, 0.42f, 0.15f)),
                ("石头", new Color(0.55f, 0.52f, 0.48f))
            );
            config.buildingCategoryRegistry = TypeDefRegistrySO.CreateDefault(
                ("住房", new Color(0.72f, 0.50f, 0.28f)),
                ("食物", new Color(0.55f, 0.78f, 0.20f)),
                ("生产", new Color(0.38f, 0.25f, 0.12f)),
                ("仓库", new Color(0.50f, 0.50f, 0.56f)),
                ("装饰", new Color(0.25f, 0.55f, 0.85f))
            );
            config.buildings = new BuildingDataSO[0];
            config.resources = new ResourceNodeSO[0];
            config.presets = new PresetConfigSO[0];
            return config;
        }
    }
}
