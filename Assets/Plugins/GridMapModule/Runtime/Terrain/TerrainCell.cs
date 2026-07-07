namespace GridMap.Terrain
{
    public struct TerrainCell
    {
        public int x;
        public int y;
        public float height;
        public float moisture;
        public int biomeId;  // 地貌 ID，对应 BiomeRegistrySO 中的 BiomeDefSO.id
    }
}
