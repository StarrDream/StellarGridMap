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

    [CreateAssetMenu(fileName = "BuildingData", menuName = "GridMap/Building Data")]
    public class BuildingDataSO : ScriptableObject
    {
        [Header("Basic Info")]
        public string buildingName = "New Building";
        public BuildingCategory category = BuildingCategory.Housing;
        [TextArea] public string description = "";

        [Header("Size (grid cells)")]
        public Vector2Int size = new Vector2Int(1, 1);

        [Header("Placement Rules")]
        public TerrainType[] buildableTerrain =
        {
            TerrainType.Grass,
            TerrainType.Sand,
            TerrainType.Forest
        };

        [Header("Placement Limits")]
        [Range(0f, 5f)]
        public float maxSlopeDiff = 1.5f; // Max world-height difference between cells in footprint

        [Header("3D Visuals")]
        [Tooltip("拖入预制体后将使用此预制体替代程序化模型")]
        public GameObject prefab;
        public Color color = new Color(0.7f, 0.5f, 0.3f, 1f);
        public float height = 1.5f;
        public Color validColor = new Color(0f, 1f, 0f, 0.4f);
        public Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    }
}
