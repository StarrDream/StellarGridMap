using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Economy;
using GridMap.Citizens;

namespace GridMap.Building
{
    /// <summary>
    /// 3D grid-based building placement with ghost preview and terrain flattening.
    /// </summary>
    public class GridBuildingSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private ResourceInventory inventory;
        [SerializeField] private BuildingEconomySystem economySystem;
        [SerializeField] private TypeDefRegistrySO categoryRegistry;
        [SerializeField] private TypeDefRegistrySO resourceTypeRegistry;

        [Header("Available Buildings")]
        [SerializeField] private BuildingDataSO[] availableBuildings;

        [Header("Building Parent")]
        [SerializeField] private Transform buildingParent;

        [Header("Placement FX")]
        [SerializeField] private float dropAnimationDuration = 0.35f;
        [SerializeField] private float dropHeight = 3f;

        private BuildingDataSO currentBuilding;
        private Vector2Int currentSize;
        private Vector2Int currentGridPos;
        private bool isPlacing;
        private bool isRotated;

        private GameObject ghostParent;
        private List<MeshRenderer> ghostRenderers = new List<MeshRenderer>();
        private string lastCostHint;

        private readonly HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, GameObject> placedBuildings = new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, float> originalHeights = new Dictionary<Vector2Int, float>();

        public bool IsPlacing => isPlacing;
        public BuildingDataSO[] AvailableBuildings => availableBuildings;
        public int PlacedCount => placedBuildings.Count;

        public event System.Action<BuildingDataSO, Vector2Int> OnBuildingPlaced;
        public event System.Action<bool> OnPlacementModeChanged;

        private void Update()
        {
            if (!isPlacing) return;

            UpdateGhost();

            if (Input.GetMouseButtonDown(0) && !IsMouseOverUI())
                TryPlace();

            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
                CancelPlacement();

            if (Input.GetKeyDown(KeyCode.R))
            {
                isRotated = !isRotated;
                currentSize = isRotated
                    ? new Vector2Int(currentBuilding.size.y, currentBuilding.size.x)
                    : new Vector2Int(currentBuilding.size.x, currentBuilding.size.y);
                RebuildGhost();
            }
        }

        public void StartPlacement(BuildingDataSO building)
        {
            if (building == null) return;
            currentBuilding = building;
            isRotated = false;
            currentSize = building.size;
            isPlacing = true;
            if (buildingParent == null)
            {
                buildingParent = new GameObject("Buildings").transform;
                buildingParent.SetParent(transform, false);
            }
            CreateGhost();
            OnPlacementModeChanged?.Invoke(true);
        }

        public void CancelPlacement()
        {
            isPlacing = false;
            currentBuilding = null;
            ClearGhost();
            OnPlacementModeChanged?.Invoke(false);
        }

        private Vector2Int? RaycastGridFromMouse()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (terrainMesh != null && terrainMesh.Raycast(ray, out RaycastHit hit, 500f))
                return terrainMesh.WorldToGrid(hit.point);
            float planeY = 0f;
            float t = (planeY - ray.origin.y) / ray.direction.y;
            if (t > 0 && t < 500f)
            {
                Vector3 point = ray.origin + ray.direction * t;
                return terrainMesh.WorldToGrid(point);
            }
            return null;
        }

        private void UpdateGhost()
        {
            Vector2Int? gridPos = RaycastGridFromMouse();
            if (!gridPos.HasValue) return;

            currentGridPos = gridPos.Value;
            UpdateGhostPosition(currentGridPos);

            bool valid = CanPlace(currentGridPos);
            Color c = valid ? currentBuilding.validColor : currentBuilding.invalidColor;
            foreach (var mr in ghostRenderers)
            {
                if (mr != null)
                {
                    foreach (var mat in mr.materials)
                        mat.color = c;
                }
            }

            // Slight floating animation
            if (ghostParent != null)
            {
                float bob = Mathf.Sin(Time.time * 3f) * 0.08f;
                var pos = ghostParent.transform.position;
                pos.y += bob * Time.deltaTime * 10f;
            }
        }

        private void UpdateGhostPosition(Vector2Int gridPos)
        {
            if (ghostParent == null) return;
            Vector3 center = terrainMesh.GridToWorldCenter(gridPos.x, gridPos.y);
            float offsetX = (currentSize.x - 1) * 0.5f;
            float offsetZ = (currentSize.y - 1) * 0.5f;
            center.x += offsetX;
            center.z += offsetZ;
            ghostParent.transform.position = center;
        }

        private bool CanPlace(Vector2Int origin)
        {
            float minHeight = float.MaxValue;
            float maxHeight = float.MinValue;

            for (int dx = 0; dx < currentSize.x; dx++)
            {
                for (int dy = 0; dy < currentSize.y; dy++)
                {
                    Vector2Int cell = new Vector2Int(origin.x + dx, origin.y + dy);
                    if (occupiedCells.Contains(cell)) return false;

                    if (terrainGenerator != null)
                    {
                        int cellBiome = terrainGenerator.GetBiomeId(cell.x, cell.y);
                        switch (currentBuilding.zoneRule)
                        {
                            case BuildZoneRule.任一匹配:
                                if (!BiomeRegistrySO.Contains(cellBiome, currentBuilding.requiredBiomes)) return false;
                                break;
                            case BuildZoneRule.排除地貌:
                                if (BiomeRegistrySO.Contains(cellBiome, currentBuilding.forbiddenBiomes)) return false;
                                break;
                            case BuildZoneRule.必须水域:
                                if (!terrainGenerator.IsWater(cell.x, cell.y)) return false;
                                break;
                            case BuildZoneRule.必须邻水:
                                bool hasWater = false;
                                for (int ax = -1; ax <= 1 && !hasWater; ax++)
                                    for (int ay = -1; ay <= 1 && !hasWater; ay++)
                                    {
                                        if (ax == 0 && ay == 0) continue;
                                        if (terrainGenerator.IsWater(cell.x + ax, cell.y + ay)) hasWater = true;
                                    }
                                if (!hasWater) return false;
                                break;
                            case BuildZoneRule.全部匹配:
                                if (!BiomeRegistrySO.Contains(cellBiome, currentBuilding.requiredBiomes)) return false;
                                break;
                        }
                    }

                    float h = terrainMesh.GetCellWorldHeight(cell.x, cell.y);
                    if (h < minHeight) minHeight = h;
                    if (h > maxHeight) maxHeight = h;
                }
            }

            float diff = maxHeight - minHeight;
            if (diff > currentBuilding.maxSlopeDiff) return false;

            // ─── Resource cost check ───
            if (inventory != null && currentBuilding.costTypeIds != null && currentBuilding.costTypeIds.Length > 0)
            {
                if (!inventory.CanAffordAll(currentBuilding.costTypeIds, currentBuilding.costAmounts))
                    return false;
            }

            return true;
        }

        private void TryPlace()
        {
            if (!CanPlace(currentGridPos)) return;

            // Consume resource costs before placing
            if (inventory != null && currentBuilding.costTypeIds != null && currentBuilding.costTypeIds.Length > 0)
            {
                if (!inventory.TryConsumeAll(currentBuilding.costTypeIds, currentBuilding.costAmounts))
                    return; // Should not happen (CanPlace already checked), but failsafe
            }

            PlaceBuilding(currentGridPos);
            CancelPlacement();
        }

        /// <summary>Place building at grid position. Public for API use (replaces reflection).</summary>
        public void PlaceBuilding(Vector2Int origin)
        {
            // ─── 1. 计算平台高度 ───
            float sumHeight = 0f;
            int countCells = 0;
            for (int dx = 0; dx < currentSize.x; dx++)
                for (int dy = 0; dy < currentSize.y; dy++)
                {
                    sumHeight += terrainMesh.GetCellWorldHeight(origin.x + dx, origin.y + dy);
                    countCells++;
                }
            float platformHeight = sumHeight / countCells;

            // ─── 2. 平整地形 ───
            FlattenTerrainForBuilding(origin, currentSize, platformHeight);

            // ─── 3. 重建地形网格 ───
            terrainMesh.RebuildChunksAround(origin.x, origin.y, 1);

            // ─── 4. 放置建筑 ───
            Vector3 center = terrainMesh.GridToWorldCenter(origin.x, origin.y);
            float offsetX = (currentSize.x - 1) * 0.5f;
            float offsetZ = (currentSize.y - 1) * 0.5f;
            center.x += offsetX;
            center.z += offsetZ;
            center.y = platformHeight;

            GameObject buildingGO = CreateBuildingGameObject(currentBuilding, center, currentSize, isRotated);
            if (buildingParent == null)
            {
                buildingParent = new GameObject("Buildings").transform;
                buildingParent.SetParent(transform, false);
            }
            buildingGO.transform.SetParent(buildingParent, false);

            var holder = buildingGO.AddComponent<BuildingDataHolder>();
            holder.data = currentBuilding;
            holder.placedSize = currentSize;

            // ─── 注册经济数据 ───
            if (economySystem != null && currentBuilding.availableRecipes != null && currentBuilding.availableRecipes.Length > 0)
            {
                var ecoData = buildingGO.AddComponent<BuildingEconomyData>();
                ecoData.buildingDef = currentBuilding;
                ecoData.gridPosition = origin;
                ecoData.gridSize = currentSize;
                ecoData.isRotated = isRotated;
                economySystem.RegisterBuilding(ecoData);

                // 检查是否为住宅建筑（分类名为"住房"或配方输出食物）
                bool isResidential = currentBuilding.categoryName == "住房";
                if (!isResidential && currentBuilding.availableRecipes != null)
                {
                    foreach (var recipe in currentBuilding.availableRecipes)
                    {
                        if (recipe != null && recipe.outputTypeNames != null)
                        {
                            for (int oi = 0; oi < recipe.outputTypeNames.Length; oi++)
                                if (recipe.outputTypeNames[oi] == "食物") { isResidential = true; break; }
                            if (isResidential) break;
                        }
                    }
                }
                if (isResidential)
                {
                    var housing = buildingGO.AddComponent<CitizenHousing>();
                    housing.housingCapacity = currentBuilding.maxWorkers;
                }
            }

            // ─── 记录运行时修改 ───
            var runtimeMod = terrainGenerator?.RuntimeMod;
            if (runtimeMod != null)
                runtimeMod.PlaceBuilding(origin, currentBuilding.categoryId, currentBuilding.categoryId, currentSize);

            for (int dx = 0; dx < currentSize.x; dx++)
                for (int dy = 0; dy < currentSize.y; dy++)
                    occupiedCells.Add(new Vector2Int(origin.x + dx, origin.y + dy));

            placedBuildings[origin] = buildingGO;

            // ─── 5. 掉落动画 ───
            StartCoroutine(DropAnimation(buildingGO, center.y));

            OnBuildingPlaced?.Invoke(currentBuilding, origin);
        }

        /// <summary>
        /// 平整建筑足迹及周围 1 格的地形，形成自然缓坡。
        /// 记录原始高度供拆除时恢复。
        /// </summary>
        private void FlattenTerrainForBuilding(Vector2Int origin, Vector2Int size, float platformWorldY)
        {
            if (terrainGenerator == null) return;

            float targetNormalized = platformWorldY / terrainMesh.heightScale;
            int pad = 1; // 缓坡范围

            for (int dy = -pad; dy < size.y + pad; dy++)
            {
                for (int dx = -pad; dx < size.x + pad; dx++)
                {
                    int gx = origin.x + dx;
                    int gy = origin.y + dy;
                    if (gx < 0 || gx >= terrainGenerator.Width || gy < 0 || gy >= terrainGenerator.Height) continue;

                    // 记录原始高度
                    var key = new Vector2Int(gx, gy);
                    if (!originalHeights.ContainsKey(key))
                        originalHeights[key] = terrainGenerator.GetHeight(gx, gy);

                    // 判断是否在建筑足迹内
                    bool insideFootprint = dx >= 0 && dx < size.x && dy >= 0 && dy < size.y;

                    if (insideFootprint)
                    {
                        // 足迹内：直接拉平
                        terrainGenerator.SetHeight(gx, gy, targetNormalized);
                    }
                    else
                    {
                        // 缓坡区：按距离渐变
                        float distX = dx < 0 ? -dx : (dx >= size.x ? dx - size.x + 1 : 0);
                        float distY = dy < 0 ? -dy : (dy >= size.y ? dy - size.y + 1 : 0);
                        float dist = Mathf.Max(distX, distY);
                        float t = 1f - dist / (pad + 1f);
                        t = Mathf.Clamp01(t);
                        float currentH = terrainGenerator.GetHeight(gx, gy);
                        terrainGenerator.SetHeight(gx, gy, Mathf.Lerp(currentH, targetNormalized, t * 0.6f));
                    }
                }
            }
        }

        /// <summary>恢复被建筑平整过的地形高度</summary>
        private void RestoreTerrainForBuilding(Vector2Int origin, Vector2Int size)
        {
            if (terrainGenerator == null) return;
            int pad = 1;

            for (int dy = -pad; dy < size.y + pad; dy++)
            {
                for (int dx = -pad; dx < size.x + pad; dx++)
                {
                    int gx = origin.x + dx;
                    int gy = origin.y + dy;
                    var key = new Vector2Int(gx, gy);
                    if (originalHeights.TryGetValue(key, out float originalH))
                    {
                        terrainGenerator.SetHeight(gx, gy, originalH);
                        originalHeights.Remove(key);
                    }
                }
            }
            terrainMesh.RebuildChunksAround(origin.x, origin.y, 1);
        }

        private System.Collections.IEnumerator DropAnimation(GameObject go, float targetY)
        {
            float startY = targetY + dropHeight;
            float elapsed = 0f;
            var startPos = new Vector3(go.transform.position.x, startY, go.transform.position.z);
            var endPos = new Vector3(go.transform.position.x, targetY, go.transform.position.z);

            // Temporarily move up
            go.transform.position = startPos;

            while (elapsed < dropAnimationDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / dropAnimationDuration;
                // Ease-out bounce
                t = 1f - Mathf.Pow(1f - t, 3f);
                go.transform.position = Vector3.Lerp(startPos, endPos, t);
                yield return null;
            }
            go.transform.position = endPos;

            // Dust particle effect
            SpawnDustEffect(endPos);
        }

        private void SpawnDustEffect(Vector3 pos)
        {
            var dustGO = new GameObject("Dust");
            dustGO.transform.position = pos;
            var ps = dustGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(0.7f, 0.65f, 0.5f, 0.6f);
            main.startSize = 0.3f;
            main.startLifetime = 0.5f;
            main.maxParticles = 20;
            main.simulationSpeed = 2f;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0;
            emission.burstCount = 1;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, 20));
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.5f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            Destroy(dustGO, 1.5f);
        }

        private GameObject CreateBuildingGameObject(BuildingDataSO data, Vector3 worldPos, Vector2Int placedSize, bool rotated)
        {
            if (data.prefab != null)
            {
                var go = Instantiate(data.prefab, worldPos, rotated ? Quaternion.Euler(0, 90, 0) : Quaternion.identity);
                go.name = data.buildingName;
                return go;
            }

            // Fallback: simple box
            var fallback = new GameObject(data.buildingName);
            fallback.transform.position = worldPos;
            if (rotated) fallback.transform.rotation = Quaternion.Euler(0, 90, 0);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = data.color };
            mat.SetFloat("_Smoothness", 0.2f);
            AddPart(fallback, "Body", PrimitiveType.Cube,
                new Vector3(placedSize.x * 0.85f, data.height, placedSize.y * 0.85f),
                new Vector3(0, data.height * 0.5f, 0), mat);
            return fallback;
        }

        private GameObject AddPart(GameObject parent, string name, PrimitiveType type,
            Vector3 scale, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localScale = scale;
            go.transform.localPosition = localPos;
            go.GetComponent<MeshRenderer>().material = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            return go;
        }

        private void CreateGhost()
        {
            ClearGhost();
            ghostParent = new GameObject("BuildingGhost");

            // If building has a prefab, use its mesh for ghost
            if (currentBuilding.prefab != null)
            {
                var ghostGo = Instantiate(currentBuilding.prefab, ghostParent.transform, false);
                ghostGo.transform.localPosition = Vector3.zero;
                if (isRotated) ghostGo.transform.localRotation = Quaternion.Euler(0, 90, 0);
                // Make all renderers transparent
                foreach (var mr in ghostGo.GetComponentsInChildren<MeshRenderer>())
                {
                    var mat = new Material(mr.sharedMaterial);
                    mat.color = currentBuilding.validColor;
                    mr.material = mat;
                    ghostRenderers.Add(mr);
                }
                // Remove colliders
                foreach (var col in ghostGo.GetComponentsInChildren<Collider>())
                    DestroyImmediate(col);
            }
            else
            {
                // Fallback: box ghost
                for (int dx = 0; dx < currentSize.x; dx++)
                {
                    for (int dy = 0; dy < currentSize.y; dy++)
                    {
                        var cell = new GameObject($"Ghost_{dx}_{dy}");
                        cell.transform.SetParent(ghostParent.transform, false);
                        cell.transform.localPosition = new Vector3(
                            dx - (currentSize.x - 1) * 0.5f, 0,
                            dy - (currentSize.y - 1) * 0.5f);
                        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        box.transform.SetParent(cell.transform, false);
                        box.transform.localScale = new Vector3(0.9f, currentBuilding.height, 0.9f);
                        box.transform.localPosition = new Vector3(0, currentBuilding.height * 0.5f, 0);
                        var ghostMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                        ghostMat.color = currentBuilding.validColor;
                        ghostRenderers.Add(box.GetComponent<MeshRenderer>());
                        box.GetComponent<MeshRenderer>().material = ghostMat;
                        DestroyImmediate(box.GetComponent<Collider>());
                    }
                }
            }
        }

        private void RebuildGhost()
        {
            if (!isPlacing) return;
            CreateGhost();
        }

        private void ClearGhost()
        {
            if (ghostParent != null) DestroyImmediate(ghostParent);
            ghostParent = null;
            ghostRenderers.Clear();
        }

        public bool IsCellOccupied(Vector2Int cell) => occupiedCells.Contains(cell);

        /// <summary>Expose placed buildings dictionary for save/load (replaces reflection).</summary>
        public Dictionary<Vector2Int, GameObject> GetPlacedBuildings() => placedBuildings;

        /// <summary>Expose occupied cells for external queries (replaces reflection).</summary>
        public HashSet<Vector2Int> GetOccupiedCells() => occupiedCells;

        /// <summary>Clear all placed buildings and free occupied cells.</summary>
        public void ClearAllBuildings()
        {
            foreach (var kvp in placedBuildings)
            {
                if (kvp.Value != null)
                {
                    if (Application.isPlaying) Destroy(kvp.Value);
                    else DestroyImmediate(kvp.Value);
                }
            }
            placedBuildings.Clear();
            occupiedCells.Clear();
            originalHeights.Clear();
        }

        public BuildingDataSO GetBuildingAt(Vector2Int origin)
        {
            if (placedBuildings.TryGetValue(origin, out var go))
                return go.GetComponent<BuildingDataHolder>()?.data;
            return null;
        }

        public void RemoveBuilding(Vector2Int origin)
        {
            if (placedBuildings.TryGetValue(origin, out var go))
            {
                var holder = go.GetComponent<BuildingDataHolder>();
                Vector2Int size = holder != null ? holder.placedSize : new Vector2Int(1, 1);

                // Unregister economy data
                var ecoData = go.GetComponent<BuildingEconomyData>();
                if (ecoData != null && economySystem != null)
                    economySystem.UnregisterBuilding(ecoData);

                // Remove runtime modification
                var runtimeMod = terrainGenerator?.RuntimeMod;
                if (runtimeMod != null)
                    runtimeMod.RemoveBuilding(origin);

                // Restore terrain
                RestoreTerrainForBuilding(origin, size);

                for (int dx = 0; dx < size.x; dx++)
                    for (int dy = 0; dy < size.y; dy++)
                        occupiedCells.Remove(new Vector2Int(origin.x + dx, origin.y + dy));
                DestroyImmediate(go);
                placedBuildings.Remove(origin);
            }
        }

        private static bool IsMouseOverUI()
        {
            return UnityEngine.EventSystems.EventSystem.current != null &&
                   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
    }

    public class BuildingDataHolder : MonoBehaviour
    {
        public BuildingDataSO data;
        public Vector2Int placedSize;
    }
}
