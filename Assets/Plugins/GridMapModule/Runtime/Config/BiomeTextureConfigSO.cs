using UnityEngine;
using System.Collections.Generic;
using GridMap.Terrain;

namespace GridMap.Module.Config
{
    /// <summary>
    /// 地貌贴图配置。每种地貌用 int ID 标识（从 BiomeRegistrySO 获取）。
    /// ID 在添加时自动生成，用户不手动指定。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeTextureConfig", menuName = "GridMap/地貌贴图配置")]
    public class BiomeTextureConfigSO : ScriptableObject
    {
        [System.Serializable]
        public class BiomeEntry
        {
            public int biomeId;  // 自动生成，用户不编辑
            public string displayName;
            [Tooltip("拖入自定义贴图后将使用此贴图替代程序化生成")]
            public Texture2D customTexture;
            public Color baseColor;
            public Color variationColor;
            [Range(0.01f, 0.2f)] public float noiseScale;
            [Range(0f, 1f)] public float variationStrength;
            [Range(0, 30)] public int spotCount;
            public Color spotColor;
        }

        [Header("贴图参数")]
        public int textureTileSize = 256;
        [Range(2, 16)] public int pixelsPerCell = 8;

        [Header("地貌定义")]
        public List<BiomeEntry> biomes = new List<BiomeEntry>();

        public BiomeEntry GetEntry(int biomeId)
        {
            foreach (var b in biomes)
                if (b != null && b.biomeId == biomeId) return b;
            return null;
        }

        /// <summary>添加新地貌条目，ID自动从registry获取</summary>
        public BiomeEntry AddEntry(BiomeRegistrySO registry, string displayName)
        {
            int id = registry != null ? registry.GenerateUniqueId() : Random.Range(10000, 100000);
            var entry = new BiomeEntry { biomeId = id, displayName = displayName };
            biomes.Add(entry);
            return entry;
        }

        /// <summary>根据registry的默认地貌创建贴图配置</summary>
        public static BiomeTextureConfigSO CreateDefault(BiomeRegistrySO registry)
        {
            var config = CreateInstance<BiomeTextureConfigSO>();
            if (registry == null) return config;

            var colorMap = new Dictionary<string, (Color baseC, Color varC, float ns, float vs, int sc, Color sp)>
            {
                {"深水", (new Color(0.04f, 0.10f, 0.28f), new Color(0.08f, 0.18f, 0.42f), 0.02f, 0.35f, 0, Color.clear)},
                {"浅水", (new Color(0.12f, 0.28f, 0.50f), new Color(0.22f, 0.42f, 0.68f), 0.02f, 0.35f, 0, Color.clear)},
                {"沙地", (new Color(0.68f, 0.60f, 0.38f), new Color(0.88f, 0.80f, 0.55f), 0.06f, 0.30f, 0, Color.clear)},
                {"草地", (new Color(0.22f, 0.42f, 0.12f), new Color(0.42f, 0.62f, 0.24f), 0.05f, 0.45f, 15, new Color(0.38f, 0.30f, 0.18f))},
                {"森林", (new Color(0.14f, 0.32f, 0.10f), new Color(0.22f, 0.42f, 0.16f), 0.04f, 0.40f, 20, new Color(0.15f, 0.30f, 0.12f))},
                {"密林", (new Color(0.08f, 0.20f, 0.06f), new Color(0.14f, 0.30f, 0.10f), 0.03f, 0.50f, 25, new Color(0.08f, 0.20f, 0.08f))},
                {"岩石", (new Color(0.32f, 0.28f, 0.22f), new Color(0.58f, 0.54f, 0.48f), 0.04f, 0.50f, 10, new Color(0.28f, 0.24f, 0.20f))},
                {"雪地", (new Color(0.86f, 0.88f, 0.92f), new Color(0.98f, 0.99f, 1.0f), 0.03f, 0.25f, 0, Color.clear)},
            };

            foreach (var def in registry.biomes)
            {
                if (def == null) continue;
                var entry = new BiomeEntry { biomeId = def.id, displayName = def.displayName };
                if (colorMap.TryGetValue(def.displayName, out var v))
                {
                    entry.baseColor = v.baseC;
                    entry.variationColor = v.varC;
                    entry.noiseScale = v.ns;
                    entry.variationStrength = v.vs;
                    entry.spotCount = v.sc;
                    entry.spotColor = v.sp;
                }
                else
                {
                    entry.baseColor = def.color;
                    entry.variationColor = Color.Lerp(def.color, Color.white, 0.2f);
                    entry.noiseScale = 0.05f;
                    entry.variationStrength = 0.4f;
                }
                config.biomes.Add(entry);
            }
            return config;
        }
    }
}
