using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// 单个地貌定义。纯数据，内嵌在 BiomeRegistrySO 中。
    /// 包含地貌判定阈值（高度/湿度范围）、寻路成本、贴图参数等全部属性。
    /// </summary>
    [System.Serializable]
    public class BiomeDef
    {
        public int id;
        public string displayName = "新地貌";
        public Color color = Color.green;
        public bool isWater;
        [Range(0, 255)] public int pathCost = 50;

        [Header("地貌判定阈值")]
        [Tooltip("高度在此范围内时可能是此地貌")]
        [Range(0, 1)] public float minElevation = 0f;
        [Range(0, 1)] public float maxElevation = 1f;
        [Tooltip("湿度在此范围内时可能是此地貌")]
        [Range(0, 1)] public float minMoisture = 0f;
        [Range(0, 1)] public float maxMoisture = 1f;
        [Tooltip("判定优先级（数字越大越优先匹配）")]
        public int priority = 0;

        [Header("贴图参数")]
        public Texture2D customTexture;
        public Color variationColor = Color.gray;
        [Range(0.01f, 0.2f)] public float noiseScale = 0.05f;
        [Range(0f, 1f)] public float variationStrength = 0.4f;
        [Range(0, 30)] public int spotCount = 0;
        public Color spotColor = Color.black;

        /// <summary>检查给定高度和湿度是否匹配此地貌</summary>
        public bool Matches(float elevation, float moisture)
        {
            return elevation >= minElevation && elevation <= maxElevation
                && moisture >= minMoisture && moisture <= maxMoisture;
        }
    }
}
