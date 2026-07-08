namespace GridMap.Generation
{
    /// <summary>
    /// 高度场数据模型 — 文档 §5.1
    /// 纯数据存储，不承载业务逻辑。
    /// </summary>
    public class HeightFieldModel
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>归一化高程 [0,1]</summary>
        public readonly float[,] HeightMap;

        /// <summary>湿度 [0,1]</summary>
        public readonly float[,] MoistureMap;

        /// <summary>坡度 [0,1]，0=完全平坦，1=垂直</summary>
        public readonly float[,] SlopeMap;

        /// <summary>地貌 ID</summary>
        public readonly int[,] BiomeMap;

        /// <summary>河流路径</summary>
        public System.Collections.Generic.List<System.Collections.Generic.List<UnityEngine.Vector2Int>> Rivers;

        public HeightFieldModel(int width, int height)
        {
            Width = width;
            Height = height;
            HeightMap = new float[width, height];
            MoistureMap = new float[width, height];
            SlopeMap = new float[width, height];
            BiomeMap = new int[width, height];
            Rivers = new();
        }
    }
}
