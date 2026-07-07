using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 地貌注册表 SO。统一管理所有地貌定义。
    /// ID 自动递增（1, 2, 3...），全局唯一。
    /// 建筑、资源、地形生成器都通过此注册表获取地貌信息。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeRegistry", menuName = "GridMap/地貌注册表")]
    public class BiomeRegistrySO : ScriptableObject
    {
        [SerializeField]
        public List<BiomeDef> biomes = new List<BiomeDef>();

        private int nextId = 1;

        /// <summary>添加新地貌，ID自动递增</summary>
        public BiomeDef AddBiome(string displayName)
        {
            // 确保 nextId 不与已有 ID 冲突
            EnsureNextId();
            var def = new BiomeDef { id = nextId, displayName = displayName };
            biomes.Add(def);
            nextId++;
            return def;
        }

        /// <summary>移除地貌</summary>
        public void RemoveBiome(int id)
        {
            biomes.RemoveAll(b => b.id == id);
        }

        private void EnsureNextId()
        {
            foreach (var b in biomes)
                if (b.id >= nextId) nextId = b.id + 1;
        }

        // ─── 查询 API ───

        public BiomeDef Get(int id)
        {
            foreach (var b in biomes)
                if (b.id == id) return b;
            return null;
        }

        public string GetName(int id) => Get(id)?.displayName ?? "Unknown";
        public Color GetColor(int id) => Get(id)?.color ?? Color.magenta;
        public int GetPathCost(int id) => Get(id)?.pathCost ?? 255;
        public bool IsWater(int id) => Get(id)?.isWater ?? false;

        public int Count => biomes.Count;

        /// <summary>获取所有地貌 ID 数组</summary>
        public int[] GetAllIds()
        {
            var ids = new int[biomes.Count];
            for (int i = 0; i < biomes.Count; i++)
                ids[i] = biomes[i].id;
            return ids;
        }

        /// <summary>获取所有地貌名称（用于 UI）</summary>
        public string[] GetAllNames()
        {
            var names = new string[biomes.Count];
            for (int i = 0; i < biomes.Count; i++)
                names[i] = biomes[i].displayName;
            return names;
        }

        /// <summary>检查 id 是否在给定的 ID 列表中</summary>
        public static bool Contains(int id, int[] ids)
        {
            if (ids == null) return false;
            foreach (var i in ids) if (i == id) return true;
            return false;
        }

        /// <summary>创建默认注册表（8种内置地貌，ID 1-8）</summary>
        public static BiomeRegistrySO CreateDefault()
        {
            var reg = CreateInstance<BiomeRegistrySO>();
            var defaults = new (string name, Color color, int pathCost, bool isWater)[]
            {
                ("深水", new Color(0.04f, 0.10f, 0.28f), 255, true),
                ("浅水", new Color(0.12f, 0.28f, 0.50f), 200, true),
                ("沙地", new Color(0.68f, 0.60f, 0.38f), 120, false),
                ("草地", new Color(0.22f, 0.42f, 0.12f), 50, false),
                ("森林", new Color(0.14f, 0.32f, 0.10f), 80, false),
                ("密林", new Color(0.08f, 0.20f, 0.06f), 120, false),
                ("岩石", new Color(0.32f, 0.28f, 0.22f), 150, false),
                ("雪地", new Color(0.86f, 0.88f, 0.92f), 180, false),
            };
            foreach (var d in defaults)
            {
                var def = reg.AddBiome(d.name);
                def.color = d.color;
                def.pathCost = d.pathCost;
                def.isWater = d.isWater;
                def.variationColor = Color.Lerp(d.color, Color.white, 0.2f);
            }
            return reg;
        }
    }
}
