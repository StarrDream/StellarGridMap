using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// Chunk 数据模型 — 文档 §5.8 / §7.15
    /// 将世界划分为固定大小的 Chunk，每个 Chunk 存储高度/地貌/资源/建筑索引。
    /// 支持 Streaming 按需加载。
    /// </summary>
    public class ChunkModel
    {
        public readonly int ChunkSize;
        public readonly int ChunksX;
        public readonly int ChunksY;
        public readonly int WorldWidth;
        public readonly int WorldHeight;

        /// <summary>所有 Chunk 数据 [cx, cy]</summary>
        public readonly ChunkData[,] Chunks;

        /// <summary>Streaming 索引：Chunk 坐标 → 是否已加载</summary>
        public readonly bool[,] Loaded;

        /// <summary>Chunk 坐标 → 资源节点索引列表</summary>
        public readonly List<ResourceNodeData>[,] ResourceIndex;

        /// <summary>Chunk 坐标 → 建筑占位索引列表</summary>
        public readonly List<Vector2Int>[,] BuildingIndex;

        public ChunkModel(int worldWidth, int worldHeight, int chunkSize = 32)
        {
            ChunkSize = chunkSize;
            WorldWidth = worldWidth;
            WorldHeight = worldHeight;
            ChunksX = Mathf.CeilToInt(worldWidth / (float)chunkSize);
            ChunksY = Mathf.CeilToInt(worldHeight / (float)chunkSize);
            Chunks = new ChunkData[ChunksX, ChunksY];
            Loaded = new bool[ChunksX, ChunksY];
            ResourceIndex = new List<ResourceNodeData>[ChunksX, ChunksY];
            BuildingIndex = new List<Vector2Int>[ChunksX, ChunksY];

            for (int cy = 0; cy < ChunksY; cy++)
                for (int cx = 0; cx < ChunksX; cx++)
                {
                    Chunks[cx, cy] = new ChunkData(cx, cy, chunkSize, worldWidth, worldHeight);
                    ResourceIndex[cx, cy] = new List<ResourceNodeData>();
                    BuildingIndex[cx, cy] = new List<Vector2Int>();
                }
        }

        /// <summary>世界坐标 → Chunk 坐标</summary>
        public (int cx, int cy) WorldToChunk(int worldX, int worldY) =>
            (Mathf.Clamp(worldX / ChunkSize, 0, ChunksX - 1),
             Mathf.Clamp(worldY / ChunkSize, 0, ChunksY - 1));

        /// <summary>Chunk 坐标 → 世界起点坐标</summary>
        public (int startX, int startY) ChunkToWorld(int cx, int cy) =>
            (cx * ChunkSize, cy * ChunkSize);

        public int TotalChunks => ChunksX * ChunksY;
    }

    /// <summary>
    /// 单个 Chunk 的数据 — 文档 §5.8
    /// </summary>
    public class ChunkData
    {
        public readonly int ChunkX;
        public readonly int ChunkY;
        public readonly int StartX;
        public readonly int StartY;
        public readonly int Width;
        public readonly int Height;

        /// <summary>Chunk 内高度数据 [x, y]</summary>
        public readonly float[,] HeightMap;
        /// <summary>Chunk 内地貌 ID [x, y]</summary>
        public readonly int[,] BiomeMap;
        /// <summary>Chunk 内可建造掩码 [x, y]</summary>
        public readonly bool[,] BuildableMask;
        /// <summary>Chunk 内水域掩码 [x, y]</summary>
        public readonly bool[,] WaterMask;

        public ChunkData(int cx, int cy, int chunkSize, int worldW, int worldH)
        {
            ChunkX = cx;
            ChunkY = cy;
            StartX = cx * chunkSize;
            StartY = cy * chunkSize;
            Width = Mathf.Min(chunkSize, worldW - StartX);
            Height = Mathf.Min(chunkSize, worldH - StartY);
            HeightMap = new float[Width, Height];
            BiomeMap = new int[Width, Height];
            BuildableMask = new bool[Width, Height];
            WaterMask = new bool[Width, Height];
        }
    }
}
