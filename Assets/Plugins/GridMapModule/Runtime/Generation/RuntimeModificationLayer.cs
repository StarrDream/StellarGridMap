using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 运行时修改层 — 文档 §9.2
    /// 记录当前运行中的变化：树被砍伐、矿点被采集、建筑被放置、地形被平整。
    /// 查询最终状态：FinalWorldState = BaseGeneratedLayer + RuntimeModificationLayer
    /// </summary>
    public class RuntimeModificationLayer
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>已移除的资源节点位置 → 移除时间戳</summary>
        public readonly Dictionary<Vector2Int, float> RemovedResources = new();

        /// <summary>已放置建筑位置 → 建筑数据</summary>
        public readonly Dictionary<Vector2Int, BuildingPlacement> PlacedBuildings = new();

        /// <summary>地形高度修改 → 新高度</summary>
        public readonly Dictionary<Vector2Int, float> HeightModifications = new();

        /// <summary>道路铺设位置</summary>
        public readonly HashSet<Vector2Int> RoadCells = new();

        public RuntimeModificationLayer(int width, int height)
        {
            Width = width;
            Height = height;
        }

        // ─── 资源操作 ───

        public void RemoveResource(Vector2Int pos, float time = 0f)
        {
            RemovedResources[pos] = time;
        }

        public bool IsResourceRemoved(Vector2Int pos) => RemovedResources.ContainsKey(pos);

        // ─── 建筑操作 ───

        public void PlaceBuilding(Vector2Int pos, int buildingId, int categoryId, Vector2Int size)
        {
            PlacedBuildings[pos] = new BuildingPlacement
            {
                Position = pos,
                BuildingId = buildingId,
                CategoryId = categoryId,
                Size = size
            };
        }

        public bool RemoveBuilding(Vector2Int pos) => PlacedBuildings.Remove(pos);

        public bool HasBuilding(Vector2Int pos) => PlacedBuildings.ContainsKey(pos);

        // ─── 地形操作 ───

        public void ModifyHeight(Vector2Int pos, float newHeight)
        {
            HeightModifications[pos] = newHeight;
        }

        public bool TryGetModifiedHeight(Vector2Int pos, out float height) =>
            HeightModifications.TryGetValue(pos, out height);

        // ─── 道路操作 ───

        public void AddRoad(Vector2Int pos) => RoadCells.Add(pos);
        public bool IsRoad(Vector2Int pos) => RoadCells.Contains(pos);

        // ─── 查询最终状态 ───

        /// <summary>获取最终高度（基础层 + 修改层）</summary>
        public float GetFinalHeight(float[,] baseHeightMap, int x, int y)
        {
            var pos = new Vector2Int(x, y);
            return HeightModifications.TryGetValue(pos, out var h) ? h : baseHeightMap[x, y];
        }

        /// <summary>获取最终可建造状态</summary>
        public bool GetFinalBuildable(bool[,] baseBuildable, int x, int y)
        {
            var pos = new Vector2Int(x, y);
            if (PlacedBuildings.ContainsKey(pos)) return false;
            if (RemovedResources.ContainsKey(pos)) return true; // 资源移除后可建造
            return baseBuildable[x, y];
        }

        /// <summary>清除所有运行时修改</summary>
        public void Clear()
        {
            RemovedResources.Clear();
            PlacedBuildings.Clear();
            HeightModifications.Clear();
            RoadCells.Clear();
        }
    }

    /// <summary>已放置建筑的数据</summary>
    [System.Serializable]
    public class BuildingPlacement
    {
        public Vector2Int Position;
        public int BuildingId;
        public int CategoryId;
        public Vector2Int Size;
    }
}
