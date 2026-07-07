using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Module.Data
{
    /// <summary>
    /// 建筑放置数据。记录每个已放置建筑的位置、尺寸、旋转、类型。
    /// </summary>
    [Serializable]
    public class BuildingPlacementData
    {
        public int originX, originY;
        public int sizeX, sizeY;
        public bool rotated;
        public string buildingName;
        public string category;
    }

    /// <summary>
    /// 建筑数据存储 SO。可保存/加载所有已放置建筑。
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingSaveData", menuName = "GridMap/建筑数据")]
    public class BuildingSaveDataSO : ScriptableObject
    {
        [SerializeField] public List<BuildingPlacementData> placements = new List<BuildingPlacementData>();

        public void SaveFromSystem(Dictionary<Vector2Int, GameObject> buildings)
        {
            placements.Clear();
            foreach (var kvp in buildings)
            {
                if (kvp.Value == null) continue;
                var holder = kvp.Value.GetComponent<GridMap.Building.BuildingDataHolder>();
                if (holder == null) continue;
                placements.Add(new BuildingPlacementData
                {
                    originX = kvp.Key.x,
                    originY = kvp.Key.y,
                    sizeX = holder.placedSize.x,
                    sizeY = holder.placedSize.y,
                    rotated = holder.placedSize != holder.data.size,
                    buildingName = holder.data.buildingName,
                    category = holder.data.category.ToString()
                });
            }
        }

        public bool HasData => placements != null && placements.Count > 0;
    }
}
