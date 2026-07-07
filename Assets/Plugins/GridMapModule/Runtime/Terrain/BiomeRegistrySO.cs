using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 地貌注册表 SO。统一管理所有地貌定义。
    /// 每个地貌的 ID 在添加时自动生成（随机唯一），用户无需手动指定。
    /// 建筑、资源、地形生成器都通过 BiomeRegistrySO 获取地貌信息。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeRegistry", menuName = "GridMap/地貌注册表")]
    public class BiomeRegistrySO : ScriptableObject
    {
        [SerializeField]
        public List<BiomeDefSO> biomes = new List<BiomeDefSO>();

        /// <summary>所有已使用的 ID，用于确保唯一性</summary>
        [SerializeField]
        private List<int> usedIds = new List<int>();

        /// <summary>生成一个新的唯一 ID</summary>
        public int GenerateUniqueId()
        {
            int id;
            do
            {
                // 生成 10000-99999 范围的随机 ID
                id = Random.Range(10000, 100000);
            } while (usedIds.Contains(id));
            usedIds.Add(id);
            return id;
        }

        /// <summary>添加新地貌，自动分配 ID</summary>
        public BiomeDefSO AddBiome(string displayName)
        {
            var def = ScriptableObject.CreateInstance<BiomeDefSO>();
            def.id = GenerateUniqueId();
            def.displayName = displayName;
            biomes.Add(def);
            return def;
        }

        /// <summary>添加已有定义（从外部 SO 拖入）</summary>
        public void RegisterBiome(BiomeDefSO def)
        {
            if (def == null) return;
            if (!usedIds.Contains(def.id))
            {
                usedIds.Add(def.id);
                biomes.Add(def);
            }
        }

        /// <summary>移除地貌</summary>
        public void RemoveBiome(BiomeDefSO def)
        {
            if (def == null) return;
            biomes.Remove(def);
            usedIds.Remove(def.id);
        }

        // ─── 查询 API ───

        public BiomeDefSO Get(int id)
        {
            foreach (var b in biomes)
                if (b != null && b.id == id) return b;
            return null;
        }

        public string GetName(int id) => Get(id)?.displayName ?? "Unknown";
        public Color GetColor(int id) => Get(id)?.color ?? Color.magenta;
        public int GetPathCost(int id) => Get(id)?.pathCost ?? 255;
        public bool IsWater(int id) => Get(id)?.isWater ?? false;

        public int Count => biomes.Count;

        /// <summary>获取所有地貌的 ID 数组</summary>
        public int[] GetAllIds()
        {
            var ids = new int[biomes.Count];
            for (int i = 0; i < biomes.Count; i++)
                ids[i] = biomes[i] != null ? biomes[i].id : -1;
            return ids;
        }

        /// <summary>获取所有地貌的名称数组（用于 UI 显示）</summary>
        public string[] GetAllNames()
        {
            var names = new string[biomes.Count];
            for (int i = 0; i < biomes.Count; i++)
                names[i] = biomes[i] != null ? biomes[i].displayName : "Unknown";
            return names;
        }

        /// <summary>检查 id 是否在给定的 ID 列表中</summary>
        public static bool Contains(int id, int[] ids)
        {
            if (ids == null) return false;
            foreach (var i in ids) if (i == id) return true;
            return false;
        }

        /// <summary>创建默认注册表（8种内置地貌，ID随机生成）</summary>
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
                reg.AddBiome(d.name).Setup(d.color, d.pathCost, d.isWater);
            return reg;
        }
    }

    public static class BiomeDefSOExtensions
    {
        public static BiomeDefSO Setup(this BiomeDefSO def, Color color, int pathCost, bool isWater)
        {
            def.color = color;
            def.pathCost = pathCost;
            def.isWater = isWater;
            def.variationColor = Color.Lerp(color, Color.white, 0.2f);
            return def;
        }
    }
}
