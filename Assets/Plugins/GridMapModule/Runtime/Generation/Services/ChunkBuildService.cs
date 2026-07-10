using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 15：导航/碰撞/Chunk数据构建 — 文档 §7.15
    /// 将世界数据分块存储，构建 Streaming 索引。
    /// </summary>
    public static class ChunkBuildService
    {
        public static void Generate(WorldGenerationContext ctx, int chunkSize = 32)
        {
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;

            var chunkModel = new ChunkModel(ctx.Width, ctx.Height, chunkSize);

            // 填充每个 Chunk 的高度/地貌/掩码数据
            for (int cy = 0; cy < chunkModel.ChunksY; cy++)
            {
                for (int cx = 0; cx < chunkModel.ChunksX; cx++)
                {
                    var chunk = chunkModel.Chunks[cx, cy];
                    for (int ly = 0; ly < chunk.Height; ly++)
                    {
                        for (int lx = 0; lx < chunk.Width; lx++)
                        {
                            int wx = chunk.StartX + lx;
                            int wy = chunk.StartY + ly;
                            chunk.HeightMap[lx, ly] = hf.HeightMap[wx, wy];
                            chunk.BiomeMap[lx, ly] = hf.BiomeMap[wx, wy];
                            chunk.BuildableMask[lx, ly] = masks.BuildableMask[wx, wy];
                            chunk.WaterMask[lx, ly] = wm.WaterMask[wx, wy];
                        }
                    }
                }
            }

            // 构建资源节点索引（按 Chunk 分组）
            foreach (var node in ctx.Resources.Nodes)
            {
                var (cx, cy) = chunkModel.WorldToChunk(node.Position.x, node.Position.y);
                chunkModel.ResourceIndex[cx, cy].Add(node);
            }

            // 构建建筑适宜性索引（按 Chunk 分组，记录适宜性 > 0.5 的格子）
            var bm = ctx.Buildings;
            if (bm != null)
            {
                for (int y = 0; y < ctx.Height; y++)
                    for (int x = 0; x < ctx.Width; x++)
                    {
                        if (bm.BuildingSuitability[x, y] > 0.5f)
                        {
                            var (cx, cy) = chunkModel.WorldToChunk(x, y);
                            chunkModel.BuildingIndex[cx, cy].Add(new Vector2Int(x, y));
                        }
                    }
            }

            ctx.Chunks = chunkModel;

            // 边界高度裂缝检查 — 文档 §7.16
            ValidateChunkBoundaries(ctx);

            ctx.Report.ChunkCount = chunkModel.TotalChunks;
            ctx.Report.ChunkSize = chunkSize;
        }

        /// <summary>检查 Chunk 边界是否有高度裂缝 — 文档 §7.16</summary>
        private static void ValidateChunkBoundaries(WorldGenerationContext ctx)
        {
            var chunkModel = ctx.Chunks;
            if (chunkModel == null) return;

            int boundaryErrors = 0;
            var hf = ctx.HeightField;

            // 检查相邻 Chunk 边界处的高度一致性
            for (int cy = 0; cy < chunkModel.ChunksY; cy++)
            {
                for (int cx = 0; cx < chunkModel.ChunksX; cx++)
                {
                    // 右边界
                    if (cx < chunkModel.ChunksX - 1)
                    {
                        int bx = (cx + 1) * chunkModel.ChunkSize;
                        for (int y = 0; y < chunkModel.ChunkSize; y++)
                        {
                            int wy = cy * chunkModel.ChunkSize + y;
                            if (wy >= ctx.Height) continue;
                            float left = hf.HeightMap[bx - 1, wy];
                            float right = hf.HeightMap[bx, wy];
                            if (Mathf.Abs(left - right) > 0.3f)
                                boundaryErrors++;
                        }
                    }
                    // 下边界
                    if (cy < chunkModel.ChunksY - 1)
                    {
                        int by = (cy + 1) * chunkModel.ChunkSize;
                        for (int x = 0; x < chunkModel.ChunkSize; x++)
                        {
                            int wx = cx * chunkModel.ChunkSize + x;
                            if (wx >= ctx.Width) continue;
                            float top = hf.HeightMap[wx, by - 1];
                            float bottom = hf.HeightMap[wx, by];
                            if (Mathf.Abs(top - bottom) > 0.3f)
                                boundaryErrors++;
                        }
                    }
                }
            }

            if (boundaryErrors > 0)
                ctx.Report.Warnings.Add("Chunk 边界高度差异: " + boundaryErrors + " 处");
        }
    }
}
