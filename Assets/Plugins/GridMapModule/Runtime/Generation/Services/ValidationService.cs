using UnityEngine;

namespace GridMap.Generation
{
    /// <summary>
    /// 阶段 16：验证报告与调试图导出 — 文档 §7.16
    /// 校验生成质量，输出 GenerationReport。
    /// </summary>
    public static class ValidationService
    {
        public static void Validate(WorldGenerationContext ctx)
        {
            var report = ctx.Report;
            var wm = ctx.Water;
            var masks = ctx.Masks;
            var hf = ctx.HeightField;

            report.WorldSeed = ctx.WorldSeed;
            report.Width = ctx.Width;
            report.Height = ctx.Height;
            report.SeaLevel = ctx.TerrainConfig.seaLevel;

            int waterCount = 0, buildableCount = 0, blockedCount = 0, riverCount = 0;
            for (int y = 0; y < ctx.Height; y++)
            {
                for (int x = 0; x < ctx.Width; x++)
                {
                    if (wm.WaterMask[x, y]) waterCount++;
                    if (masks.BuildableMask[x, y]) buildableCount++;
                    if (masks.BlockedMask[x, y]) blockedCount++;
                    if (wm.RiverMask[x, y]) riverCount++;
                }
            }

            report.TotalCells = ctx.Width * ctx.Height;
            report.WaterCells = waterCount;
            report.BuildableCells = buildableCount;
            report.BlockedCells = blockedCount;
            report.RiverCells = riverCount;
            report.WaterRatio = waterCount * 100f / report.TotalCells;
            report.BuildableRatio = buildableCount * 100f / report.TotalCells;

            // 文档 §7.16 必备校验
            float minBuildableRatio = 0.25f;
            if (report.BuildableRatio < minBuildableRatio)
                report.Warnings.Add($"可建造面积仅 {report.BuildableRatio:F1}%，低于建议最低 {minBuildableRatio * 100}%");

            // 出生点水源可达性
            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            int spawnWaterDist = wm.WaterDistanceMap[cx, cy];
            if (spawnWaterDist > 30)
                report.Warnings.Add($"出生点距水源 {spawnWaterDist} 格，可能过远");
            if (spawnWaterDist < 2)
                report.Warnings.Add("出生点紧邻水源，可能被洪水影响");

            // 河流连续性
            if (ctx.TerrainConfig.riverCount > 0 && hf.Rivers.Count == 0)
                report.Errors.Add("配置了河流但未生成任何河流");

            // ─── Milestone 2 校验 ───

            // 资源节点数量
            int resourceCount = ctx.Resources.Nodes.Count;
            if (resourceCount < 20)
                report.Warnings.Add($"资源节点仅 {resourceCount} 个，偏少");

            // 出生点附近资源可达性
            int nearbyResources = 0;
            int resourceRadius = 20;
            for (int y = Mathf.Max(0, cy - resourceRadius); y < Mathf.Min(ctx.Height, cy + resourceRadius); y++)
                for (int x = Mathf.Max(0, cx - resourceRadius); x < Mathf.Min(ctx.Width, cx + resourceRadius); x++)
                    if (ctx.Resources.ResourceDensityMap[x, y] > 0.3f) nearbyResources++;
            if (nearbyResources < 10)
                report.Warnings.Add($"出生区 {resourceRadius} 格内仅有 {nearbyResources} 个资源格");

            // 农业适宜区面积
            int agriCells = 0;
            for (int y = 0; y < ctx.Height; y++)
                for (int x = 0; x < ctx.Width; x++)
                    if (ctx.Zones.AgricultureSuitability[x, y] > 0.5f) agriCells++;
            float agriRatio = agriCells * 100f / report.TotalCells;
            if (agriRatio < 5f)
                report.Warnings.Add($"农业适宜区仅 {agriRatio:F1}%，可能不足");

            // ═══ 质量评分 ═══
            CalculateQualityScore(ctx);
        }

        /// <summary>计算生成质量评分 [0,100]</summary>
        private static void CalculateQualityScore(WorldGenerationContext ctx)
        {
            var report = ctx.Report;
            float score = 100f;

            // 可建造面积扣分
            if (report.BuildableRatio < 25f) score -= 20f;
            else if (report.BuildableRatio < 40f) score -= 10f;

            // 水域过少扣分
            if (report.WaterRatio < 3f) score -= 15f;

            // 资源不足扣分
            if (ctx.Resources.Nodes.Count < 20) score -= 15f;

            // 错误严重扣分
            score -= report.Errors.Count * 25f;
            score -= report.Warnings.Count * 5f;

            // 起始区水域检查
            int cx = ctx.Width / 2, cy = ctx.Height / 2;
            if (ctx.Water.WaterMask[cx, cy]) score -= 30f;

            // 河流断点检查
            if (ctx.HeightField.Rivers.Count == 0 && ctx.TerrainConfig.riverCount > 0)
                score -= 20f;

            score = Mathf.Clamp(score, 0f, 100f);
            report.QualityScore = score;
            report.QualityGrade = score >= 80 ? "A" : score >= 60 ? "B" : score >= 40 ? "C" : score >= 20 ? "D" : "F";
        }

        /// <summary>导出 Debug 纹理集 — 文档 §7.16</summary>
        public static DebugTextureSet ExportDebugTextures(WorldGenerationContext ctx)
        {
            var set = new DebugTextureSet();
            var hf = ctx.HeightField;
            var wm = ctx.Water;
            var masks = ctx.Masks;
            int w = ctx.Width, h = ctx.Height;

            // HeightMap
            set.HeightMap = CreateTexture(w, h, (x, y) =>
            {
                float v = hf.HeightMap[x, y];
                return new Color(v, v, v);
            });

            // SlopeMap
            set.SlopeMap = CreateTexture(w, h, (x, y) =>
            {
                float v = hf.SlopeMap[x, y];
                return new Color(v, v * 0.5f, 0);
            });

            // WaterMask
            set.WaterMask = CreateTexture(w, h, (x, y) =>
                wm.WaterMask[x, y] ? new Color(0, 0.3f, 0.8f) : new Color(0.9f, 0.9f, 0.9f));

            // WaterDistanceMap
            int maxDist = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    maxDist = Mathf.Max(maxDist, wm.WaterDistanceMap[x, y]);

            set.WaterDistanceMap = CreateTexture(w, h, (x, y) =>
            {
                float t = maxDist > 0 ? 1f - (float)wm.WaterDistanceMap[x, y] / maxDist : 0;
                return new Color(0, t * 0.5f, t);
            });

            // BuildableMask
            set.BuildableMask = CreateTexture(w, h, (x, y) =>
                masks.BuildableMask[x, y] ? new Color(0.2f, 0.8f, 0.2f) : new Color(0.5f, 0.2f, 0.2f));

            // BiomeMap
            set.BiomeMap = CreateTexture(w, h, (x, y) =>
            {
                if (ctx.BiomeRegistry == null) return Color.black;
                return ctx.BiomeRegistry.GetColor(hf.BiomeMap[x, y]);
            });

            // ZoneSuitability (住宅=红, 农业=绿, 工业=蓝)
            set.ZoneSuitability = CreateTexture(w, h, (x, y) =>
            {
                float r = ctx.Zones.ResidentialSuitability[x, y];
                float g = ctx.Zones.AgricultureSuitability[x, y];
                float b = ctx.Zones.IndustrialSuitability[x, y];
                return new Color(r, g, b);
            });

            // ResourceDensityMap
            set.ResourceDensityMap = CreateTexture(w, h, (x, y) =>
            {
                float v = ctx.Resources.ResourceDensityMap[x, y];
                return new Color(v * 0.3f, v, v * 0.2f);
            });

            // BuildingSuitability
            set.BuildingSuitability = CreateTexture(w, h, (x, y) =>
            {
                float v = ctx.Buildings.BuildingSuitability[x, y];
                return new Color(v * 0.8f, v * 0.6f, 0);
            });

            return set;
        }

        private static Texture2D CreateTexture(int w, int h, System.Func<int, int, Color> getColor)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = getColor(x, y);
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }

    /// <summary>调试纹理集 — 文档 §7.16</summary>
    public class DebugTextureSet
    {
        public Texture2D HeightMap;
        public Texture2D SlopeMap;
        public Texture2D WaterMask;
        public Texture2D WaterDistanceMap;
        public Texture2D BuildableMask;
        public Texture2D BiomeMap;
        // Milestone 2 新增
        public Texture2D ZoneSuitability;
        public Texture2D ResourceDensityMap;
        public Texture2D BuildingSuitability;
    }
}
