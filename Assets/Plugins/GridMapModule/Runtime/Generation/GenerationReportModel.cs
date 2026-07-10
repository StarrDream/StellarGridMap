using System.Collections.Generic;
using System.Text;

namespace GridMap.Generation
{
    /// <summary>
    /// 生成报告模型 — 文档 §7.16
    /// 记录生成过程中的关键数据和验证结果。
    /// </summary>
    public class GenerationReportModel
    {
        public int WorldSeed;
        public int Width;
        public int Height;
        public string PresetName = "";
        public float SeaLevel;

        // 统计数据
        public int TotalCells;
        public int WaterCells;
        public int BuildableCells;
        public int BlockedCells;
        public int RiverCells;
        public float BuildableRatio;
        public float WaterRatio;

        // Chunk 数据
        public int ChunkCount;
        public int ChunkSize;

        // 验证结果
        public readonly List<string> Warnings = new();
        public readonly List<string> Errors = new();

        // 质量评分 [0,100]
        public float QualityScore;
        public string QualityGrade;

        public bool HasErrors => Errors.Count > 0;
        public bool HasWarnings => Warnings.Count > 0;

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== Generation Report ===");
            sb.AppendLine($"Seed: {WorldSeed}, Size: {Width}x{Height}, Preset: {PresetName}");
            sb.AppendLine($"SeaLevel: {SeaLevel:F2}");
            sb.AppendLine($"Water: {WaterCells} ({WaterRatio:F1}%)");
            sb.AppendLine($"Buildable: {BuildableCells} ({BuildableRatio:F1}%)");
            sb.AppendLine($"Blocked: {BlockedCells}");
            sb.AppendLine($"River cells: {RiverCells}");
            if (QualityScore > 0)
            {
                sb.AppendLine($"Quality Score: {QualityScore:F1}/100 ({QualityGrade})");
            }
            if (Warnings.Count > 0)
            {
                sb.AppendLine($"Warnings ({Warnings.Count}):");
                foreach (var w in Warnings) sb.AppendLine($"  ⚠ {w}");
            }
            if (Errors.Count > 0)
            {
                sb.AppendLine($"Errors ({Errors.Count}):");
                foreach (var e in Errors) sb.AppendLine($"  ❌ {e}");
            }
            if (!HasErrors && !HasWarnings)
                sb.AppendLine("✅ All validations passed");
            return sb.ToString();
        }
    }
}
