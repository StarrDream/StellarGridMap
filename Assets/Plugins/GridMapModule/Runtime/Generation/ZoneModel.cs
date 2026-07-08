using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 经营区域适宜性模型 — 文档 §5.4 / §7.9
    /// 住宅、农业、工业、仓储、商业、防御适宜性 + 扩张评分 + 禁区。
    /// </summary>
    public class ZoneModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>住宅适宜性 [0,1]</summary>
        public readonly float[,] ResidentialSuitability;
        /// <summary>农业适宜性 [0,1]</summary>
        public readonly float[,] AgricultureSuitability;
        /// <summary>工业适宜性 [0,1]</summary>
        public readonly float[,] IndustrialSuitability;
        /// <summary>仓储适宜性 [0,1]</summary>
        public readonly float[,] StorageSuitability;
        /// <summary>扩张评分 [0,1]</summary>
        public readonly float[,] ExpansionScore;
        /// <summary>禁建区</summary>
        public readonly bool[,] RestrictedZone;

        public ZoneModel(int width, int height)
        {
            Width = width;
            Height = height;
            ResidentialSuitability = new float[width, height];
            AgricultureSuitability = new float[width, height];
            IndustrialSuitability = new float[width, height];
            StorageSuitability = new float[width, height];
            ExpansionScore = new float[width, height];
            RestrictedZone = new bool[width, height];
        }
    }
}
