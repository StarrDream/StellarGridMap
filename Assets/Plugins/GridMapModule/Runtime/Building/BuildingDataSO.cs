using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Economy;

namespace GridMap.Building
{
    /// <summary>建造区域判定规则</summary>
    public enum BuildZoneRule
    {
        任一匹配,      // 地形在 requiredBiomes 中即可
        全部匹配,      // 足迹内所有格子都必须是 requiredBiomes 中的类型
        排除地貌,      // 地形不在 forbiddenBiomes 中即可
        必须水域,      // 必须在水域中
        必须邻水,      // 必须相邻水域
    }

    [CreateAssetMenu(fileName = "BuildingData", menuName = "GridMap/Building Data")]
    public class BuildingDataSO : ScriptableObject
    {
        [Header("基础信息")]
        public string buildingName = "新建筑";
        [Tooltip("建筑分类 ID，对应 TypeDefRegistrySO 中的 id")]
        public int categoryId;
        [Tooltip("建筑分类名称（由编辑器自动填充，运行时用于替代 ID 比较）")]
        public string categoryName = "";
        [TextArea] public string description = "";

        [Header("尺寸 (网格)")]
        public Vector2Int size = new Vector2Int(1, 1);

        [Header("建造区域规则")]
        public BuildZoneRule zoneRule = BuildZoneRule.任一匹配;
        [Tooltip("需要的地貌 ID 列表")]
        public int[] requiredBiomes = { 3 };
        [Tooltip("禁止的地貌 ID 列表")]
        public int[] forbiddenBiomes = { 1 };

        [Header("建造限制")]
        [Range(0f, 5f)] public float maxSlopeDiff = 1.5f;

        [Header("建造消耗")]
        [Tooltip("建造所需资源类型 ID 列表")]
        public int[] costTypeIds = { };
        [Tooltip("对应每格的资源数量")]
        public int[] costAmounts = { };

        [Header("生产配方")]
        [Tooltip("此建筑可执行的生产配方")]
        public ProductionRecipeSO[] availableRecipes = { };
        [Tooltip("最大工人容纳数")]
        [Range(0, 10)] public int maxWorkers = 3;

        [Header("3D 视觉")]
        public GameObject prefab;
        public Color color = new Color(0.7f, 0.5f, 0.3f, 1f);
        public float height = 1.5f;
        public Color validColor = new Color(0f, 1f, 0f, 0.4f);
        public Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    }
}
