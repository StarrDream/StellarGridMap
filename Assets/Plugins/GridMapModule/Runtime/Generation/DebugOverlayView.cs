using UnityEngine;
using GridMap.Terrain;
using GridMap.Module;

namespace GridMap.Generation
{
    /// <summary>
    /// 调试图覆盖层 — 文档 §13.1 Debug Overlay
    /// 运行时在 Game View 上叠加显示各种 Mask 数据。
    /// </summary>
    public class DebugOverlayView : MonoBehaviour
    {
        public enum DebugLayer
        {
            关闭,
            HeightMap,
            SlopeMap,
            WaterMask,
            WaterDistanceMap,
            BuildableMask,
            BiomeMap,
            ZoneSuitability,
            ResourceDensity,
            BuildingSuitability,
            ChunkBoundary,
        }

        [Header("调试设置")]
        public DebugLayer currentLayer = DebugLayer.关闭;
        public float opacity = 0.7f;

        [SerializeField] private TerrainGenerator terrainGen;
        private Texture2D overlayTexture;
        private bool textureDirty = true;

        void Awake()
        {
            // terrainGen is assigned via SerializedField in the editor.
            // Fallback for runtime-created overlays only.
            if (terrainGen == null)
                terrainGen = GetComponentInParent<GridMapSceneRefs>()?.terrainGenerator;
        }

        void Update()
        {
            if (currentLayer == DebugLayer.关闭) return;
            if (terrainGen == null || !terrainGen.IsGenerated) return;
            if (textureDirty || overlayTexture == null)
            {
                RebuildTexture();
                textureDirty = false;
            }
        }

        void OnGUI()
        {
            if (currentLayer == DebugLayer.关闭) return;
            if (overlayTexture == null) return;
            if (terrainGen == null) return;

            // 左下角显示调试图
            float size = 256f;
            float x = 10f;
            float y = Screen.height - size - 30f;

            var oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.DrawTexture(new Rect(x, y, size, size), overlayTexture);
            GUI.color = oldColor;

            // 标签
            GUI.Label(new Rect(x, y - 20, size, 20), currentLayer.ToString());
        }

        public void SetLayer(DebugLayer layer)
        {
            currentLayer = layer;
            textureDirty = true;
        }

        public void CycleLayer()
        {
            int next = ((int)currentLayer + 1) % 11;
            SetLayer((DebugLayer)next);
        }

        void RebuildTexture()
        {
            var ctx = terrainGen.Context;
            if (ctx == null) return;

            int w = ctx.Width;
            int h = ctx.Height;
            overlayTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            overlayTexture.filterMode = FilterMode.Point;
            var pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.black;
                    switch (currentLayer)
                    {
                        case DebugLayer.HeightMap:
                            float hv = ctx.HeightField.HeightMap[x, y];
                            c = new Color(hv, hv, hv);
                            break;
                        case DebugLayer.SlopeMap:
                            float sv = ctx.HeightField.SlopeMap[x, y];
                            c = new Color(sv, sv * 0.5f, 0);
                            break;
                        case DebugLayer.WaterMask:
                            c = ctx.Water.WaterMask[x, y]
                                ? new Color(0, 0.3f, 0.8f)
                                : new Color(0.9f, 0.9f, 0.9f);
                            break;
                        case DebugLayer.WaterDistanceMap:
                            float dv = Mathf.Clamp01(1f - ctx.Water.WaterDistanceMap[x, y] / 50f);
                            c = new Color(0, dv * 0.5f, dv);
                            break;
                        case DebugLayer.BuildableMask:
                            c = ctx.Masks.BuildableMask[x, y]
                                ? new Color(0.2f, 0.8f, 0.2f)
                                : new Color(0.5f, 0.2f, 0.2f);
                            break;
                        case DebugLayer.BiomeMap:
                            c = ctx.BiomeRegistry?.GetColor(ctx.HeightField.BiomeMap[x, y]) ?? Color.black;
                            break;
                        case DebugLayer.ZoneSuitability:
                            float r = ctx.Zones.ResidentialSuitability[x, y];
                            float g = ctx.Zones.AgricultureSuitability[x, y];
                            float b = ctx.Zones.IndustrialSuitability[x, y];
                            c = new Color(r, g, b);
                            break;
                        case DebugLayer.ResourceDensity:
                            float rv = ctx.Resources.ResourceDensityMap[x, y];
                            c = new Color(rv * 0.3f, rv, rv * 0.2f);
                            break;
                        case DebugLayer.BuildingSuitability:
                            float bv = ctx.Buildings.BuildingSuitability[x, y];
                            c = new Color(bv * 0.8f, bv * 0.6f, 0);
                            break;
                        case DebugLayer.ChunkBoundary:
                            // 显示 Chunk 边界
                            int chunkSize = ctx.Chunks?.ChunkSize ?? 32;
                            bool isBoundary = x % chunkSize == 0 || y % chunkSize == 0;
                            c = isBoundary
                                ? new Color(0.85f, 0.15f, 0.15f)
                                : ctx.BiomeRegistry?.GetColor(ctx.HeightField.BiomeMap[x, y]) ?? Color.green;
                            break;
                    }
                    pixels[y * w + x] = c;
                }
            }

            overlayTexture.SetPixels(pixels);
            overlayTexture.Apply();
        }
    }
}
