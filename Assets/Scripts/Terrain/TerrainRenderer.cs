using UnityEngine;
using UnityEngine.Tilemaps;

namespace GridMap.Terrain
{
    /// <summary>
    /// Renders TerrainCell data onto a Unity Tilemap using procedurally generated colored tiles.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class TerrainRenderer : MonoBehaviour
    {
        private Tilemap tilemap;
        private Tile[] terrainTiles;

        // Colors for each terrain type, indexed by (int)TerrainType
        private static readonly Color[] TerrainColors =
        {
            new Color(0.12f, 0.22f, 0.50f), // DeepWater
            new Color(0.22f, 0.40f, 0.70f), // ShallowWater
            new Color(0.85f, 0.80f, 0.55f), // Sand
            new Color(0.38f, 0.66f, 0.32f), // Grass
            new Color(0.22f, 0.52f, 0.22f), // Forest
            new Color(0.14f, 0.38f, 0.16f), // DenseForest
            new Color(0.48f, 0.44f, 0.38f), // Rock
            new Color(0.93f, 0.94f, 0.97f)  // Snow
        };

        private void Awake()
        {
            tilemap = GetComponent<Tilemap>();
            EnsureTilesCreated();
        }

        public void RenderTerrain(TerrainCell[,] grid, int width, int height)
        {
            if (tilemap == null)
                tilemap = GetComponent<Tilemap>();

            EnsureTilesCreated();
            tilemap.ClearAllTiles();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = (int)grid[x, y].terrainType;
                    if (index >= 0 && index < terrainTiles.Length)
                        tilemap.SetTile(new Vector3Int(x, y, 0), terrainTiles[index]);
                }
            }

            tilemap.RefreshAllTiles();
            Debug.Log($"[TerrainRenderer] Rendered {width}x{height} tiles.");
        }

        public void Clear()
        {
            if (tilemap != null)
                tilemap.ClearAllTiles();
        }

        public Color GetTerrainColor(TerrainType type)
        {
            int idx = (int)type;
            return (idx >= 0 && idx < TerrainColors.Length) ? TerrainColors[idx] : Color.white;
        }

        private void EnsureTilesCreated()
        {
            if (terrainTiles != null && terrainTiles.Length > 0) return;

            // Create a shared white square texture for all tiles
            const int texSize = 16;
            Texture2D texture = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[texSize * texSize];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Sprite sharedSprite = Sprite.Create(texture,
                new Rect(0, 0, texSize, texSize),
                new Vector2(0.5f, 0.5f),
                texSize);

            terrainTiles = new Tile[TerrainColors.Length];
            for (int i = 0; i < TerrainColors.Length; i++)
            {
                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sharedSprite;
                tile.color = TerrainColors[i];
                tile.flags = TileFlags.None;
                terrainTiles[i] = tile;
            }
        }
    }
}
