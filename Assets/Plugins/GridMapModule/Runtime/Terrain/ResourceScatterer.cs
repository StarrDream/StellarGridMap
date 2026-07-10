using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Scatters resource nodes across terrain using GPU instancing (DrawMeshInstanced).
    /// No per-resource GameObject — all rendering is done via batched mesh draw calls.
    /// Supports custom prefabs (delegates to GameObject instantiation) and procedural meshes.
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

        // Instanced rendering data
        private struct ResourceInstance
        {
            public Matrix4x4 matrix;
            public Vector4 color;
            public Mesh mesh;
            public Material material;
        }

        private List<ResourceInstance> instances = new List<ResourceInstance>();
        // 所有资源现在使用 GPU instancing，不再有 prefab GameObjects
        // prefabInstances 字段已移除
        private Transform resourceParent;
        private System.Random rng;

        // Cached procedural meshes/materials
        private Mesh treeMesh, stoneMesh;
        private Material treeMat, stoneMat;

        public int ResourceCount => instances.Count;

        // 缓存的渲染分组（只在 Scatter() 时重建，不在 Update() 中每帧重建）
        private struct RenderGroup
        {
            public Mesh mesh;
            public Material material;
            public Matrix4x4[] matrices;
            public Vector4[] colors;
        }
        private List<RenderGroup> cachedGroups = new();
        private bool groupsDirty = true;

        void Update()
        {
            if (instances.Count == 0) return;

            // 只在脏标记时重建分组
            if (groupsDirty)
            {
                RebuildRenderGroups();
                groupsDirty = false;
            }

            // 每帧直接用缓存的分组绘制
            foreach (var group in cachedGroups)
            {
                if (group.mesh == null || group.material == null) continue;
                var block = new MaterialPropertyBlock();
                for (int i = 0; i < group.matrices.Length; i += 1023)
                {
                    int count = Mathf.Min(1023, group.matrices.Length - i);
                    var batch = new Matrix4x4[count];
                    var colorBatch = new Vector4[count];
                    System.Array.Copy(group.matrices, i, batch, 0, count);
                    System.Array.Copy(group.colors, i, colorBatch, 0, count);
                    block.SetVectorArray("_BaseColor", colorBatch);
                    Graphics.DrawMeshInstanced(group.mesh, 0, group.material, batch, count, block,
                        UnityEngine.Rendering.ShadowCastingMode.On, true, 0);
                }
            }
        }

        private void RebuildRenderGroups()
        {
            cachedGroups.Clear();
            var groupMap = new Dictionary<int, List<ResourceInstance>>();
            foreach (var inst in instances)
            {
                int key = inst.mesh.GetInstanceID();
                if (!groupMap.ContainsKey(key))
                    groupMap[key] = new List<ResourceInstance>();
                groupMap[key].Add(inst);
            }
            foreach (var kvp in groupMap)
            {
                if (kvp.Value.Count == 0) continue;
                var first = kvp.Value[0];
                var matrices = new Matrix4x4[kvp.Value.Count];
                var colors = new Vector4[kvp.Value.Count];
                for (int i = 0; i < kvp.Value.Count; i++)
                {
                    matrices[i] = kvp.Value[i].matrix;
                    colors[i] = kvp.Value[i].color;
                }
                cachedGroups.Add(new RenderGroup
                {
                    mesh = first.mesh,
                    material = first.material,
                    matrices = matrices,
                    colors = colors
                });
            }
        }

        /// <summary>Clear all resources and scatter new ones.</summary>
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

            ScatterResourceInstanced(treeResource, w, h, saCenter);
            ScatterResourceInstanced(stoneResource, w, h, saCenter);
            ScatterResourceInstanced(ironResource, w, h, saCenter);

            Debug.Log("[ResourceScatterer] Scattered " + ResourceCount + " resources (instanced).");
            groupsDirty = true;
        }

        private void ScatterResourceInstanced(ResourceNodeSO res, int w, int h, Vector2Int saCenter)
        {
            if (res == null || res.validBiomes == null || res.validBiomes.Length == 0) return;

            float effectiveDensity = res.density * globalDensity;
            var recentPositions = new List<Vector2Int>();

            // 确定使用的 mesh 和 material
            Mesh mesh = treeMesh;
            Material mat = treeMat;
            if (res.proceduralMeshType == 1) { mesh = stoneMesh; mat = stoneMat; }

            // 如果有 prefab，从 prefab 提取 mesh+material，克隆材质并开启 instancing
            if (res.prefab != null)
            {
                var mf = res.prefab.GetComponent<MeshFilter>();
                var mr = res.prefab.GetComponent<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null && mr.sharedMaterial != null)
                {
                    mesh = mf.sharedMesh;
                    // 克隆材质，开启 GPU instancing（prefab 材质可能没开）
                    mat = new Material(mr.sharedMaterial);
                    mat.enableInstancing = true;
                }
            }

            if (mesh == null || mat == null) return;
            // 确保 instancing 开启
            if (!mat.enableInstancing) mat.enableInstancing = true;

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

                    Vector3 worldPos = terrainMesh.GridToWorldCenter(x, y);
                    float heightScale = Mathf.Lerp(res.minHeight, res.maxHeight, (float)rng.NextDouble());
                    float randomRot = (float)rng.NextDouble() * 360f;

                    // GPU instanced rendering (mesh+mat determined above)
                    if (mesh != null)
                    {
                        var matrix = Matrix4x4.TRS(worldPos, Quaternion.Euler(0, randomRot, 0), Vector3.one * heightScale);
                        instances.Add(new ResourceInstance
                        {
                            matrix = matrix,
                            color = res.primaryColor,
                            mesh = mesh,
                            material = mat
                        });
                    }
                }
            }
        }

        private void EnsureProceduralMeshes()
        {
            if (treeMesh == null)
            {
                // Simple tree: merged trunk + foliage
                treeMesh = new Mesh { name = "TreeInstanced" };
                // Build a simple cone-like tree
                var verts = new List<Vector3>();
                var tris = new List<int>();
                // Trunk (thin cylinder)
                AddCylinder(verts, tris, 0.08f, 0.0f, 0.4f, 6);
                // Foliage (cone)
                AddCone(verts, tris, 0.35f, 0.4f, 1.0f, 8);
                treeMesh.SetVertices(verts);
                treeMesh.SetTriangles(tris, 0);
                treeMesh.RecalculateNormals();
                treeMesh.RecalculateBounds();

                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                treeMat = new Material(shader) { name = "TreeInstancedMat" };
                treeMat.enableInstancing = true;
            }

            if (stoneMesh == null)
            {
                stoneMesh = new Mesh { name = "StoneInstanced" };
                var verts = new List<Vector3>();
                var tris = new List<int>();
                AddBox(verts, tris, 0.3f, 0.2f, 0.3f);
                AddBox(verts, tris, new Vector3(0.2f, 0.05f, 0.15f), new Vector3(0.15f, 0.12f, 0.12f));
                stoneMesh.SetVertices(verts);
                stoneMesh.SetTriangles(tris, 0);
                stoneMesh.RecalculateNormals();
                stoneMesh.RecalculateBounds();

                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                stoneMat = new Material(shader) { name = "StoneInstancedMat" };
                stoneMat.enableInstancing = true;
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
            // 12 triangles
            tris.Add(b + 0); tris.Add(b + 4); tris.Add(b + 5); tris.Add(b + 0); tris.Add(b + 5); tris.Add(b + 1);
            tris.Add(b + 1); tris.Add(b + 5); tris.Add(b + 6); tris.Add(b + 1); tris.Add(b + 6); tris.Add(b + 2);
            tris.Add(b + 2); tris.Add(b + 6); tris.Add(b + 7); tris.Add(b + 2); tris.Add(b + 7); tris.Add(b + 3);
            tris.Add(b + 3); tris.Add(b + 7); tris.Add(b + 4); tris.Add(b + 3); tris.Add(b + 4); tris.Add(b + 0);
            tris.Add(b + 4); tris.Add(b + 7); tris.Add(b + 6); tris.Add(b + 4); tris.Add(b + 6); tris.Add(b + 5);
            tris.Add(b + 0); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);
        }

        public void Clear()
        {
            instances.Clear();
            // 清理旧的资源 GameObject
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
                // 重置引用，让 Scatter() 重新创建
                resourceParent = null;
            }
            // 也清理 ResourceScatterer 直接子对象（CleanupScene 残留）
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child != null && child.name == "Resources")
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
            cachedGroups.Clear();
            groupsDirty = true;
        }

        public void SetSeed(int newSeed) { seed = newSeed; }
    }

}
