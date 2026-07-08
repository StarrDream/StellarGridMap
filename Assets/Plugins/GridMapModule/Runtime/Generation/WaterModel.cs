namespace GridMap.Generation
{
    /// <summary>
    /// 水体数据模型 — 文档 §5.2
    /// 包含水面掩码、河流掩码、水距图。
    /// </summary>
    public class WaterModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>是否水域 (河流+湖泊+海洋)</summary>
        public readonly bool[,] WaterMask;

        /// <summary>是否河流</summary>
        public readonly bool[,] RiverMask;

        /// <summary>是否湖泊/池塘</summary>
        public readonly bool[,] LakeMask;

        /// <summary>距最近水源的格距 (0=在水里, 大=远离水源)</summary>
        public readonly int[,] WaterDistanceMap;

        public WaterModel(int width, int height)
        {
            Width = width;
            Height = height;
            WaterMask = new bool[width, height];
            RiverMask = new bool[width, height];
            LakeMask = new bool[width, height];
            WaterDistanceMap = new int[width, height];
        }
    }
}
