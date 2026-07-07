using UnityEngine;
using System.Collections.Generic;

namespace GridMap.Terrain
{
    /// <summary>
    /// 单个地貌定义。纯数据，内嵌在 BiomeRegistrySO 中。
    /// ID 自动递增，全局唯一。
    /// </summary>
    [System.Serializable]
    public class BiomeDef
    {
        public int id;
        public string displayName = "新地貌";
        public Color color = Color.green;
        public bool isWater;
        [Range(0, 255)] public int pathCost = 50;

        // 贴图参数
        public Texture2D customTexture;
        public Color variationColor = Color.gray;
        [Range(0.01f, 0.2f)] public float noiseScale = 0.05f;
        [Range(0f, 1f)] public float variationStrength = 0.4f;
        [Range(0, 30)] public int spotCount = 0;
        public Color spotColor = Color.black;
    }
}
