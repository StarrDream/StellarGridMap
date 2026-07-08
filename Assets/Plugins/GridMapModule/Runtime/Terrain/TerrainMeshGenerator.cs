using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class TerrainMeshGenerator : MonoBehaviour
    {
        [Header("Height Settings")]
        public float heightScale = 18f;
        [Range(0f, 1f)]
        [Tooltip("归一化海平面 (0-1)，水面高度 = seaLevel * heightScale")]
        public float seaLevel = 0.22f;

        [Header("Water")]
        public Color deepWaterColor = new Color(0.08f, 0.18f, 0.42f, 0.82f);
        public Color shallowWaterColor = new Color(0.20f, 0.40f, 0.65f, 0.70f);

        [Header("网格设置")]
        public GridDisplayMode gridDisplayMode = GridDisplayMode.Off;
        public Color gridLineColor = new Color(0.85f, 0.15f, 0.15f, 0.6f);
        public float gridLineThickness = 0.02f;

        // Backwards compat
        public bool showGrid { get => gridDisplayMode != GridDisplayMode.Off; set => gridDisplayMode = value ? GridDisplayMode.Full : GridDisplayMode.Off; }

        [Header("引用")]
        [SerializeField] private BiomeRegistrySO biomeRegistry;

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private MeshCollider meshCollider;
        private GameObject waterPlane;
        private Texture2D terrainTexture;
        private Dictionary<int, Texture2D> biomeTextures;
        private TerrainCell[,] cachedGrid;
        private int cachedWidth;
        private int cachedHeight;
        private GridLineOverlay gridOverlay;

        public const float CellSize = 1f;

        void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (meshCollider == null) meshCollider = GetComponent<MeshCollider>();
        }

        void Update()
        {
            if (waterPlane != null)
            {
                float waterY = seaLevel * heightScale;
                float wave = Mathf.Sin(Time.time * 1.2f) * 0.06f + Mathf.Sin(Time.time * 2.3f) * 0.03f;
                waterPlane.transform.localPosition = new Vector3(
                    waterPlane.transform.localPosition.x,
                    waterY - 0.1f + wave,
                    waterPlane.transform.localPosition.z);
            }
        }

        public void ToggleGrid()
        {
            gridDisplayMode = gridDisplayMode == GridDisplayMode.Off ? GridDisplayMode.Full : GridDisplayMode.Off;
            if (gridOverlay != null)
                gridOverlay.SetDisplayMode(gridDisplayMode);
        }

        /// <summary>建造/编辑时更新局部网格位置</summary>
        public void UpdateLocalGrid(Vector2Int center)
        {
            if (gridOverlay != null)
                gridOverlay.UpdateLocal(center);
        }

        public void GenerateMesh(TerrainCell[,] grid, int width, int height, int seed)
        {
            if (grid == null) return;
            EnsureComponents();
            cachedGrid = grid;
            cachedWidth = width;
            cachedHeight = height;

            if (biomeTextures == null || biomeTextures.Count == 0)
            {
                if (biomeRegistry != null)
                    biomeTextures = TerrainTextureGenerator.GenerateBiomeTextures(biomeRegistry, seed);
                else
                    biomeTextures = TerrainTextureGenerator.GenerateBiomeTexturesDict(seed);
            }

            RebuildMeshGeometry();
            RebuildTexture();
            CreateWaterPlane(width, height);
            BuildGridOverlay();
            Debug.Log($"[TerrainMeshGenerator] 3D mesh: {width}x{height}.");
        }

        private void BuildGridOverlay()
        {
            if (gridOverlay == null)
                gridOverlay = gameObject.GetComponent<GridLineOverlay>();
            if (gridOverlay == null)
                gridOverlay = gameObject.AddComponent<GridLineOverlay>();
            gridOverlay.lineColor = gridLineColor;
            gridOverlay.lineHalfWidth = gridLineThickness;
            gridOverlay.displayMode = gridDisplayMode;
            int vertCountX = cachedWidth + 1;
            Vector3[] terrainVerts = meshFilter.sharedMesh?.vertices;
            if (terrainVerts != null)
                gridOverlay.Build(cachedWidth, cachedHeight, transform, terrainVerts, vertCountX);
            gridOverlay.SetDisplayMode(gridDisplayMode);
        }

        private void RebuildMeshGeometry()
        {
            int vertCountX = cachedWidth + 1;
            int vertCountZ = cachedHeight + 1;
            int vertexCount = vertCountX * vertCountZ;

            Vector3[] vertices = new Vector3[vertexCount];
            Vector2[] uvs = new Vector2[vertexCount];

            for (int z = 0; z < vertCountZ; z++)
            {
                for (int x = 0; x < vertCountX; x++)
                {
                    int idx = z * vertCountX + x;
                    float h = SampleHeightAtVertex(cachedGrid, cachedWidth, cachedHeight, x, z);
                    vertices[idx] = new Vector3(x * CellSize, h, z * CellSize);
                    uvs[idx] = new Vector2((float)x / cachedWidth, (float)z / cachedHeight);
                }
            }

            int[] triangles = new int[cachedWidth * cachedHeight * 6];
            int triIndex = 0;
            for (int z = 0; z < cachedHeight; z++)
            {
                for (int x = 0; x < cachedWidth; x++)
                {
                    int v0 = z * vertCountX + x;
                    int v1 = z * vertCountX + x + 1;
                    int v2 = (z + 1) * vertCountX + x;
                    int v3 = (z + 1) * vertCountX + x + 1;
                    triangles[triIndex++] = v0;
                    triangles[triIndex++] = v2;
                    triangles[triIndex++] = v1;
                    triangles[triIndex++] = v1;
                    triangles[triIndex++] = v2;
                    triangles[triIndex++] = v3;
                }
            }

            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                meshFilter.sharedMesh = mesh;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = mesh;
        }

        private void RebuildTexture()
        {
            if (cachedGrid == null || biomeTextures == null || biomeTextures.Count == 0) return;
            int pixelsPerCell = 12;
            terrainTexture = TerrainTextureGenerator.BuildSplatTexture(
                cachedGrid, cachedWidth, cachedHeight, biomeTextures, pixelsPerCell, false);

            if (meshRenderer.sharedMaterial == null || meshRenderer.sharedMaterial.mainTexture == null)
                meshRenderer.sharedMaterial = CreateTerrainMaterial(terrainTexture);
            else
                meshRenderer.sharedMaterial.mainTexture = terrainTexture;
        }

        public void RebuildMesh()
        {
            if (cachedGrid == null) return;
            RebuildMeshGeometry();
            RebuildTexture();
            if (gridOverlay != null)
            {
                int vertCountX = cachedWidth + 1;
                Vector3[] terrainVerts = meshFilter.sharedMesh?.vertices;
                if (terrainVerts != null)
                    gridOverlay.Build(cachedWidth, cachedHeight, transform, terrainVerts, vertCountX);
            }
            else
                BuildGridOverlay();
        }

        public void SetHeightMap(float[,] hm) { }

        private Material CreateTerrainMaterial(Texture2D tex)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = "Terrain3D";
            mat.mainTexture = tex;
            mat.color = Color.white;
            mat.SetFloat("_Smoothness", 0.0f);
            return mat;
        }

        private float SampleHeightAtVertex(TerrainCell[,] grid, int w, int h, int vx, int vz)
        {
            float sum = 0f;
            int count = 0;
            for (int dz = -1; dz <= 0; dz++)
            {
                for (int dx = -1; dx <= 0; dx++)
                {
                    int cx = vx + dx, cz = vz + dz;
                    if (cx >= 0 && cx < w && cz >= 0 && cz < h)
                    { sum += GetCellWorldHeight(grid[cx, cz]); count++; }
                }
            }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>
        /// 所有格子统一使用实际高程值。
        /// 水域格子天然高程低（低于海平面），陆地格子高程高。
        /// 平坦地区高程差小→平缓过渡；山区高程差大→自然悬崖。
        /// </summary>
        private float GetCellWorldHeight(TerrainCell cell)
        {
            return cell.height * heightScale;
        }

        public float GetCellWorldHeight(int gridX, int gridZ)
        {
            if (gridX < 0 || gridX >= cachedWidth || gridZ < 0 || gridZ >= cachedHeight) return 0f;
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                int vertCountX = cachedWidth + 1;
                int idx = (gridZ + 1) * vertCountX + (gridX + 1);
                if (idx >= 0 && idx < meshFilter.sharedMesh.vertexCount)
                    return meshFilter.sharedMesh.vertices[idx].y;
            }
            return 0f;
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            return new Vector2Int(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(local.z / CellSize));
        }

        public Vector3 GridToWorldCenter(int gridX, int gridZ)
        {
            float h = GetCellWorldHeight(gridX, gridZ);
            return transform.TransformPoint(new Vector3((gridX + 0.5f) * CellSize, h, (gridZ + 0.5f) * CellSize));
        }

        private void CreateWaterPlane(int width, int height)
        {
            // 清理所有同名旧对象（编辑模式下可能残留）
            var existing = transform.Find("WaterPlane");
            if (existing != null) DestroyImmediate(existing.gameObject);
            if (waterPlane != null) DestroyImmediate(waterPlane);

            float waterY = seaLevel * heightScale;
            waterPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterPlane.name = "WaterPlane";
            waterPlane.transform.SetParent(transform, false);
            waterPlane.transform.localScale = new Vector3(width * CellSize / 10f, 1f, height * CellSize / 10f);
            waterPlane.transform.localPosition = new Vector3(width * CellSize / 2f, waterY - 0.1f, height * CellSize / 2f);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material waterMat = new Material(shader);
            waterMat.name = "WaterMat";
            // Half-transparent water with depth-based color
            Color deepC = new Color(0.05f, 0.12f, 0.35f, 0.75f);
            Color shallowC = new Color(0.15f, 0.35f, 0.60f, 0.55f);
            waterMat.SetColor("_BaseColor", shallowC);
            waterMat.SetColor("_SpecColor", new Color(0.8f, 0.9f, 1.0f));
            waterMat.SetFloat("_Surface", 1);
            waterMat.SetFloat("_Blend", 0);
            waterMat.SetOverrideTag("RenderType", "Transparent");
            waterMat.renderQueue = 3000;
            waterMat.SetFloat("_Smoothness", 0.92f);
            waterMat.SetFloat("_AlphaClip", 0);
            waterPlane.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            var col = waterPlane.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
        }

        public Color GetTerrainColor(int biomeId)
        {
            if (biomeRegistry != null) return biomeRegistry.GetColor(biomeId);
            return Color.white;
        }

        public void Clear()
        {
            if (meshFilter != null && meshFilter.sharedMesh != null) { DestroyImmediate(meshFilter.sharedMesh); meshFilter.sharedMesh = null; }
            if (waterPlane != null) DestroyImmediate(waterPlane);
            if (gridOverlay != null) gridOverlay.Cleanup();
        }
    }
}
