using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 地貌注册表 SO。管理所有地貌定义，用 int ID 索引。
    /// 开发者可通过 EditorWindow 添加/删除/排序地貌。
    /// 内置 8 种默认地貌，也可自定义。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeRegistry", menuName = "GridMap/地貌注册表")]
    public class BiomeRegistrySO : ScriptableObject
    {
        [SerializeField]
        public List<BiomeDefSO> biomes = new List<BiomeDefSO>();

        /// <summary>根据 ID 获取地貌定义</summary>
        public BiomeDefSO Get(int id)
        {
            foreach (var b in biomes)
                if (b != null && b.id == id) return b;
            return null;
        }

        /// <summary>根据 ID 获取名称</summary>
        public string GetName(int id)
        {
            var b = Get(id);
            return b != null ? b.displayName : "Unknown";
        }

        /// <summary>根据 ID 获取颜色</summary>
        public Color GetColor(int id)
        {
            var b = Get(id);
            return b != null ? b.color : Color.magenta;
        }

        /// <summary>根据 ID 获取寻路成本</summary>
        public int GetPathCost(int id)
        {
            var b = Get(id);
            return b != null ? b.pathCost : 255;
        }

        /// <summary>该 ID 是否是水域</summary>
        public bool IsWater(int id)
        {
            var b = Get(id);
            return b != null && b.isWater;
        }

        /// <summary>检查 id 是否在给定的 ID 列表中</summary>
        public static bool Contains(int id, int[] ids)
        {
            if (ids == null) return false;
            foreach (var i in ids) if (i == id) return true;
            return false;
        }

        /// <summary>创建默认的 8 种地貌并返回列表</summary>
        public static BiomeRegistrySO CreateDefault()
        {
            var reg = CreateInstance<BiomeRegistrySO>();
            reg.biomes = new List<BiomeDefSO>
            {
                Create(0, "深水", new Color(0.04f, 0.10f, 0.28f), 255, true),
                Create(1, "浅水", new Color(0.12f, 0.28f, 0.50f), 200, true),
                Create(2, "沙地", new Color(0.68f, 0.60f, 0.38f), 120, false),
                Create(3, "草地", new Color(0.22f, 0.42f, 0.12f), 50, false),
                Create(4, "森林", new Color(0.14f, 0.32f, 0.10f), 80, false),
                Create(5, "密林", new Color(0.08f, 0.20f, 0.06f), 120, false),
                Create(6, "岩石", new Color(0.32f, 0.28f, 0.22f), 150, false),
                Create(7, "雪地", new Color(0.86f, 0.88f, 0.92f), 180, false),
            };
            return reg;
        }

        private static BiomeDefSO Create(int id, string name, Color color, int pathCost, bool isWater)
        {
            var b = CreateInstance<BiomeDefSO>();
            b.id = id;
            b.displayName = name;
            b.color = color;
            b.pathCost = pathCost;
            b.isWater = isWater;
            b.variationColor = Color.Lerp(color, Color.white, 0.2f);
            return b;
        }
    }
}
