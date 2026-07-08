using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 存档补丁层 — 文档 §9.3
    /// 用于持久化运行时修改：资源采集、建筑放置、地形修改。
    /// 支持保存到文件和从文件恢复。
    /// </summary>
    [System.Serializable]
    public class SavePatchLayer
    {
        [SerializeField] public int worldWidth;
        [SerializeField] public int worldHeight;
        [SerializeField] public int worldSeed;

        [SerializeField] public List<string> removedResourceKeys = new();
        [SerializeField] public List<float> removedResourceTimes = new();

        [SerializeField] public List<BuildingSaveEntry> buildingEntries = new();

        [SerializeField] public List<string> heightModKeys = new();
        [SerializeField] public List<float> heightModValues = new();

        [SerializeField] public List<string> roadKeys = new();

        public SavePatchLayer() { }

        public SavePatchLayer(int width, int height, int seed)
        {
            worldWidth = width;
            worldHeight = height;
            worldSeed = seed;
        }

        /// <summary>从 RuntimeModificationLayer 构建存档</summary>
        public static SavePatchLayer FromRuntime(RuntimeModificationLayer runtime, int width, int height, int seed)
        {
            var patch = new SavePatchLayer(width, height, seed);

            // 资源移除
            foreach (var kvp in runtime.RemovedResources)
            {
                patch.removedResourceKeys.Add(SerializePos(kvp.Key));
                patch.removedResourceTimes.Add(kvp.Value);
            }

            // 建筑
            foreach (var kvp in runtime.PlacedBuildings)
            {
                patch.buildingEntries.Add(new BuildingSaveEntry
                {
                    posKey = SerializePos(kvp.Key),
                    buildingId = kvp.Value.BuildingId,
                    categoryId = kvp.Value.CategoryId,
                    sizeX = kvp.Value.Size.x,
                    sizeY = kvp.Value.Size.y
                });
            }

            // 高度修改
            foreach (var kvp in runtime.HeightModifications)
            {
                patch.heightModKeys.Add(SerializePos(kvp.Key));
                patch.heightModValues.Add(kvp.Value);
            }

            // 道路
            foreach (var pos in runtime.RoadCells)
                patch.roadKeys.Add(SerializePos(pos));

            return patch;
        }

        /// <summary>从存档恢复到 RuntimeModificationLayer</summary>
        public RuntimeModificationLayer ToRuntime()
        {
            var runtime = new RuntimeModificationLayer(worldWidth, worldHeight);

            for (int i = 0; i < removedResourceKeys.Count; i++)
                runtime.RemoveResource(DeserializePos(removedResourceKeys[i]), removedResourceTimes[i]);

            foreach (var entry in buildingEntries)
                runtime.PlaceBuilding(DeserializePos(entry.posKey), entry.buildingId, entry.categoryId,
                    new Vector2Int(entry.sizeX, entry.sizeY));

            for (int i = 0; i < heightModKeys.Count; i++)
                runtime.ModifyHeight(DeserializePos(heightModKeys[i]), heightModValues[i]);

            foreach (var key in roadKeys)
                runtime.AddRoad(DeserializePos(key));

            return runtime;
        }

        // ─── 文件 IO ───

        public void SaveToFile(string fileName = "gridmap_savepatch.json")
        {
            string path = Path.Combine(Application.persistentDataPath, fileName);
            var json = JsonUtility.ToJson(this, true);
            File.WriteAllText(path, json);
            Debug.Log("[GridMap] 存档已保存: " + path + " (资源" + removedResourceKeys.Count + " 建筑" + buildingEntries.Count + " 道路" + roadKeys.Count + ")");
        }

        public static SavePatchLayer LoadFromFile(string fileName = "gridmap_savepatch.json")
        {
            string path = Path.Combine(Application.persistentDataPath, fileName);
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path);
            var patch = new SavePatchLayer();
            JsonUtility.FromJsonOverwrite(json, patch);
            Debug.Log("[GridMap] 存档已加载: " + path);
            return patch;
        }

        public static bool HasSaveFile(string fileName = "gridmap_savepatch.json")
        {
            string path = Path.Combine(Application.persistentDataPath, fileName);
            return File.Exists(path);
        }

        // ─── 序列化辅助 ───

        private static string SerializePos(Vector2Int pos) => pos.x + "," + pos.y;

        private static Vector2Int DeserializePos(string s)
        {
            var parts = s.Split(',');
            return new Vector2Int(int.Parse(parts[0]), int.Parse(parts[1]));
        }
    }

    [System.Serializable]
    public class BuildingSaveEntry
    {
        public string posKey;
        public int buildingId;
        public int categoryId;
        public int sizeX;
        public int sizeY;
    }
}
