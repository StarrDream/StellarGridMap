using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 建筑放置规则模型 — 文档 §5.3 / §7.13 / §10
    /// 建筑适宜性 + 足迹规则 + 放置校验数据。
    /// </summary>
    public class BuildingModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>综合建筑适宜性 [0,1]</summary>
        public readonly float[,] BuildingSuitability;
        /// <summary>建筑足迹占用图（已放置建筑的位置）</summary>
        public readonly bool[,] FootprintOccupancy;
        /// <summary>放置阻挡图（不可放置区域）</summary>
        public readonly bool[,] PlacementBlocked;

        public BuildingModel(int width, int height)
        {
            Width = width;
            Height = height;
            BuildingSuitability = new float[width, height];
            FootprintOccupancy = new bool[width, height];
            PlacementBlocked = new bool[width, height];
        }
    }

    /// <summary>
    /// 建筑放置校验结果 — 文档 §10.2
    /// </summary>
    [System.Serializable]
    public class PlacementResult
    {
        public bool CanPlace;
        public string FailureReason;
        public float FlattenCost;
        public float FoundationCost;
        public List<Vector2Int> FootprintCells = new();
    }
}
