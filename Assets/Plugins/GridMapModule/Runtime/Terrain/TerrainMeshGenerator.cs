using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
public class TerrainMeshGenerator : MonoBehaviour
    {
        [Header("Height")]
        public float heightScale = 18f;
        [Range(0f, 1f)] public float seaLevel = 0.22f;

        [Header("Water")]
        public Color deepWaterColor = new Color(0.08f, 0.18f, 0.42f, 0.82f);
        public Color shallowWaterColor = new Color(0.20f, 0.40f, 0.65f, 0.70f);

        [Header("Chunk")]
        [Tooltip("每个区块的格子边长")]
        [Range(4, 64)] public int chunkSize = 16;

        [Header("Grid")]
        public GridDisplayMode gridDisplayMode = GridDisplayMode.Off;
        public Color gridLineColor = new Color(0.85f, 0.15f, 0.15f, 0.6f);
        public float gridLineThickness = 0.02f;
        public bool showGrid { get => gridDisplayMode != GridDisplayMode.Off; set => gridDisplayMode = value ? GridDisplayMode.Full : GridDisplayMode.Off; }

        [Header("Refs")]
        [SerializeField] private BiomeRegistrySO biomeRegistry;

        /// <summary>Set biome registry at runtime (replaces reflection).</summary>
        public void SetBiomeRegistry(BiomeRegistrySO registry) { biomeRegistry = registry; }

        // ─── 内部状态 ───
        private GameObject waterPlane;
        private Texture2D terrainTexture;
        private Dictionary<int, Texture2D> biomeTextures;
        private TerrainCell[,] cachedGrid;
        private int cachedWidth;
        private int cachedHeight;
        private GridLineOverlay gridOverlay;

        // Chunk 管理
        private class ChunkMesh
        {
            public GameObject go;
            public MeshFilter mf;
            public MeshRenderer mr;
            public MeshCollider mc;
            public int startX, startZ; // 世界格子起点
            public int cellsX, cellsZ; // 格子数量
            public int chunkX, chunkZ; // chunk 索引
        }
        private readonly List<ChunkMesh> chunks = new();
        private Material sharedTerrainMat;
        private Camera mainCam;
        private bool frustumCullingEnabled = true;

        public const float CellSize = 1f;

        void Awake() { }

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

            // Frustum culling: hide chunks outside camera view
            if (frustumCullingEnabled && chunks.Count > 0)
            {
                if (mainCam == null) mainCam = Camera.main;
                if (mainCam != null)
                {
                    var planes = GeometryUtility.CalculateFrustumPlanes(mainCam);
                    foreach (var chunk in chunks)
                    {
                        if (chunk.mr == null) continue;
                        bool visible = GeometryUtility.TestPlanesAABB(planes, chunk.mr.bounds);
                        if (chunk.go.activeSelf != visible)
                            chunk.go.SetActive(visible);
                    }
                }
            }
        }

        public void ToggleGrid()
        {
            gridDisplayMode = gridDisplayMode == GridDisplayMode.Off ? GridDisplayMode.Full : GridDisplayMode.Off;
            if (gridOverlay != null) gridOverlay.SetDisplayMode(gridDisplayMode);
        }

        public void UpdateLocalGrid(Vector2Int center)
        {
            if (gridOverlay != null) gridOverlay.UpdateLocal(center);
        }

        // ════════ 生成 ════════

        public void GenerateMesh(TerrainCell[,] grid, int width, int height, int seed)
        {
            if (grid == null) return;
            cachedGrid = grid;
            cachedWidth = width;
            cachedHeight = height;

            // 生成地貌贴图
            if (biomeTextures == null || biomeTextures.Count == 0)
            {
                if (biomeRegistry != null)
                    biomeTextures = TerrainTextureGenerator.GenerateBiomeTextures(biomeRegistry, seed);
                else
                    biomeTextures = TerrainTextureGenerator.GenerateBiomeTexturesDict(seed);
            }

            // 生成大图贴图（所有 chunk 共享）
            RebuildTexture();
            sharedTerrainMat = CreateTerrainMaterial(terrainTexture);

            // 清理旧 chunk
            ClearChunks();

            // 始终分块生成，不再有单一网格模式
            GenerateChunkMeshes();

            CreateWaterPlane(width, height);
            BuildGridOverlay();
            Debug.Log($"[TerrainMeshGenerator] mesh: {width}x{height}, chunks={chunks.Count}, chunkSize={chunkSize}");
        }

        // ════════ 分块网格生成 ════════

        private void GenerateChunkMeshes()
        {
            int cs = chunkSize;
            int chunksX = Mathf.CeilToInt((float)cachedWidth / cs);
            int chunksZ = Mathf.CeilToInt((float)cachedHeight / cs);

            // 确保 chunk 父对象存在
            var chunkParent = transform.Find("Chunks");
            if (chunkParent == null)
            {
                var cpGo = new GameObject("Chunks");
                cpGo.transform.SetParent(transform, false);
                chunkParent = cpGo.transform;
            }

            for (int cz = 0; cz < chunksZ; cz++)
            {
                for (int cx = 0; cx < chunksX; cx++)
                {
                    int sx = cx * cs;
                    int sz = cz * cs;
                    int cellsX = Mathf.Min(cs, cachedWidth - sx);
                    int cellsZ = Mathf.Min(cs, cachedHeight - sz);
                    if (cellsX <= 0 || cellsZ <= 0) continue;

                    var chunkGO = new GameObject($"Chunk_{cx}_{cz}");
                    chunkGO.transform.SetParent(chunkParent, false);
                    chunkGO.transform.localPosition = Vector3.zero;

                    var mf = chunkGO.AddComponent<MeshFilter>();
                    var mr = chunkGO.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = sharedTerrainMat;

                    var mesh = BuildChunkMesh(sx, sz, cellsX, cellsZ);
                    mf.sharedMesh = mesh;

                    // Only add MeshCollider for chunks near center (interactive zone)
                    // Distant chunks don't need collision (performance saving)
                    bool nearCenter = IsChunkNearCenter(cx, cz, chunksX, chunksZ);
                    if (nearCenter)
                    {
                        var mc = chunkGO.AddComponent<MeshCollider>();
                        mc.sharedMesh = mesh;
                        chunks.Add(new ChunkMesh
                        {
                            go = chunkGO, mf = mf, mr = mr, mc = mc,
                            startX = sx, startZ = sz, cellsX = cellsX, cellsZ = cellsZ,
                            chunkX = cx, chunkZ = cz
                        });
                    }
                    else
                    {
                        chunks.Add(new ChunkMesh
                        {
                            go = chunkGO, mf = mf, mr = mr, mc = null,
                            startX = sx, startZ = sz, cellsX = cellsX, cellsZ = cellsZ,
                            chunkX = cx, chunkZ = cz
                        });
                    }
                }
            }
        }

        private Mesh BuildChunkMesh(int startX, int startZ, int cellsX, int cellsZ)
        {
            int vertX = cellsX + 1;
            int vertZ = cellsZ + 1;
            var verts = new Vector3[vertX * vertZ];
            var uvs = new Vector2[vertX * vertZ];
            var tris = new int[cellsX * cellsZ * 6];

            for (int z = 0; z < vertZ; z++)
            {
                for (int x = 0; x < vertX; x++)
                {
                    int idx = z * vertX + x;
                    int gx = startX + x;
                    int gz = startZ + z;
                    float h = SampleHeightAtVertex(cachedGrid, cachedWidth, cachedHeight, gx, gz);
                    verts[idx] = new Vector3(gx * CellSize, h, gz * CellSize);
                    uvs[idx] = new Vector2((float)gx / cachedWidth, (float)gz / cachedHeight);
                }
            }

            int ti = 0;
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int v0 = z * vertX + x;
                    int v1 = z * vertX + x + 1;
                    int v2 = (z + 1) * vertX + x;
                    int v3 = (z + 1) * vertX + x + 1;
                    tris[ti++] = v0; tris[ti++] = v2; tris[ti++] = v1;
                    tris[ti++] = v1; tris[ti++] = v2; tris[ti++] = v3;
                }
            }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ════════ 单一网格（兼容小地图）════════

        // ════════ 重建 ════════

        public void RebuildMesh()
        {
            if (cachedGrid == null) return;
            foreach (var chunk in chunks)
            {
                var mesh = BuildChunkMesh(chunk.startX, chunk.startZ, chunk.cellsX, chunk.cellsZ);
                if (chunk.mf.sharedMesh != null) DestroyImmediate(chunk.mf.sharedMesh);
                chunk.mf.sharedMesh = mesh;
                if (chunk.mc != null)
                {
                    chunk.mc.sharedMesh = null;
                    chunk.mc.sharedMesh = mesh;
                }
            }
            RebuildTexture();
            if (sharedTerrainMat != null) sharedTerrainMat.mainTexture = terrainTexture;
            if (gridOverlay != null) BuildGridOverlay();
        }

        /// <summary>重建指定区域附近的 chunk（建造平整后调用）</summary>
        public void RebuildChunksAround(int gridX, int gridZ, int radius = 1)
        {
            foreach (var chunk in chunks)
            {
                bool nearX = gridX >= chunk.startX - radius && gridX < chunk.startX + chunk.cellsX + radius;
                bool nearZ = gridZ >= chunk.startZ - radius && gridZ < chunk.startZ + chunk.cellsZ + radius;
                if (!nearX || !nearZ) continue;
                var mesh = BuildChunkMesh(chunk.startX, chunk.startZ, chunk.cellsX, chunk.cellsZ);
                if (chunk.mf.sharedMesh != null) DestroyImmediate(chunk.mf.sharedMesh);
                chunk.mf.sharedMesh = mesh;
                if (chunk.mc != null)
                {
                    chunk.mc.sharedMesh = null;
                    chunk.mc.sharedMesh = mesh;
                }
            }
        }

        private void RebuildTexture()
        {
            if (cachedGrid == null || biomeTextures == null || biomeTextures.Count == 0) return;
            int ppc = cachedWidth > 256 ? 8 : 12;
            terrainTexture = TerrainTextureGenerator.BuildSplatTexture(
                cachedGrid, cachedWidth, cachedHeight, biomeTextures, ppc, false);
        }

        public void SetHeightMap(float[,] hm) { }

        private Material CreateTerrainMaterial(Texture2D tex)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader) { name = "Terrain3D" };
            mat.mainTexture = tex;
            mat.color = Color.white;
            mat.SetFloat("_Smoothness", 0.0f);
            return mat;
        }

        // ════════ 高度采样 ════════

        private float SampleHeightAtVertex(TerrainCell[,] grid, int w, int h, int vx, int vz)
        {
            // 限制在有效范围
            if (vx < 0) vx = 0; if (vx > w) vx = w;
            if (vz < 0) vz = 0; if (vz > h) vz = h;

            float sum = 0f; int count = 0;
            for (int dz = -1; dz <= 0; dz++)
                for (int dx = -1; dx <= 0; dx++)
                {
                    int cx = vx + dx, cz = vz + dz;
                    if (cx >= 0 && cx < w && cz >= 0 && cz < h)
                    { sum += grid[cx, cz].height * heightScale; count++; }
                }
            return count > 0 ? sum / count : 0f;
        }

        public float GetCellWorldHeight(int gridX, int gridZ)
        {
            if (gridX < 0 || gridX >= cachedWidth || gridZ < 0 || gridZ >= cachedHeight) return 0f;
            // 从 chunk mesh 读取顶点高度
            foreach (var chunk in chunks)
            {
                if (gridX >= chunk.startX && gridX < chunk.startX + chunk.cellsX &&
                    gridZ >= chunk.startZ && gridZ < chunk.startZ + chunk.cellsZ)
                {
                    if (chunk.mf != null && chunk.mf.sharedMesh != null)
                    {
                        int localX = gridX - chunk.startX;
                        int localZ = gridZ - chunk.startZ;
                        int vertX = chunk.cellsX + 1;
                        int idx = (localZ + 1) * vertX + (localX + 1);
                        if (idx >= 0 && idx < chunk.mf.sharedMesh.vertexCount)
                            return chunk.mf.sharedMesh.vertices[idx].y;
                    }
                    break;
                }
            }
            // fallback: directly calculate from grid data
            return cachedGrid[gridX, gridZ].height * heightScale;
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

        public bool Raycast(Ray ray, out RaycastHit hit, float maxDistance)
        {
            hit = default;
            foreach (var chunk in chunks)
            {
                if (chunk.mc == null) continue;
                if (!chunk.go.activeSelf) continue;
                if (chunk.mc.Raycast(ray, out hit, maxDistance))
                    return true;
            }
            return false;
        }

        /// <summary>Check if a chunk is near map center (within 60% radius) — used for collider optimization</summary>
        private bool IsChunkNearCenter(int cx, int cz, int chunksX, int chunksZ)
        {
            float dx = cx - chunksX * 0.5f;
            float dz = cz - chunksZ * 0.5f;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            float maxDist = Mathf.Min(chunksX, chunksZ) * 0.45f;
            return dist <= maxDist;
        }

        // ════════ 水面 ════════

        private void CreateWaterPlane(int width, int height)
        {
            var existing = transform.Find("WaterPlane");
            if (existing != null) DestroyImmediate(existing.gameObject);
            if (waterPlane != null) DestroyImmediate(waterPlane);

            float waterY = seaLevel * heightScale;
            waterPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterPlane.name = "WaterPlane";
            waterPlane.transform.SetParent(transform, false);
            waterPlane.transform.localScale = new Vector3(width * CellSize / 10f, 1f, height * CellSize / 10f);
            waterPlane.transform.localPosition = new Vector3(width * CellSize / 2f, waterY - 0.1f, height * CellSize / 2f);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material waterMat = new Material(shader) { name = "WaterMat" };
            Color shallowC = new Color(0.15f, 0.35f, 0.60f, 0.55f);
            waterMat.SetColor("_BaseColor", shallowC);
            waterMat.SetFloat("_Surface", 1);
            waterMat.SetFloat("_Blend", 0);
            waterMat.SetOverrideTag("RenderType", "Transparent");
            waterMat.renderQueue = 3000;
            waterMat.SetFloat("_Smoothness", 0.92f);
            waterPlane.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            var col = waterPlane.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
        }

        // ════════ Grid Overlay ════════

        private void BuildGridOverlay()
        {
            // 大地图自动关闭网格线
            if (cachedWidth > 256)
            {
                gridDisplayMode = GridDisplayMode.Off;
                if (gridOverlay != null) gridOverlay.SetDisplayMode(GridDisplayMode.Off);
                return;
            }
            if (gridOverlay == null) gridOverlay = gameObject.GetComponent<GridLineOverlay>();
            if (gridOverlay == null) gridOverlay = gameObject.AddComponent<GridLineOverlay>();
            gridOverlay.lineColor = gridLineColor;
            gridOverlay.lineHalfWidth = gridLineThickness;
            gridOverlay.displayMode = gridDisplayMode;
            // 从第一个 chunk 获取顶点
            if (chunks.Count > 0 && chunks[0].mf.sharedMesh != null)
                gridOverlay.Build(cachedWidth, cachedHeight, transform, chunks[0].mf.sharedMesh.vertices, chunks[0].cellsX + 1);
            gridOverlay.SetDisplayMode(gridDisplayMode);
        }

        // ════════ 清理 ════════

        public Color GetTerrainColor(int biomeId)
        {
            if (biomeRegistry != null) return biomeRegistry.GetColor(biomeId);
            return Color.white;
        }

        private void ClearChunks()
        {
            foreach (var chunk in chunks)
            {
                if (chunk.mf != null && chunk.mf.sharedMesh != null) DestroyImmediate(chunk.mf.sharedMesh);
                if (chunk.go != null) DestroyImmediate(chunk.go);
            }
            chunks.Clear();
        }

        public void Clear()
        {
            ClearChunks();
            if (waterPlane != null) DestroyImmediate(waterPlane);
            if (gridOverlay != null) gridOverlay.Cleanup();
        }

        // ════════ 兼容属性 ════════

        public int ChunkCount => chunks.Count;
    }
}
