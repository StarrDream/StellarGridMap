using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 资源经济模型 — 文档 §5.5 / §7.11
    /// 资源密度图 + 资源节点数据 + 矿物分布 + 森林密度 + 土壤肥力。
    /// </summary>
    public class ResourceModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>资源密度综合图 [0,1]</summary>
        public readonly float[,] ResourceDensityMap;
        /// <summary>森林密度 [0,1]</summary>
        public readonly float[,] ForestDensity;
        /// <summary>土壤肥力 [0,1]</summary>
        public readonly float[,] Fertility;
        /// <summary>矿物权重 [0,1]</summary>
        public readonly float[,] OreWeight;

        /// <summary>生成的资源节点数据列表</summary>
        public readonly List<ResourceNodeData> Nodes = new();

        public ResourceModel(int width, int height)
        {
            Width = width;
            Height = height;
            ResourceDensityMap = new float[width, height];
            ForestDensity = new float[width, height];
            Fertility = new float[width, height];
            OreWeight = new float[width, height];
        }
    }

    /// <summary>
    /// 资源节点数据 — 文档 §11.1
    /// </summary>
    [System.Serializable]
    public class ResourceNodeData
    {
        public int ResourceId;
        public string DisplayName;
        public Vector2Int Position;
        public int ChunkCoordX;
        public int ChunkCoordY;
        public int Amount;
        public bool Renewable;
        public int RequiredToolTier;
        public string[] ProductionTags;
    }
}
