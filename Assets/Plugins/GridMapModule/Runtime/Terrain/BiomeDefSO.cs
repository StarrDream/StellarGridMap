using UnityEngine;
using System.Collections.Generic;

namespace GridMap.Terrain
{
    /// <summary>
    /// 可配置的地貌定义。每个地貌用一个 int ID 标识。
    /// 开发者可自由添加任意数量的地貌类型，不限于枚举。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeDef", menuName = "GridMap/地貌定义")]
    public class BiomeDefSO : ScriptableObject
    {
        public int id;
        public string displayName = "新地貌";
        public Color color = Color.green;

        [Header("噪声贴图参数")]
        public Texture2D customTexture;
        public Color variationColor = Color.gray;
        [Range(0.01f, 0.2f)] public float noiseScale = 0.05f;
        [Range(0f, 1f)] public float variationStrength = 0.4f;
        [Range(0, 30)] public int spotCount = 0;
        public Color spotColor = Color.black;

        [Header("寻路")]
        [Range(0, 255)] public int pathCost = 50;
        public bool isWater;

        /// <summary>默认的8种地貌定义</summary>
        public static BiomeDefSO[] CreateDefaults()
        {
            return new BiomeDefSO[0]; // 由 BiomeRegistry 生成
        }
    }
}
