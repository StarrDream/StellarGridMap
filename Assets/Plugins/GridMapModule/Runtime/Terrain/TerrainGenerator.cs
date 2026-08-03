using System.Collections.Generic;
using UnityEngine;
using GridMap.Generation;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.Module.Data;

namespace GridMap.Terrain
{
    /// <summary>
    /// 地形生成器 — 按文档管线执行 16 阶段生成。
    /// 内部使用 WorldGenerationContext + Service 架构 (MSV)。
    /// 对外保持原有 API 兼容，新增 Mask 查询接口。
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private BiomeRegistrySO biomeRegistry;
        [SerializeField] private ResourceNodeSO[] resourceConfigs;
        [SerializeField] private BuildingDataSO[] buildingConfigs;

        private WorldGenerationContext _ctx;
        private TerrainCell[,] grid;
        private int cachedWidth;
        private int cachedHeight;

        // ─── 公开属性 ───

        public int Width => cachedWidth;
        public int Height => cachedHeight;
        public TerrainCell[,] Grid => grid;
        public float[,] HeightMap => _ctx?.HeightField.HeightMap;
        public float[,] MoistureMap => _ctx?.HeightField.MoistureMap;
        public float[,] SlopeMap => _ctx?.HeightField.SlopeMap;
        public int[,] BiomeMap => _ctx?.HeightField.BiomeMap;
        public bool IsGenerated => grid != null;
        public TerrainDataSO Data => terrainData;
        public BiomeRegistrySO BiomeRegistry => biomeRegistry;
        public List<List<Vector2Int>> Rivers => _ctx?.HeightField.Rivers;

        // ─── 新增 Mask 属性 (文档 §7.8) ───

        public bool[,] WaterMask => _ctx?.Water.WaterMask;
        public bool[,] RiverMask => _ctx?.Water.RiverMask;
        public int[,] WaterDistanceMap => _ctx?.Water.WaterDistanceMap;
        public bool[,] BuildableMask => _ctx?.Masks.BuildableMask;
        public bool[,] BlockedMask => _ctx?.Masks.BlockedMask;
        public float[,] FlattenCostMap => _ctx?.Masks.FlattenCostMap;
        public WorldGenerationContext Context => _ctx;
        public GenerationReportModel Report => _ctx?.Report;

        // ─── Milestone 2 属性 ───

        public ZoneModel Zones => _ctx?.Zones;
        public ResourceModel Resources => _ctx?.Resources;
        public BuildingModel Buildings => _ctx?.Buildings;
        public float GetZoneSuitability(int x, int y, ZoneType zoneType) =>
            InBounds(x, y) ? zoneType switch
            {
                ZoneType.Residential => _ctx.Zones.ResidentialSuitability[x, y],
                ZoneType.Agriculture => _ctx.Zones.AgricultureSuitability[x, y],
                ZoneType.Industrial => _ctx.Zones.IndustrialSuitability[x, y],
                ZoneType.Storage => _ctx.Zones.StorageSuitability[x, y],
                ZoneType.Expansion => _ctx.Zones.ExpansionScore[x, y],
                _ => 0f
            } : 0f;
        public PlacementResult CheckBuildingPlacement(BuildingDataSO building, Vector2Int pos, bool rotated) =>
            BuildingRuleService.CheckPlacement(_ctx, building, pos, rotated);

        // ─── Milestone 3 属性 ───

        public ChunkModel Chunks => _ctx?.Chunks;
        public RuntimeModificationLayer RuntimeMod => _ctx?.RuntimeMod;

        /// <summary>获取 Chunk 数据</summary>
        public ChunkData GetChunk(int cx, int cy) =>
            _ctx?.Chunks != null && cx >= 0 && cx < _ctx.Chunks.ChunksX && cy >= 0 && cy < _ctx.Chunks.ChunksY
                ? _ctx.Chunks.Chunks[cx, cy] : null;

        /// <summary>获取包含指定世界坐标的 Chunk</summary>
        public ChunkData GetChunkAtWorld(int worldX, int worldY)
        {
            if (_ctx?.Chunks == null) return null;
            var (cx, cy) = _ctx.Chunks.WorldToChunk(worldX, worldY);
            return _ctx.Chunks.Chunks[cx, cy];
        }

        /// <summary>保存运行时修改到存档文件 — 文档 §9.3</summary>
        public void SaveRuntimeState()
        {
            if (_ctx == null) return;
            var patch = SavePatchLayer.FromRuntime(_ctx.RuntimeMod, _ctx.Width, _ctx.Height, _ctx.WorldSeed);
            patch.SaveToFile();
        }

        /// <summary>从存档文件加载运行时修改 — 文档 §9.3</summary>
        public bool LoadRuntimeState()
        {
            if (!SavePatchLayer.HasSaveFile()) return false;
            var patch = SavePatchLayer.LoadFromFile();
            if (patch == null) return false;
            // 恢复到 RuntimeMod
            var loaded = patch.ToRuntime();
            _ctx.RuntimeMod.Clear();
            foreach (var kvp in loaded.RemovedResources) _ctx.RuntimeMod.RemoveResource(kvp.Key, kvp.Value);
            foreach (var kvp in loaded.PlacedBuildings) _ctx.RuntimeMod.PlaceBuilding(kvp.Key, kvp.Value.BuildingId, kvp.Value.CategoryId, kvp.Value.Size);
            foreach (var kvp in loaded.HeightModifications) _ctx.RuntimeMod.ModifyHeight(kvp.Key, kvp.Value);
            foreach (var pos in loaded.RoadCells) _ctx.RuntimeMod.AddRoad(pos);
            return true;
        }

        // ─── 生成管线 ───
        ///
        /// ═══ 地形 ═══
        /// 01-02 WorldGenerationContext      上下文 + 模型分配 + Seed 分配
        ///                                   StartPosition + StartAreaMask
        /// 03    HeightMapService            地形噪声
        ///                                   → HeightMap
        ///                                   → MoistureMap
        ///                                   职责：只管高度和湿度，不产生水，不输出最终坡度
        ///
        /// ═══ 水系统 ═══
        /// 05    WaterService                两个子管线：
        ///        ├─ 陆地为主：
        ///        │    StartAreaMask 起始区保护 / 软平整（不规则形状）
        ///        │    填平噪声凹陷 / Sink Resolve（先清理地形）
        ///        │    LakeService 湖泊雕刻
        ///        │    → LakeMask
        ///        │    RiverGenerator 河流雕刻 / 扩展
        ///        │    → RiverMask
        ///        │    WaterMask = LakeMask | RiverMask
        ///        │
        ///        └─ 水域为主：
        ///             噪声排序
        ///             → 陆地 / 水域分割
        ///             → StartAreaMask 强制陆地
        ///             → 可选河流
        ///        BFS / Distance Transform
        ///        → WaterDistanceMap
        ///
        /// ═══ 分析 ═══
        /// 06    BuildableAnalysisService    基于最终 HeightMap + WaterMask
        ///                                   → SlopeMap
        ///                                   → BuildableMask
        ///                                   → BlockedMask
        ///                                   → FlattenCostMap 可选
        /// 10    BiomeAssignmentService      基于 HeightMap + MoistureMap + WaterDistanceMap + SlopeMap
        ///                                   → BiomeMap
        ///                                   WaterMask 强制覆盖为水体 Biome
        ///
        /// ═══ 经营 ═══
        /// 11a   ResourceScatterService.GenerateDensityMaps
        ///                                   基于 BiomeMap + BuildableMask + WaterDistanceMap
        ///                                   → ResourceDensityMap
        ///                                   → ForestDensityMap
        ///                                   → OrePotentialMap
        ///                                   → FertilityMap
        /// 09    ZoneSuitabilityService      基于 BuildableMask + WaterDistanceMap + BiomeMap + ResourceDensityMap
        ///                                   → ResidentialSuitabilityMap
        ///                                   → AgricultureSuitabilityMap
        ///                                   → IndustrialSuitabilityMap
        ///                                   → StorageSuitabilityMap
        /// 11b   ResourceScatterService.ScatterNodes
        ///                                   基于 ResourceDensityMap + ZoneSuitabilityMap + BlockedMask
        ///                                   → ResourceNodeData
        /// 13    BuildingRuleService         基于 BuildableMask + ZoneSuitabilityMap + WaterDistanceMap + BlockedMask
        ///                                   → BuildingSuitabilityMap
        ///                                   → PlacementRuleTable
        ///                                   → CanPlace 校验能力
        ///
        /// ═══ 运行时 ═══
        /// 15    ChunkBuildService           → TerrainCell Grid
        ///                                   → ChunkData
        ///                                   → Chunk 边界检查
        ///                                   → ResourceNode 索引
        ///                                   → BuildingSuitability 索引
        /// 16    ValidationService           → ValidationReport
        ///                                   → DebugTextureSet
        ///                                   → 质量评分
        ///
        /// ═══ 输出 ═══
        ///       TerrainCell Grid
        ///       ChunkData
        ///       ResourceNodeData
        ///       BuildingRuleData
        ///       ValidationReport
        ///       DebugTextureSet
        ///

        public void Generate()
        {
            if (terrainData == null)
            {
                Debug.LogError("[TerrainGenerator] terrainData is not assigned!");
                return;
            }

            // ═══ 阶段 01-02：创建上下文 + Seed 分配 ═══
            _ctx = new WorldGenerationContext(terrainData, biomeRegistry,
                resourceConfigs, buildingConfigs);
            cachedWidth = _ctx.Width;
            cachedHeight = _ctx.Height;

            // ═══ 阶段 03：地形噪声 ═══
            HeightMapService.Generate(_ctx);
            // → HeightMap, MoistureMap (不产生水，不输出 SlopeMap)

            // ═══ 阶段 05：水系统 ═══
            WaterService.Generate(_ctx);
            // → WaterMask, RiverMask, LakeMask, WaterDistanceMap

            // ═══ 阶段 06：可建造性分析 ═══
            BuildableAnalysisService.Generate(_ctx);
            // → SlopeMap (基于最终 HeightMap) + BuildableMask, BlockedMask, FlattenCostMap

            // ═══ 阶段 10：地貌分配 ═══
            BiomeAssignmentService.Generate(_ctx);
            // → BiomeMap (WaterMask 强制覆盖为水体 Biome)

            // ═══ 阶段 11a：资源密度图 ═══
            ResourceScatterService.GenerateDensityMaps(_ctx);
            // → ResourceDensityMap, ForestDensity, OrePotential, Fertility

            // ═══ 阶段 09：经营区域适宜性 ═══
            ZoneSuitabilityService.Generate(_ctx);
            // → Residential/Aggriculture/Industrial/Storage SuitabilityMap

            // ═══ 阶段 11b：资源节点散布 ═══
            ResourceScatterService.ScatterNodes(_ctx);
            // → ResourceNodeData

            // ═══ 阶段 13：建筑规则 ═══
            BuildingRuleService.Generate(_ctx);
            // → BuildingSuitabilityMap + PlacementRuleTable + CanPlace

            // ═══ 阶段 15：Chunk 构建 ═══
            ChunkBuildService.Generate(_ctx);
            // → ChunkData + 边界检查 + 资源索引 + 建筑索引

            // ═══ 阶段 16：验证报告 ═══
            ValidationService.Validate(_ctx);
            // → ValidationReport + DebugTextureSet + 质量评分

            // ═══ 输出：TerrainCell Grid ═══
            grid = new TerrainCell[cachedWidth, cachedHeight];
            for (int y = 0; y < cachedHeight; y++)
                for (int x = 0; x < cachedWidth; x++)
                    grid[x, y] = new TerrainCell
                    {
                        x = x, y = y,
                        height = _ctx.HeightField.HeightMap[x, y],
                        moisture = _ctx.HeightField.MoistureMap[x, y],
                        biomeId = _ctx.HeightField.BiomeMap[x, y]
                    };

            Debug.Log($"[TerrainGenerator] {cachedWidth}x{cachedHeight} | " +
                      $"Water:{_ctx.Report.WaterRatio:F1}% Build:{_ctx.Report.BuildableRatio:F1}% " +
                      $"Rivers:{_ctx.HeightField.Rivers.Count} Resources:{_ctx.Resources.Nodes.Count}");
        }

        public void Regenerate(TerrainPreset preset, MapSize mapSize, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.mapSize = mapSize;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        public void Regenerate(TerrainPreset preset, int newSeed)
        {
            if (terrainData == null) return;
            terrainData.ApplyPreset(preset);
            terrainData.seed = newSeed;
            Generate();
        }

        // ─── Mask 查询 API (文档 §7.8 语义 Mask) ───

        public float GetSlope(int x, int y) =>
            InBounds(x, y) ? _ctx.HeightField.SlopeMap[x, y] : 1f;

        public int GetWaterDistance(int x, int y) =>
            InBounds(x, y) ? _ctx.Water.WaterDistanceMap[x, y] : int.MaxValue;

        public bool IsBuildableCell(int x, int y) =>
            InBounds(x, y) && _ctx.Masks.BuildableMask[x, y];

        public bool IsBlocked(int x, int y) =>
            InBounds(x, y) && _ctx.Masks.BlockedMask[x, y];

        public float GetFlattenCost(int x, int y) =>
            InBounds(x, y) ? _ctx.Masks.FlattenCostMap[x, y] : 1f;

        // ─── 兼容 API ───

        public int GetBiomeId(int x, int y) => InBounds(x, y) ? grid[x, y].biomeId : 0;
        public TerrainCell GetCell(int x, int y) => InBounds(x, y) ? grid[x, y] : default;
        public float GetHeight(int x, int y) => InBounds(x, y) ? _ctx.HeightField.HeightMap[x, y] : 0f;

        public bool IsBuildable(int x, int y, int[] allowedBiomes)
        {
            int id = GetBiomeId(x, y);
            return BiomeRegistrySO.Contains(id, allowedBiomes);
        }

        public bool IsWater(int x, int y)
        {
            int id = GetBiomeId(x, y);
            if (biomeRegistry != null) return biomeRegistry.IsWater(id);
            return false;
        }

        public int GetPathfindingCost(int x, int y)
        {
            if (!InBounds(x, y)) return 255;
            int id = grid[x, y].biomeId;
            if (biomeRegistry != null) return biomeRegistry.GetPathCost(id);
            return 255;
        }

        public bool IsWalkable(int x, int y) => GetPathfindingCost(x, y) < 255;

        // ─── 公共设置 API (替代反射) ───

        public void SetTerrainData(TerrainDataSO data) { terrainData = data; }
        public void SetBiomeRegistry(BiomeRegistrySO registry) { biomeRegistry = registry; }
        public void SetResourceConfigs(ResourceNodeSO[] configs) { resourceConfigs = configs; }
        public void SetBuildingConfigs(BuildingDataSO[] configs) { buildingConfigs = configs; }

        /// <summary>从 MapDataSO 恢复地形数据 (存档加载)</summary>
        public void LoadFromMapData(MapDataSO data)
        {
            if (data == null || !data.HasData) return;
            _ctx = new WorldGenerationContext(
                terrainData ?? ScriptableObject.CreateInstance<TerrainDataSO>(),
                biomeRegistry);
            cachedWidth = data.width;
            cachedHeight = data.height;
            var hm = data.HeightMap;
            var mm = data.MoistureMap;
            var types = data.TerrainTypes;
            grid = new TerrainCell[cachedWidth, cachedHeight];
            for (int y = 0; y < cachedHeight; y++)
                for (int x = 0; x < cachedWidth; x++)
                {
                    grid[x, y] = new TerrainCell
                    {
                        x = x, y = y,
                        height = hm != null ? hm[x, y] : 0f,
                        moisture = mm != null ? mm[x, y] : 0f,
                        biomeId = types != null ? types[x, y] : 0
                    };
                    if (hm != null) _ctx.HeightField.HeightMap[x, y] = hm[x, y];
                    if (mm != null) _ctx.HeightField.MoistureMap[x, y] = mm[x, y];
                    if (types != null) _ctx.HeightField.BiomeMap[x, y] = types[x, y];
                }
        }

        // ─── 编辑 API ───

        public void ModifyHeight(int x, int y, float delta)
        {
            if (!InBounds(x, y)) return;
            _ctx.HeightField.HeightMap[x, y] = Mathf.Clamp01(_ctx.HeightField.HeightMap[x, y] + delta);
            UpdateCell(x, y);
        }

        public void SetHeight(int x, int y, float height)
        {
            if (!InBounds(x, y)) return;
            _ctx.HeightField.HeightMap[x, y] = Mathf.Clamp01(height);
            UpdateCell(x, y);
        }

        public void FlattenTowards(int x, int y, float targetHeight, float lerp)
        {
            if (!InBounds(x, y)) return;
            _ctx.HeightField.HeightMap[x, y] = Mathf.Lerp(_ctx.HeightField.HeightMap[x, y], targetHeight, lerp);
            UpdateCell(x, y);
        }

        public void SmoothCell(int x, int y, float lerp)
        {
            if (!InBounds(x, y)) return;
            float avg = 0f; int count = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    if (InBounds(x + dx, y + dy)) { avg += _ctx.HeightField.HeightMap[x + dx, y + dy]; count++; }
                }
            if (count > 0)
            {
                avg /= count;
                _ctx.HeightField.HeightMap[x, y] = Mathf.Lerp(_ctx.HeightField.HeightMap[x, y], avg, lerp);
                UpdateCell(x, y);
            }
        }

        public void FloodCell(int x, int y)
        {
            if (!InBounds(x, y)) return;
            _ctx.HeightField.HeightMap[x, y] = terrainData.seaLevel - 0.05f;
            UpdateCell(x, y);
        }

        private void UpdateCell(int x, int y)
        {
            float elevation = _ctx.HeightField.HeightMap[x, y];
            float moisture = _ctx.HeightField.MoistureMap[x, y];
            int biomeId = biomeRegistry != null
                ? biomeRegistry.DetermineBiome(elevation, moisture)
                : 0;
            grid[x, y] = new TerrainCell { x = x, y = y, height = elevation, moisture = moisture, biomeId = biomeId };
        }

        public bool InBounds(int x, int y) => grid != null && x >= 0 && x < cachedWidth && y >= 0 && y < cachedHeight;
    }
}
