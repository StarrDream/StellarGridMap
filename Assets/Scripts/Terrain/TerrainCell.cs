using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    public struct TerrainCell
    {
        public int x;
        public int y;
        public float height;
        public float moisture;
        public TerrainType terrainType;
    }
}
