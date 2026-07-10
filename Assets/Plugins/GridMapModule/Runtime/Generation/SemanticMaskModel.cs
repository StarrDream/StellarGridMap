namespace GridMap.Generation
{
    /// <summary>
    /// 语义 Mask 模型 — 文档 §5.3 / §7.8
    /// 统一生成供所有系统消费的世界语义数据。
    /// 后续系统必须读取此 Model，不允许重复各自判断基础地形规则。
    /// </summary>
    public class SemanticMaskModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>可建造掩码 (坡度足够、非水域、非阻挡区)</summary>
        public readonly bool[,] BuildableMask;

        /// <summary>阻挡掩码 (水域、极端坡度等不可建造区域)</summary>
        public readonly bool[,] BlockedMask;

        /// <summary>平整成本 [0,1]，0=已平整，1=需大量平整</summary>
        public readonly float[,] FlattenCostMap;

        /// <summary>导航候选 (可通行区域)</summary>
        public readonly bool[,] NavigationCandidateMask;

        /// <summary>起始区域掩码 (出生点安全区)</summary>
        public readonly bool[,] StartAreaMask;

        public SemanticMaskModel(int width, int height)
        {
            Width = width;
            Height = height;
            BuildableMask = new bool[width, height];
            BlockedMask = new bool[width, height];
            FlattenCostMap = new float[width, height];
            NavigationCandidateMask = new bool[width, height];
            StartAreaMask = new bool[width, height];
        }
    }
}
