using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Scatters resource nodes as real GameObjects with distance-based LOD.
    /// Resources are grouped by spatial chunks; only near-camera chunks are active.
    /// </summary>
    public class ResourceScatterer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;

        [Header("Resource Types")]
        [SerializeField] private ResourceNodeSO treeResource;
        [SerializeField] private ResourceNodeSO stoneResource;
        [SerializeField] private ResourceNodeSO ironResource;

        [Header("Settings")]
        [Range(0f, 1f)] public float globalDensity = 1f;
        public Vector2Int startingAreaCenter = new Vector2Int(-1, -1);
        public float startingAreaRadius = 8f;
        public int seed = 1337;
        [Tooltip("Global scale multiplier for all resource instances")]
        public float renderScale = 2.5f;

        [Header("LOD")]
        [Tooltip("Resources within this distance are fully visible")]
        public float lodNearDistance = 40f;
        [Tooltip("Resources beyond this distance are hidden")]
        public float lodFarDistance = 80f;
        [Tooltip("Update interval in seconds for LOD checks")]
        public float lodUpdateInterval = 0.5f;

        // ─── Internal data ───
        private struct ResourceEntry
        {
            public GameObject go;
            public MeshRenderer renderer;
            public Vector2Int gridPos;
            public int typeId;
            public bool harvested;
        }

        private readonly List<ResourceEntry> entries = new();
        private readonly Dictionary<Vector2Int, ResourceEntry> gridLookup = new();
        private Transform resourceParent;
        private System.Random rng;
        private Camera mainCam;
        private float lodTimer;

        // Spatial chunking for LOD
        private const int LOD_CHUNK_SIZE = 16;
        private Dictionary<(int, int), List<int>> lodChunks = new();
        private int lastCamChunkX = int.MinValue;
        private int lastCamChunkZ = int.MinValue;

        // Cached procedural meshes/materials (shared across all instances)
        private Mesh treeMesh, stoneMesh;
        private Material treeMat, stoneMat;

        public int ResourceCount => entries.Count;
        public int RemainingCount => entries.Count - harvestedCount;

        /// <summary>Expose resource parent for editor cleanup (replaces reflection).</summary>
        public Transform ResourceParent => resourceParent;

        /// <summary>Reset resource parent reference (replaces reflection).</summary>
        public void ResetResourceParent() { resourceParent = null; }

        private int harvestedCount;

        void Update()
        {
            lodTimer += Time.deltaTime;
            if (lodTimer < lodUpdateInterval) return;
            lodTimer = 0f;
            UpdateLOD();
        }

        private void UpdateLOD()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            Vector3 camPos = mainCam.transform.position;
            int camChunkX = Mathf.FloorToInt(camPos.x / LOD_CHUNK_SIZE);
            int camChunkZ = Mathf.FloorToInt(camPos.z / LOD_CHUNK_SIZE);

            // Only reprocess if camera moved to a different LOD chunk
            if (camChunkX == lastCamChunkX && camChunkZ == lastCamChunkZ) return;
            lastCamChunkX = camChunkX;
            lastCamChunkZ = camChunkZ;

            int radius = Mathf.CeilToInt(lodFarDistance / LOD_CHUNK_SIZE);

            // Deactivate all, then activate nearby
            foreach (var entry in entries)
            {
                if (entry.harvested || entry.go == null) continue;
                entry.go.SetActive(false);
            }

            // Activate resources in nearby LOD chunks
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int cx = camChunkX + dx;
                    int cz = camChunkZ + dz;
                    if (!lodChunks.TryGetValue((cx, cz), out var indices)) continue;

                    float chunkCenterX = (cx + 0.5f) * LOD_CHUNK_SIZE;
                    float chunkCenterZ = (cz + 0.5f) * LOD_CHUNK_SIZE;
                    float dist = Vector2.Distance(
                        new Vector2(chunkCenterX, chunkCenterZ),
                        new Vector2(camPos.x, camPos.z));
                    bool visible = dist <= lodFarDistance;

                    foreach (int idx in indices)
                    {
                        var entry = entries[idx];
                        if (entry.harvested || entry.go == null) continue;
                        entry.go.SetActive(visible);
                    }
                }
            }
        }

        // ════════ Scatter ════════

        public void Scatter()
        {
            Clear();
            if (terrainGenerator == null || !terrainGenerator.IsGenerated) return;

            rng = new System.Random(seed + 42);
            EnsureProceduralMeshes();

            if (resourceParent == null)
            {
                resourceParent = new GameObject("Resources").transform;
                resourceParent.SetParent(transform, false);
            }

            int w = terrainGenerator.Width;
            int h = terrainGenerator.Height;
            Vector2Int saCenter = startingAreaCenter;
            if (saCenter.x < 0 || saCenter.y < 0) saCenter = new Vector2Int(w / 2, h / 2);

            ScatterResource(treeResource, w, h, saCenter);
            ScatterResource(stoneResource, w, h, saCenter);
            ScatterResource(ironResource, w, h, saCenter);

            // Build LOD spatial index
            BuildLODIndex();

            Debug.Log($"[ResourceScatterer] Scattered {ResourceCount} resources as GameObjects.");
        }

        private void ScatterResource(ResourceNodeSO res, int w, int h, Vector2Int saCenter)
        {
            if (res == null || res.validBiomes == null || res.validBiomes.Length == 0) return;

            float effectiveDensity = res.density * globalDensity;
            var recentPositions = new List<Vector2Int>();

            // Determine mesh and material
            Mesh mesh = treeMesh;
            Material mat = treeMat;
            if (res.proceduralMeshType == 1) { mesh = stoneMesh; mat = stoneMat; }

            // If prefab exists, extract mesh+material from it
            if (res.prefab != null)
            {
                var mf = res.prefab.GetComponent<MeshFilter>();
                var mr = res.prefab.GetComponent<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null && mr.sharedMaterial != null)
                {
                    mesh = mf.sharedMesh;
                    mat = mr.sharedMaterial;
                }
            }

            if (mesh == null || mat == null) return;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int biomeId = terrainGenerator.GetBiomeId(x, y);
                    if (!BiomeRegistrySO.Contains(biomeId, res.validBiomes)) continue;

                    float distToStart = Vector2.Distance(new Vector2(x, y), saCenter);
                    if (distToStart < startingAreaRadius) continue;
                    if ((float)rng.NextDouble() > effectiveDensity) continue;

                    // Cluster check
                    bool tooClose = false;
                    for (int i = recentPositions.Count - 1; i >= 0 && i >= recentPositions.Count - 50; i--)
                    {
                        if (Mathf.Abs(recentPositions[i].x - x) + Mathf.Abs(recentPositions[i].y - y) < 2)
                        { tooClose = true; break; }
                    }
                    if (tooClose) continue;
                    recentPositions.Add(new Vector2Int(x, y));

                    // Create GameObject
                    Vector3 worldPos = terrainMesh.GridToWorldCenter(x, y);
                    float heightScale = Mathf.Lerp(res.minHeight, res.maxHeight, (float)rng.NextDouble()) * renderScale;
                    float randomRot = (float)rng.NextDouble() * 360f;

                    var go = new GameObject($"Res_{res.typeId}_{x}_{y}");
                    go.transform.SetParent(resourceParent, false);
                    go.transform.position = worldPos;
                    go.transform.rotation = Quaternion.Euler(0, randomRot, 0);
                    go.transform.localScale = Vector3.one * heightScale;

                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;

                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    mr.receiveShadows = true;

                    // Start inactive — LOD system will activate nearby ones
                    go.SetActive(false);

                    var gridPos = new Vector2Int(x, y);
                    var entry = new ResourceEntry
                    {
                        go = go,
                        renderer = mr,
                        gridPos = gridPos,
                        typeId = res.typeId,
                        harvested = false
                    };
                    entries.Add(entry);
                    gridLookup[gridPos] = entry;
                }
            }
        }

        private void BuildLODIndex()
        {
            lodChunks.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                int cx = entry.gridPos.x / LOD_CHUNK_SIZE;
                int cz = entry.gridPos.y / LOD_CHUNK_SIZE;
                var key = (cx, cz);
                if (!lodChunks.ContainsKey(key))
                    lodChunks[key] = new List<int>();
                lodChunks[key].Add(i);
            }
        }

        // ════════ Procedural Meshes ════════

        private void EnsureProceduralMeshes()
        {
            if (treeMesh == null)
            {
                treeMesh = new Mesh { name = "TreeProcedural" };
                var verts = new List<Vector3>();
                var tris = new List<int>();
                AddCylinder(verts, tris, 0.08f, 0.0f, 0.4f, 6);
                AddCone(verts, tris, 0.35f, 0.4f, 1.0f, 8);
                treeMesh.SetVertices(verts);
                treeMesh.SetTriangles(tris, 0);
                treeMesh.RecalculateNormals();
                treeMesh.RecalculateBounds();

                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                treeMat = new Material(shader) { name = "TreeMat" };
                treeMat.color = new Color(0.18f, 0.42f, 0.15f);
            }

            if (stoneMesh == null)
            {
                stoneMesh = new Mesh { name = "StoneProcedural" };
                var verts = new List<Vector3>();
                var tris = new List<int>();
                AddBox(verts, tris, 0.3f, 0.2f, 0.3f);
                AddBox(verts, tris, new Vector3(0.2f, 0.05f, 0.15f), new Vector3(0.15f, 0.12f, 0.12f));
                stoneMesh.SetVertices(verts);
                stoneMesh.SetTriangles(tris, 0);
                stoneMesh.RecalculateNormals();
                stoneMesh.RecalculateBounds();

                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                stoneMat = new Material(shader) { name = "StoneMat" };
                stoneMat.color = new Color(0.55f, 0.52f, 0.48f);
            }
        }

        private static void AddCylinder(List<Vector3> verts, List<int> tris, float r, float y0, float y1, int segs)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                verts.Add(new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r));
                verts.Add(new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r));
                verts.Add(new Vector3(Mathf.Cos(a1) * r, y1, Mathf.Sin(a1) * r));
                verts.Add(new Vector3(Mathf.Cos(a0) * r, y1, Mathf.Sin(a0) * r));
                int b = baseIdx + i * 4;
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
        }

        private static void AddCone(List<Vector3> verts, List<int> tris, float r, float y0, float y1, int segs)
        {
            int tipIdx = verts.Count;
            verts.Add(new Vector3(0, y1, 0));
            int baseIdx = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                verts.Add(new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r));
                verts.Add(new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r));
                int b = baseIdx + i * 2;
                tris.Add(tipIdx); tris.Add(b + 1); tris.Add(b);
            }
        }

        private static void AddBox(List<Vector3> verts, List<int> tris, float sx, float sy, float sz)
        {
            AddBox(verts, tris, new Vector3(0, sy * 0.5f, 0), new Vector3(sx, sy, sz));
        }

        private static void AddBox(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size)
        {
            int b = verts.Count;
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            verts.Add(center + new Vector3(-hx, -hy, -hz));
            verts.Add(center + new Vector3(hx, -hy, -hz));
            verts.Add(center + new Vector3(hx, -hy, hz));
            verts.Add(center + new Vector3(-hx, -hy, hz));
            verts.Add(center + new Vector3(-hx, hy, -hz));
            verts.Add(center + new Vector3(hx, hy, -hz));
            verts.Add(center + new Vector3(hx, hy, hz));
            verts.Add(center + new Vector3(-hx, hy, hz));
            tris.Add(b + 0); tris.Add(b + 4); tris.Add(b + 5); tris.Add(b + 0); tris.Add(b + 5); tris.Add(b + 1);
            tris.Add(b + 1); tris.Add(b + 5); tris.Add(b + 6); tris.Add(b + 1); tris.Add(b + 6); tris.Add(b + 2);
            tris.Add(b + 2); tris.Add(b + 6); tris.Add(b + 7); tris.Add(b + 2); tris.Add(b + 7); tris.Add(b + 3);
            tris.Add(b + 3); tris.Add(b + 7); tris.Add(b + 4); tris.Add(b + 3); tris.Add(b + 4); tris.Add(b + 0);
            tris.Add(b + 4); tris.Add(b + 7); tris.Add(b + 6); tris.Add(b + 4); tris.Add(b + 6); tris.Add(b + 5);
            tris.Add(b + 0); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);
        }

        // ════════ Clear ════════

        public void Clear()
        {
            foreach (var entry in entries)
            {
                if (entry.go != null)
                {
                    if (Application.isPlaying) Destroy(entry.go);
                    else DestroyImmediate(entry.go);
                }
            }
            entries.Clear();
            gridLookup.Clear();
            lodChunks.Clear();
            harvestedCount = 0;

            if (resourceParent != null)
            {
                for (int i = resourceParent.childCount - 1; i >= 0; i--)
                {
                    var child = resourceParent.GetChild(i);
                    if (child != null)
                    {
                        if (Application.isPlaying) Destroy(child.gameObject);
                        else DestroyImmediate(child.gameObject);
                    }
                }
                resourceParent = null;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child != null && child.name == "Resources")
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
        }

        public void SetSeed(int newSeed) { seed = newSeed; }

        // ════════ Harvesting API ════════

        public bool HasResourceAt(Vector2Int pos) =>
            gridLookup.TryGetValue(pos, out var entry) && !entry.harvested;

        public int GetResourceTypeIdAt(Vector2Int pos) =>
            gridLookup.TryGetValue(pos, out var entry) ? entry.typeId : 0;

        public bool HarvestAt(Vector2Int pos)
        {
            if (!gridLookup.TryGetValue(pos, out var entry) || entry.harvested)
                return false;

            // Mark harvested
            entry.harvested = true;
            gridLookup[pos] = entry;
            harvestedCount++;

            // Hide GameObject
            if (entry.go != null)
            {
                entry.go.SetActive(false);
            }
            return true;
        }
    }
}
