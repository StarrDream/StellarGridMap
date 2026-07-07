using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Module.Data
{
    /// <summary>
    /// 地图网格数据存储。可将生成的地形数据保存为 SO 资产，
    /// 供其他场景/会话加载使用。
    /// </summary>
    [Serializable]
    public class MapDataSO : ScriptableObject
    {
        [SerializeField] public int width;
        [SerializeField] public int height;
        [SerializeField] public int seed;

        // 大数组用 JSON 字符串存储，绕过 Unity 序列化限制
        [SerializeField, TextArea] public string heightMapJson;
        [SerializeField, TextArea] public string moistureMapJson;
        [SerializeField, TextArea] public string terrainTypesJson;
        [SerializeField] public string riversJson;

        [NonSerialized] private float[,] _heightMap;
        [NonSerialized] private float[,] _moistureMap;
        [NonSerialized] private int[,] _terrainTypes;

        public float[,] HeightMap
        {
            get { if (_heightMap == null && !string.IsNullOrEmpty(heightMapJson)) _heightMap = Deserialize2D(heightMapJson); return _heightMap; }
        }
        public float[,] MoistureMap
        {
            get { if (_moistureMap == null && !string.IsNullOrEmpty(moistureMapJson)) _moistureMap = Deserialize2D(moistureMapJson); return _moistureMap; }
        }
        public int[,] TerrainTypes
        {
            get { if (_terrainTypes == null && !string.IsNullOrEmpty(terrainTypesJson)) _terrainTypes = Deserialize2DInt(terrainTypesJson); return _terrainTypes; }
        }

        /// <summary>从 TerrainGenerator 保存数据</summary>
        public void SaveFromGenerator(GridMap.Terrain.TerrainGenerator gen)
        {
            width = gen.Width;
            height = gen.Height;
            seed = gen.Data?.seed ?? 0;
            heightMapJson = Serialize2D(gen.HeightMap);
            moistureMapJson = Serialize2D(gen.MoistureMap);

            // Save terrain types
            var types = new int[gen.Width, gen.Height];
            for (int y = 0; y < gen.Height; y++)
                for (int x = 0; x < gen.Width; x++)
                    types[x, y] = (int)gen.GetTerrainType(x, y);
            terrainTypesJson = Serialize2DInt(types);
        }

        /// <summary>检查是否有有效数据</summary>
        public bool HasData => !string.IsNullOrEmpty(heightMapJson) && width > 0 && height > 0;

        // ─── 运行时 JSON 文件保存/加载 ───

        /// <summary>保存到 persistentDataPath (运行时调用)</summary>
        public void SaveToFile(string fileName = "gridmap_mapdata.json")
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            var json = JsonUtility.ToJson(this, true);
            System.IO.File.WriteAllText(path, json);
            Debug.Log($"[GridMap] 地图数据已保存: {path}");
        }

        /// <summary>从 persistentDataPath 加载 (运行时调用)</summary>
        public static MapDataSO LoadFromFile(string fileName = "gridmap_mapdata.json")
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            if (!System.IO.File.Exists(path)) return null;
            var json = System.IO.File.ReadAllText(path);
            var data = ScriptableObject.CreateInstance<MapDataSO>();
            JsonUtility.FromJsonOverwrite(json, data);
            Debug.Log($"[GridMap] 地图数据已加载: {path}");
            return data;
        }

        /// <summary>检查存档文件是否存在</summary>
        public static bool HasSaveFile(string fileName = "gridmap_mapdata.json")
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            return System.IO.File.Exists(path);
        }

        // ─── 序列化辅助 ───

        private static string Serialize2D(float[,] arr)
        {
            int w = arr.GetLength(0), h = arr.GetLength(1);
            var list = new List<float>(w * h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    list.Add(arr[x, y]);
            var wrapper = new FloatArrayWrapper { width = w, height = h, data = list };
            return JsonUtility.ToJson(wrapper);
        }

        private static float[,] Deserialize2D(string json)
        {
            var w = JsonUtility.FromJson<FloatArrayWrapper>(json);
            var arr = new float[w.width, w.height];
            for (int y = 0; y < w.height; y++)
                for (int x = 0; x < w.width; x++)
                    arr[x, y] = w.data[y * w.width + x];
            return arr;
        }

        private static string Serialize2DInt(int[,] arr)
        {
            int w = arr.GetLength(0), h = arr.GetLength(1);
            var list = new List<int>(w * h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    list.Add(arr[x, y]);
            var wrapper = new IntArrayWrapper { width = w, height = h, data = list };
            return JsonUtility.ToJson(wrapper);
        }

        private static int[,] Deserialize2DInt(string json)
        {
            var w = JsonUtility.FromJson<IntArrayWrapper>(json);
            var arr = new int[w.width, w.height];
            for (int y = 0; y < w.height; y++)
                for (int x = 0; x < w.width; x++)
                    arr[x, y] = w.data[y * w.width + x];
            return arr;
        }

        [Serializable]
        private class FloatArrayWrapper { public int width; public int height; public List<float> data; }
        [Serializable]
        private class IntArrayWrapper { public int width; public int height; public List<int> data; }
    }
}
