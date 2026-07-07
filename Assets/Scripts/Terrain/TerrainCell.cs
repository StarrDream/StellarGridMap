namespace GridMap.Terrain
{
    public struct TerrainCell
    {
        public int x;
        public int y;
        public float height;
        public float moisture;
        public float temperature;
        public TerrainType terrainType;

        public TerrainCell(int x, int y, float height, float moisture, float temperature)
        {
            this.x = x;
            this.y = y;
            this.height = height;
            this.moisture = moisture;
            this.temperature = temperature;
            this.terrainType = TerrainType.Grass;
        }
    }
}
