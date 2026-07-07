using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Scatters resource nodes (trees, stones, iron) across the terrain based on biome type.
    /// Excludes the starting area. Generates simple 3D GameObjects for each resource.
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
        [Range(0f, 1f)]
        public float globalDensity = 1f;
        public Vector2Int startingAreaCenter = new Vector2Int(-1, -1);
        public float startingAreaRadius = 8f;
        public int seed = 1337;

        private Transform resourceParent;
        private List<GameObject> allResources = new List<GameObject>();
        private System.Random rng;

        public int ResourceCount => allResources.Count;

        /// <summary>Clear all existing resources and scatter new ones.</summary>
        public void Scatter()
        {
            Clear();
            if (terrainGenerator == null || !terrainGenerator.IsGenerated) return;

            rng = new System.Random(seed + 42);

            if (resourceParent == null)
            {
                resourceParent = new GameObject("Resources").transform;
                resourceParent.SetParent(transform, false);
            }

            int w = terrainGenerator.Width;
            int h = terrainGenerator.Height;

            // Default starting area center to map center
            Vector2Int saCenter = startingAreaCenter;
            if (saCenter.x < 0 || saCenter.y < 0)
                saCenter = new Vector2Int(w / 2, h / 2);

            ScatterResource(treeResource, w, h, saCenter);
            ScatterResource(stoneResource, w, h, saCenter);
            ScatterResource(ironResource, w, h, saCenter);

            Debug.Log($"[ResourceScatterer] Scattered {allResources.Count} resource nodes.");
        }

        private void ScatterResource(ResourceNodeSO res, int w, int h, Vector2Int saCenter)
        {
            if (res == null || res.validTerrain == null || res.validTerrain.Length == 0) return;

            float effectiveDensity = res.density * globalDensity;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Check terrain type
                    TerrainType t = terrainGenerator.GetTerrainType(x, y);
                    bool valid = false;
                    foreach (var vt in res.validTerrain)
                    {
                        if (t == vt) { valid = true; break; }
                    }
                    if (!valid) continue;

                    // Exclude starting area
                    float distToStart = Vector2.Distance(new Vector2(x, y), saCenter);
                    if (distToStart < startingAreaRadius) continue;

                    // Density check
                    if ((float)rng.NextDouble() > effectiveDensity) continue;

                    // Cluster check: skip if too close to another resource of same type
                    // (simple distance check against recent placements)
                    bool tooClose = false;
                    foreach (var go in allResources)
                    {
                        if (go == null) continue;
                        var existingHolder = go.GetComponent<ResourceHolder>();
                        if (existingHolder != null && existingHolder.resourceType == res.resourceType)
                        {
                            float d = Vector3.Distance(go.transform.position, new Vector3(x, 0, y));
                            if (d < 1.5f) { tooClose = true; break; }
                        }
                    }
                    if (tooClose) continue;

                    // Create resource node
                    Vector3 worldPos = terrainMesh.GridToWorldCenter(x, y);
                    float heightScale = Mathf.Lerp(res.minHeight, res.maxHeight, (float)rng.NextDouble());
                    GameObject node = CreateResourceVisual(res, worldPos, heightScale);
                    node.transform.SetParent(resourceParent, false);

                    var holder = node.AddComponent<ResourceHolder>();
                    holder.resourceType = res.resourceType;
                    holder.resourceSO = res;

                    allResources.Add(node);
                }
            }
        }

        private GameObject CreateResourceVisual(ResourceNodeSO res, Vector3 worldPos, float heightScale)
        {
            // 如果有自定义预制体，直接实例化
            if (res.prefab != null)
            {
                var prefabGo = Instantiate(res.prefab, worldPos, Quaternion.identity);
                prefabGo.name = res.displayName;
                float randomScale = Mathf.Lerp(res.minHeight, res.maxHeight, (float)rng.NextDouble());
                prefabGo.transform.localScale = Vector3.one * randomScale;
                return prefabGo;
            }

            GameObject go2 = new GameObject(res.displayName);
            go2.transform.position = worldPos;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Standard");
            var go = go2;

            switch (res.resourceType)
            {
                case ResourceType.Tree:
                    // Trunk
                    var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    trunk.name = "Trunk";
                    trunk.transform.SetParent(go.transform, false);
                    trunk.transform.localScale = new Vector3(0.15f, heightScale * 0.4f, 0.15f);
                    trunk.transform.localPosition = new Vector3(0, heightScale * 0.2f, 0);
                    var trunkMat = new Material(shader);
                    trunkMat.color = new Color(0.35f, 0.22f, 0.10f);
                    trunk.GetComponent<MeshRenderer>().material = trunkMat;
                    if (Application.isPlaying) Destroy(trunk.GetComponent<Collider>()); else DestroyImmediate(trunk.GetComponent<Collider>());

                    // Foliage (cone)
                    var foliage = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    foliage.name = "Foliage";
                    foliage.transform.SetParent(go.transform, false);
                    foliage.transform.localScale = new Vector3(0.6f, heightScale * 0.4f, 0.6f);
                    foliage.transform.localPosition = new Vector3(0, heightScale * 0.65f, 0);
                    var leafMat = new Material(shader);
                    leafMat.color = res.primaryColor;
                    foliage.GetComponent<MeshRenderer>().material = leafMat;
                    if (Application.isPlaying) Destroy(foliage.GetComponent<Collider>()); else DestroyImmediate(foliage.GetComponent<Collider>());
                    break;

                case ResourceType.Stone:
                    // Cluster of small rocks
                    int rockCount = 2 + rng.Next(3);
                    for (int i = 0; i < rockCount; i++)
                    {
                        var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rock.name = $"Rock_{i}";
                        rock.transform.SetParent(go.transform, false);
                        float s = 0.2f + (float)rng.NextDouble() * 0.3f;
                        rock.transform.localScale = new Vector3(s, s * 0.7f, s);
                        float ox = (float)(rng.NextDouble() - 0.5) * 0.5f;
                        float oz = (float)(rng.NextDouble() - 0.5) * 0.5f;
                        rock.transform.localPosition = new Vector3(ox, s * 0.35f, oz);
                        rock.transform.rotation = Random.rotation;
                        var rockMat = new Material(shader);
                        rockMat.color = res.primaryColor;
                        rock.GetComponent<MeshRenderer>().material = rockMat;
                        if (Application.isPlaying) Destroy(rock.GetComponent<Collider>()); else DestroyImmediate(rock.GetComponent<Collider>());
                    }
                    break;

                case ResourceType.Iron:
                    // Dark metallic deposit
                    var iron = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    iron.name = "IronDeposit";
                    iron.transform.SetParent(go.transform, false);
                    iron.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
                    iron.transform.localPosition = new Vector3(0, 0.17f, 0);
                    iron.transform.rotation = Random.rotation;
                    var ironMat = new Material(shader);
                    ironMat.color = res.primaryColor;
                    ironMat.SetFloat("_Smoothness", 0.6f);
                    iron.GetComponent<MeshRenderer>().material = ironMat;
                    if (Application.isPlaying) Destroy(iron.GetComponent<Collider>()); else DestroyImmediate(iron.GetComponent<Collider>());

                    // Add a couple smaller bits
                    for (int i = 0; i < 2; i++)
                    {
                        var bit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bit.name = $"IronBit_{i}";
                        bit.transform.SetParent(go.transform, false);
                        bit.transform.localScale = new Vector3(0.2f, 0.15f, 0.2f);
                        float ox = (float)(rng.NextDouble() - 0.5) * 0.6f;
                        float oz = (float)(rng.NextDouble() - 0.5) * 0.6f;
                        bit.transform.localPosition = new Vector3(ox, 0.08f, oz);
                        bit.transform.rotation = Random.rotation;
                        bit.GetComponent<MeshRenderer>().material = new Material(ironMat);
                        if (Application.isPlaying) Destroy(bit.GetComponent<Collider>()); else DestroyImmediate(bit.GetComponent<Collider>());
                    }
                    break;
            }

            return go;
        }

        public void Clear()
        {
            foreach (var go in allResources)
            {
                if (go != null) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
            }
            allResources.Clear();
        }

        /// <summary>Set seed and re-scatter.</summary>
        public void SetSeed(int newSeed)
        {
            seed = newSeed;
        }
    }

    public class ResourceHolder : MonoBehaviour
    {
        public ResourceType resourceType;
        public ResourceNodeSO resourceSO;
    }
}
