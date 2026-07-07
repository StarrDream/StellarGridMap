using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Building
{
    public enum BuildingCategory
    {
        Housing,
        Food,
        Production,
        Storage,
        Decorative
    }

    /// <summary>建造区域判定规则</summary>
    public enum BuildZoneRule
    {
        AnyOf,           // 任一匹配：地形在 requiredTerrain 中即可
        AllOf,           // 全部匹配：足迹内所有格子都必须是 requiredTerrain 中的类型
        NotIn,           // 排除：地形不在 forbiddenTerrain 中即可
        RequireWater,    // 必须在水域中
        AdjacentWater,   // 必须邻水（相邻格子有水域）
    }

    [CreateAssetMenu(fileName = "BuildingData", menuName = "GridMap/Building Data")]
    public class BuildingDataSO : ScriptableObject
    {
        [Header("基础信息")]
        public string buildingName = "新建筑";
        public BuildingCategory category = BuildingCategory.Housing;
        [TextArea] public string description = "";

        [Header("尺寸 (网格)")]
        public Vector2Int size = new Vector2Int(1, 1);

        [Header("建造区域规则")]
        public BuildZoneRule zoneRule = BuildZoneRule.AnyOf;
        [Tooltip("需要的地形类型")]
        public TerrainType[] requiredTerrain = { TerrainType.Grass, TerrainType.Sand, TerrainType.Forest };
        [Tooltip("禁止的地形类型")]
        public TerrainType[] forbiddenTerrain = { TerrainType.DeepWater };

        [Header("建造限制")]
        [Range(0f, 5f)] public float maxSlopeDiff = 1.5f;

        [Header("3D 视觉")]
        [Tooltip("拖入预制体后将使用此预制体替代程序化模型")]
        public GameObject prefab;
        public Color color = new Color(0.7f, 0.5f, 0.3f, 1f);
        public float height = 1.5f;
        public Color validColor = new Color(0f, 1f, 0f, 0.4f);
        public Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    }
}
