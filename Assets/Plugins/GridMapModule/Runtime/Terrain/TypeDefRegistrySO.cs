using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 通用类型注册表。管理任意类型的唯一 ID 定义。
    /// 用于资源类型、建筑分类等需要统一 ID 的场景。
    /// ID 自动递增，全局唯一。
    /// </summary>
    [CreateAssetMenu(fileName = "TypeRegistry", menuName = "GridMap/类型注册表")]
    public class TypeDefRegistrySO : ScriptableObject
    {
        [System.Serializable]
        public class TypeDef
        {
            public int id;
            public string displayName = "新类型";
            public Color color = Color.white;
        }

        [SerializeField]
        public List<TypeDef> defs = new List<TypeDef>();

        private int nextId = 1;

        public TypeDef Add(string displayName)
        {
            EnsureNextId();
            var d = new TypeDef { id = nextId, displayName = displayName };
            defs.Add(d);
            nextId++;
            return d;
        }

        public void Remove(int id) => defs.RemoveAll(d => d.id == id);

        private void EnsureNextId()
        {
            foreach (var d in defs)
                if (d.id >= nextId) nextId = d.id + 1;
        }

        public TypeDef Get(int id) { foreach (var d in defs) if (d.id == id) return d; return null; }
        public string GetName(int id) => Get(id)?.displayName ?? "Unknown";
        public Color GetColor(int id) => Get(id)?.color ?? Color.white;
        public int Count => defs.Count;

        /// <summary>Lookup a type definition by display name. Returns null if not found.</summary>
        public TypeDef GetByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var d in defs)
                if (d.displayName == name) return d;
            return null;
        }

        /// <summary>Get type ID by display name. Returns -1 if not found.</summary>
        public int GetIdByName(string name) => GetByName(name)?.id ?? -1;

        public int[] GetAllIds() { var r = new int[defs.Count]; for (int i = 0; i < defs.Count; i++) r[i] = defs[i].id; return r; }
        public string[] GetAllNames() { var r = new string[defs.Count]; for (int i = 0; i < defs.Count; i++) r[i] = defs[i].displayName; return r; }

        public static bool Contains(int id, int[] ids) { if (ids == null) return false; foreach (var i in ids) if (i == id) return true; return false; }

        /// <summary>创建带默认项的注册表</summary>
        public static TypeDefRegistrySO CreateDefault(params (string name, Color color)[] defaults)
        {
            var reg = CreateInstance<TypeDefRegistrySO>();
            foreach (var d in defaults)
            {
                var def = reg.Add(d.name);
                def.color = d.color;
            }
            return reg;
        }
    }
}
