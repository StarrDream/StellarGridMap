using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 地貌注册表 SO。统一管理所有地貌定义。
    /// ID 自动递增，全局唯一。DetermineBiome() 从此注册表数据驱动判定。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeRegistry", menuName = "GridMap/地貌注册表")]
    public class BiomeRegistrySO : ScriptableObject
    {
        [SerializeField]
        public List<BiomeDef> biomes = new List<BiomeDef>();

        private int nextId = 1;

        public BiomeDef AddBiome(string displayName)
        {
            EnsureNextId();
            var def = new BiomeDef { id = nextId, displayName = displayName };
            biomes.Add(def);
            nextId++;
            return def;
        }

        public void RemoveBiome(int id) => biomes.RemoveAll(b => b.id == id);

        private void EnsureNextId()
        {
            foreach (var b in biomes)
                if (b.id >= nextId) nextId = b.id + 1;
        }

        // ─── 查询 API ───

        public BiomeDef Get(int id) { foreach (var b in biomes) if (b.id == id) return b; return null; }
        public string GetName(int id) => Get(id)?.displayName ?? "Unknown";
        public Color GetColor(int id) => Get(id)?.color ?? Color.magenta;
        public int GetPathCost(int id) => Get(id)?.pathCost ?? 255;
        public bool IsWater(int id) => Get(id)?.isWater ?? false;
        public int Count => biomes.Count;
        public int[] GetAllIds() { var r = new int[biomes.Count]; for (int i = 0; i < biomes.Count; i++) r[i] = biomes[i].id; return r; }
        public string[] GetAllNames() { var r = new string[biomes.Count]; for (int i = 0; i < biomes.Count; i++) r[i] = biomes[i].displayName; return r; }

        public static bool Contains(int id, int[] ids) { if (ids == null) return false; foreach (var i in ids) if (i == id) return true; return false; }

        /// <summary>
        /// 根据高度和湿度判定地貌 ID。按优先级排序，取第一个匹配的。
        /// </summary>
        public int DetermineBiome(float elevation, float moisture)
        {
            int bestId = -1;
            int bestPriority = int.MinValue;
            foreach (var b in biomes)
            {
                if (b.Matches(elevation, moisture) && b.priority > bestPriority)
                {
                    bestPriority = b.priority;
                    bestId = b.id;
                }
            }
            return bestId >= 0 ? bestId : (biomes.Count > 0 ? biomes[0].id : 0);
        }

        /// <summary>创建默认注册表</summary>
        public static BiomeRegistrySO CreateDefault()
        {
            var reg = CreateInstance<BiomeRegistrySO>();
            // 默认8种地貌，带阈值和优先级
            // 关键：浅水必须低于海平面(0.22)，沙地紧贴海平面上方
            var defs = new (string name, Color color, int pathCost, bool isWater, float minEl, float maxEl, float minMo, float maxMo, int priority)[]
            {
                ("深水", new Color(0.04f, 0.10f, 0.28f), 255, true, 0f, 0.15f, 0f, 1f, 100),
                ("浅水", new Color(0.12f, 0.28f, 0.50f), 200, true, 0.15f, 0.22f, 0f, 1f, 90),
                ("沙地", new Color(0.68f, 0.60f, 0.38f), 120, false, 0.22f, 0.30f, 0f, 1f, 80),
                ("雪地", new Color(0.86f, 0.88f, 0.92f), 180, false, 0.85f, 1f, 0f, 1f, 70),
                ("岩石", new Color(0.32f, 0.28f, 0.22f), 150, false, 0.72f, 0.85f, 0f, 1f, 60),
                ("密林", new Color(0.08f, 0.20f, 0.06f), 120, false, 0.30f, 0.72f, 0.65f, 1f, 50),
                ("森林", new Color(0.14f, 0.32f, 0.10f), 80, false, 0.30f, 0.72f, 0.45f, 0.65f, 40),
                ("草地", new Color(0.22f, 0.42f, 0.12f), 50, false, 0.30f, 0.72f, 0f, 0.45f, 10),
            };
            foreach (var d in defs)
            {
                var b = reg.AddBiome(d.name);
                b.color = d.color;
                b.pathCost = d.pathCost;
                b.isWater = d.isWater;
                b.minElevation = d.minEl;
                b.maxElevation = d.maxEl;
                b.minMoisture = d.minMo;
                b.maxMoisture = d.maxMo;
                b.priority = d.priority;
                b.variationColor = Color.Lerp(d.color, Color.white, 0.2f);
            }
            return reg;
        }
    }
}
