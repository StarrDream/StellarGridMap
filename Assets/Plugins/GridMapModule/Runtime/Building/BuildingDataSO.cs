using System.Collections.Generic;
using UnityEngine;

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
        AnyOf,
        AllOf,
        NotIn,
        RequireWater,
        AdjacentWater,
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
        [Tooltip("规则类型")]
        public BuildZoneRule zoneRule = BuildZoneRule.AnyOf;
        [Tooltip("需要的地貌 ID 列表 (对应 BiomeRegistry 中的 id)")]
        public int[] requiredBiomes = { 3 };       // 默认草地
        [Tooltip("禁止的地貌 ID 列表")]
        public int[] forbiddenBiomes = { 0, 1 };    // 默认禁止深水浅水

        [Header("建造限制")]
        [Range(0f, 5f)] public float maxSlopeDiff = 1.5f;

        [Header("3D 视觉")]
        public GameObject prefab;
        public Color color = new Color(0.7f, 0.5f, 0.3f, 1f);
        public float height = 1.5f;
        public Color validColor = new Color(0f, 1f, 0f, 0.4f);
        public Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    }
}
