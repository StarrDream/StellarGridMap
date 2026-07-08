using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.Module.Config;

namespace GridMap.Generation
{
    /// <summary>
    /// 世界模板配置 — 文档 §6.1 WorldProfile
    /// 统一组织所有生成配置，一键切换不同项目风格。
    /// </summary>
    [CreateAssetMenu(fileName = "WorldProfile", menuName = "GridMap/世界模板")]
    public class WorldProfileSO : ScriptableObject
    {
        [Header("模板信息")]
        public string ProfileId = "wilderness";
        public string DisplayName = "荒野生存";
        [TextArea] public string Description = "森林比例高，水源中等偏少，基础资源靠近出生区，稀有资源远离出生区，危险区逐渐增强";

        [Header("地形配置")]
        public TerrainConfigSO terrainConfig;

        [Header("地貌注册表")]
        public BiomeRegistrySO biomeRegistry;

        [Header("资源/建筑")]
        public ResourceNodeSO[] resources;
        public BuildingDataSO[] buildings;

        [Header("管线阶段开关 — 文档 §6.2")]
        public PipelineProfile pipeline = new();

        /// <summary>模板类型快速预设</summary>
        public enum TemplateType
        {
            荒野生存,
            岛屿生存,
            殖民地经营,
            工业经营,
            农场经营,
            自定义,
        }

        public TemplateType templateType = TemplateType.荒野生存;

        /// <summary>应用模板预设参数 — 文档 §15</summary>
        public void ApplyTemplate(TemplateType type)
        {
            templateType = type;
            if (terrainConfig == null) return;

            switch (type)
            {
                case TemplateType.荒野生存:
                    DisplayName = "荒野生存";
                    Description = "森林比例高，水源中等偏少，基础资源靠近出生区";
                    ProfileId = "wilderness";
                    terrainConfig.ApplyPreset(TerrainPreset.Valley);
                    terrainConfig.riverCount = 2;
                    break;
                case TemplateType.岛屿生存:
                    DisplayName = "岛屿生存";
                    Description = "海岸明显，淡水稀缺，可建造区集中";
                    ProfileId = "island";
                    terrainConfig.ApplyPreset(TerrainPreset.Islands);
                    terrainConfig.riverCount = 0;
                    break;
                case TemplateType.殖民地经营:
                    DisplayName = "殖民地经营";
                    Description = "平原比例高，农业适宜区明显，矿区较远";
                    ProfileId = "colony";
                    terrainConfig.ApplyPreset(TerrainPreset.Plains);
                    terrainConfig.riverCount = 1;
                    break;
                case TemplateType.工业经营:
                    DisplayName = "工业经营";
                    Description = "矿物资源丰富，水源和物流重要，工业区适宜性高";
                    ProfileId = "industrial";
                    terrainConfig.ApplyPreset(TerrainPreset.Mountains);
                    terrainConfig.riverCount = 2;
                    break;
                case TemplateType.农场经营:
                    DisplayName = "农场经营";
                    Description = "地形平缓，水源充足，土壤肥力分布明显";
                    ProfileId = "farm";
                    terrainConfig.ApplyPreset(TerrainPreset.Plains);
                    terrainConfig.riverCount = 1;
                    break;
            }
        }
    }

    /// <summary>
    /// 管线阶段配置 — 文档 §6.2
    /// 控制执行哪些阶段以及顺序。
    /// </summary>
    [System.Serializable]
    public class PipelineProfile
    {
        [Header("阶段开关")]
        public bool heightGeneration = true;
        public bool waterGeneration = true;
        public bool buildableAnalysis = true;
        public bool zoneSuitability = true;
        public bool biomeAssignment = true;
        public bool resourceScatter = true;
        public bool buildingRules = true;
        public bool chunkBuild = true;
        public bool validation = true;

        [Header("调试")]
        public bool debugOverlay = false;
        public int chunkSize = 32;
    }
}
