using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Building
{
    /// <summary>
    /// 3D grid-based building placement using raycast on terrain mesh.
    /// Places 3D building GameObjects with ghost preview.
    /// </summary>
    public class GridBuildingSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private Camera mainCamera;

        [Header("Available Buildings")]
        [SerializeField] private BuildingDataSO[] availableBuildings;

        [Header("Building Parent")]
        [SerializeField] private Transform buildingParent;

        private BuildingDataSO currentBuilding;
        private Vector2Int currentSize;
        private Vector2Int currentGridPos;
        private bool isPlacing;
        private bool isRotated;

        private GameObject ghostParent;
        private List<MeshRenderer> ghostRenderers = new List<MeshRenderer>();

        private readonly HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, GameObject> placedBuildings = new Dictionary<Vector2Int, GameObject>();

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
                Debug.Log($"[GridBuildingSystem] 旋转: isRotated={isRotated}, currentSize={currentSize}");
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

            // Try mesh collider on terrain
            if (terrainMesh != null)
            {
                var collider = terrainMesh.GetComponent<MeshCollider>();
                if (collider != null && collider.Raycast(ray, out RaycastHit hit, 500f))
                {
                    return terrainMesh.WorldToGrid(hit.point);
                }
            }

            // Fallback: raycast against XZ plane at y=0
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
                if (mr != null) mr.material.color = c;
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

                    if (occupiedCells.Contains(cell))
                        return false;

                    if (terrainGenerator != null)
                    {
                        TerrainType cellType = terrainGenerator.GetTerrainType(cell.x, cell.y);

                        // 检查建造区域规则
                        switch (currentBuilding.zoneRule)
                        {
                            case BuildZoneRule.AnyOf:
                                bool found = false;
                                if (currentBuilding.requiredTerrain != null)
                                    foreach (var t in currentBuilding.requiredTerrain)
                                        if (cellType == t) { found = true; break; }
                                if (!found) return false;
                                break;

                            case BuildZoneRule.NotIn:
                                if (currentBuilding.forbiddenTerrain != null)
                                    foreach (var t in currentBuilding.forbiddenTerrain)
                                        if (cellType == t) return false;
                                break;

                            case BuildZoneRule.RequireWater:
                                if (cellType != TerrainType.DeepWater && cellType != TerrainType.ShallowWater)
                                    return false;
                                break;

                            case BuildZoneRule.AdjacentWater:
                                bool hasAdjacentWater = false;
                                for (int ax = -1; ax <= 1 && !hasAdjacentWater; ax++)
                                    for (int ay = -1; ay <= 1 && !hasAdjacentWater; ay++)
                                    {
                                        if (ax == 0 && ay == 0) continue;
                                        if (terrainGenerator.IsWater(cell.x + ax, cell.y + ay))
                                            hasAdjacentWater = true;
                                    }
                                if (!hasAdjacentWater) return false;
                                break;

                            case BuildZoneRule.AllOf:
                                bool allMatch = false;
                                if (currentBuilding.requiredTerrain != null)
                                    foreach (var t in currentBuilding.requiredTerrain)
                                        if (cellType == t) { allMatch = true; break; }
                                if (!allMatch) return false;
                                break;
                        }
                    }

                    float h = terrainMesh.GetCellWorldHeight(cell.x, cell.y);
                    if (h < minHeight) minHeight = h;
                    if (h > maxHeight) maxHeight = h;
                }
            }

            float diff = maxHeight - minHeight;
            if (diff > currentBuilding.maxSlopeDiff)
                return false;

            return true;
        }

        private void TryPlace()
        {
            if (CanPlace(currentGridPos))
                PlaceBuilding(currentGridPos);
            else
                Debug.Log("[GridBuildingSystem] 无法建造 — 地形不可用或落差过大。");
        }

        private void PlaceBuilding(Vector2Int origin)
        {
            Vector3 center = terrainMesh.GridToWorldCenter(origin.x, origin.y);
            float offsetX = (currentSize.x - 1) * 0.5f;
            float offsetZ = (currentSize.y - 1) * 0.5f;
            center.x += offsetX;
            center.z += offsetZ;

            GameObject buildingGO = CreateBuildingGameObject(currentBuilding, center, currentSize, isRotated);
            if (buildingParent == null)
            {
                buildingParent = new GameObject("Buildings").transform;
                buildingParent.SetParent(transform, false);
            }
            buildingGO.transform.SetParent(buildingParent, false);

            // Record the actual placed size (including rotation) for removal
            var holder = buildingGO.AddComponent<BuildingDataHolder>();
            holder.data = currentBuilding;
            holder.placedSize = currentSize;

            for (int dx = 0; dx < currentSize.x; dx++)
            {
                for (int dy = 0; dy < currentSize.y; dy++)
                {
                    occupiedCells.Add(new Vector2Int(origin.x + dx, origin.y + dy));
                }
            }

            placedBuildings[origin] = buildingGO;
            OnBuildingPlaced?.Invoke(currentBuilding, origin);
            Debug.Log($"[GridBuildingSystem] 放置 '{currentBuilding.buildingName}' 于 {origin}, 旋转={isRotated}, 尺寸={currentSize}。");
        }

        private GameObject CreateBuildingGameObject(BuildingDataSO data, Vector3 worldPos, Vector2Int placedSize, bool rotated)
        {
            // 如果有自定义预制体，直接实例化
            if (data.prefab != null)
            {
                var prefabGo = Instantiate(data.prefab, worldPos, rotated ? Quaternion.Euler(0, 90, 0) : Quaternion.identity);
                prefabGo.name = data.buildingName;
                return prefabGo;
            }

            GameObject go2 = new GameObject(data.buildingName);
            go2.transform.position = worldPos;
            if (rotated) go2.transform.rotation = Quaternion.Euler(0, 90, 0);
            var go = go2;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Standard");

            Material wallMat = new Material(shader);
            wallMat.color = data.color;
            wallMat.SetFloat("_Smoothness", 0.2f);

            Material roofMat = new Material(shader);
            roofMat.color = Color.Lerp(data.color, Color.black, 0.3f);
            roofMat.SetFloat("_Smoothness", 0.1f);

            Material detailMat = new Material(shader);
            detailMat.color = Color.Lerp(data.color, Color.white, 0.4f);

            float w = data.size.x * 0.85f;
            float d = data.size.y * 0.85f;
            float h = data.height;

            switch (data.category)
            {
                case BuildingCategory.Housing:
                case BuildingCategory.Production:
                    // Walls
                    AddPart(go, "Walls", PrimitiveType.Cube,
                        new Vector3(w, h, d), new Vector3(0, h * 0.5f, 0), wallMat);
                    // Pitched roof (rotated cube)
                    var roof = AddPart(go, "Roof", PrimitiveType.Cube,
                        new Vector3(w * 1.05f, 0.15f, d * 1.05f),
                        new Vector3(0, h + 0.08f, 0.15f), roofMat);
                    roof.transform.rotation = Quaternion.Euler(30, 0, 0);
                    // Chimney
                    AddPart(go, "Chimney", PrimitiveType.Cube,
                        new Vector3(0.15f, 0.4f, 0.15f),
                        new Vector3(w * 0.3f, h + 0.35f, -d * 0.2f), detailMat);
                    break;

                case BuildingCategory.Food:
                    // Low walls
                    AddPart(go, "Walls", PrimitiveType.Cube,
                        new Vector3(w, h, d), new Vector3(0, h * 0.5f, 0), wallMat);
                    // Field pattern on top
                    for (int fx = 0; fx < data.size.x; fx++)
                    {
                        for (int fy = 0; fy < data.size.y; fy++)
                        {
                            var cropMat = new Material(shader);
                            cropMat.color = Color.Lerp(new Color(0.5f, 0.7f, 0.2f), new Color(0.8f, 0.75f, 0.3f), Random.value);
                            AddPart(go, $"Crop_{fx}_{fy}", PrimitiveType.Cube,
                                new Vector3(0.35f, 0.15f, 0.35f),
                                new Vector3(fx - (data.size.x - 1) * 0.5f, h + 0.07f, fy - (data.size.y - 1) * 0.5f),
                                cropMat);
                        }
                    }
                    break;

                case BuildingCategory.Storage:
                    // Large warehouse
                    AddPart(go, "Walls", PrimitiveType.Cube,
                        new Vector3(w, h, d), new Vector3(0, h * 0.5f, 0), wallMat);
                    // Double-pitched roof
                    var roof1 = AddPart(go, "Roof1", PrimitiveType.Cube,
                        new Vector3(w * 1.05f, 0.2f, d * 0.55f),
                        new Vector3(0, h + 0.1f, d * 0.2f), roofMat);
                    roof1.transform.rotation = Quaternion.Euler(35, 0, 0);
                    var roof2 = AddPart(go, "Roof2", PrimitiveType.Cube,
                        new Vector3(w * 1.05f, 0.2f, d * 0.55f),
                        new Vector3(0, h + 0.1f, -d * 0.2f), roofMat);
                    roof2.transform.rotation = Quaternion.Euler(-35, 0, 0);
                    break;

                case BuildingCategory.Decorative:
                    // Well: circular base + small roof
                    var base_ = AddPart(go, "Base", PrimitiveType.Cylinder,
                        new Vector3(0.7f, 0.3f, 0.7f), new Vector3(0, 0.15f, 0), wallMat);
                    // Water inside
                    var waterMat = new Material(shader);
                    waterMat.color = new Color(0.15f, 0.35f, 0.6f, 0.8f);
                    var wellWater = AddPart(go, "WellWater", PrimitiveType.Cylinder,
                        new Vector3(0.5f, 0.05f, 0.5f), new Vector3(0, 0.28f, 0), waterMat);
                    // Posts + roof
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                        AddPart(go, $"Post_{i}", PrimitiveType.Cube,
                            new Vector3(0.08f, 0.8f, 0.08f),
                            new Vector3(Mathf.Cos(a) * 0.3f, 0.7f, Mathf.Sin(a) * 0.3f), detailMat);
                    }
                    var wellRoof = AddPart(go, "Roof", PrimitiveType.Cube,
                        new Vector3(0.7f, 0.1f, 0.7f), new Vector3(0, 1.15f, 0), roofMat);
                    wellRoof.transform.rotation = Quaternion.Euler(45, 0, 0);
                    break;
            }

            return go;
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
            if (col != null) Destroy(col);
            return go;
        }

        private void CreateGhost()
        {
            ClearGhost();
            ghostParent = new GameObject("BuildingGhost");

            for (int dx = 0; dx < currentSize.x; dx++)
            {
                for (int dy = 0; dy < currentSize.y; dy++)
                {
                    GameObject cell = new GameObject($"Ghost_{dx}_{dy}");
                    cell.transform.SetParent(ghostParent.transform, false);
                    cell.transform.localPosition = new Vector3(
                        dx - (currentSize.x - 1) * 0.5f, 0,
                        dy - (currentSize.y - 1) * 0.5f);

                    // Box visual
                    GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.transform.SetParent(cell.transform, false);
                    box.transform.localScale = new Vector3(0.9f, currentBuilding.height, 0.9f);
                    box.transform.localPosition = new Vector3(0, currentBuilding.height * 0.5f, 0);

                    Material ghostMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (ghostMat.shader == null || !ghostMat.shader.isSupported)
                        ghostMat = new Material(Shader.Find("Standard"));
                    ghostMat.color = currentBuilding.validColor;
                    ghostRenderers.Add(box.GetComponent<MeshRenderer>());
                    box.GetComponent<MeshRenderer>().material = ghostMat;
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
            if (ghostParent != null)
                Destroy(ghostParent);
            ghostParent = null;
            ghostRenderers.Clear();
        }

        public bool IsCellOccupied(Vector2Int cell) => occupiedCells.Contains(cell);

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
                Vector2Int size = holder != null ? holder.placedSize : go.GetComponent<BuildingDataHolder>()?.data.size ?? new Vector2Int(1, 1);
                for (int dx = 0; dx < size.x; dx++)
                    for (int dy = 0; dy < size.y; dy++)
                        occupiedCells.Remove(new Vector2Int(origin.x + dx, origin.y + dy));
                Destroy(go);
                placedBuildings.Remove(origin);
            }
        }

        private static bool IsMouseOverUI()
        {
            // IMGUI windows consume mouse input automatically,
            // but we also check if mouse is in left panel area
            return Input.mousePosition.x < 560 && Input.mousePosition.y < Screen.height - 40;
        }
    }

    /// <summary>Simple component to attach building data to a placed building.</summary>
    public class BuildingDataHolder : MonoBehaviour
    {
        public BuildingDataSO data;
        public Vector2Int placedSize;
    }
}
