using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Terrain
{
    public enum TerrainTool
    {
        None,
        Raise,
        Lower,
        Flatten,
        Smooth,
        Flood
    }

    /// <summary>
    /// Brush-based real-time terrain editing via raycast on the 3D terrain mesh.
    /// </summary>
    public class TerrainEditor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private Camera mainCamera;

        [Header("Brush Settings")]
        public TerrainTool currentTool = TerrainTool.None;
        public float brushRadius = 3f;
        public float brushStrength = 0.02f;
        public bool continuousEdit = true;

        private GameObject brushIndicator;
        private Projector brushProjector;
        private bool isActive;

        public bool IsActive => isActive;
        public TerrainTool CurrentTool => currentTool;

        public event System.Action<bool> OnEditorActiveChanged;
        public event System.Action<TerrainTool> OnToolChanged;

        public void SetActive(bool active)
        {
            isActive = active;
            if (active)
            {
                EnsureBrushIndicator();
                if (brushIndicator != null) brushIndicator.SetActive(true);
            }
            else
            {
                currentTool = TerrainTool.None;
                if (brushIndicator != null) brushIndicator.SetActive(false);
            }
            OnEditorActiveChanged?.Invoke(isActive);
        }

        public void SetTool(TerrainTool tool)
        {
            currentTool = tool;
            OnToolChanged?.Invoke(tool);
        }

        private void Update()
        {
            if (!isActive) return;

            UpdateBrushIndicator();

            bool mouseDown = continuousEdit ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);

            if (mouseDown && !IsMouseOverUI())
            {
                ApplyBrush();
            }
        }

        private Vector2Int? RaycastGridFromMouse()
        {
            if (mainCamera == null || terrainMesh == null) return null;
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            var collider = terrainMesh.GetComponent<MeshCollider>();
            if (collider != null && collider.Raycast(ray, out RaycastHit hit, 500f))
            {
                return terrainMesh.WorldToGrid(hit.point);
            }
            return null;
        }

        private void ApplyBrush()
        {
            Vector2Int? gridPos = RaycastGridFromMouse();
            if (!gridPos.HasValue) return;

            int cx = gridPos.Value.x;
            int cy = gridPos.Value.y;
            int r = Mathf.CeilToInt(brushRadius);

            bool edited = false;

            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx;
                    int y = cy + dy;
                    if (x < 0 || x >= terrainGenerator.Width || y < 0 || y >= terrainGenerator.Height)
                        continue;

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > brushRadius) continue;

                    // Smooth falloff: 1 at center, 0 at edge
                    float falloff = 1f - Mathf.Clamp01(dist / brushRadius);
                    falloff = falloff * falloff; // Quadratic falloff for smoother edges

                    switch (currentTool)
                    {
                        case TerrainTool.Raise:
                            terrainGenerator.ModifyHeight(x, y, brushStrength * falloff);
                            edited = true;
                            break;
                        case TerrainTool.Lower:
                            terrainGenerator.ModifyHeight(x, y, -brushStrength * falloff);
                            edited = true;
                            break;
                        case TerrainTool.Flatten:
                            float target = terrainGenerator.GetHeight(cx, cy);
                            terrainGenerator.FlattenTowards(x, y, target, brushStrength * 5f * falloff);
                            edited = true;
                            break;
                        case TerrainTool.Smooth:
                            terrainGenerator.SmoothCell(x, y, brushStrength * 5f * falloff);
                            edited = true;
                            break;
                        case TerrainTool.Flood:
                            if (falloff > 0.3f)
                            {
                                terrainGenerator.FloodCell(x, y);
                                edited = true;
                            }
                            break;
                    }
                }
            }

            if (edited)
            {
                terrainMesh.RebuildMesh();
            }
        }

        private void EnsureBrushIndicator()
        {
            if (brushIndicator != null) return;

            brushIndicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            brushIndicator.name = "BrushIndicator";
            brushIndicator.transform.localScale = new Vector3(brushRadius * 2f, 0.01f, brushRadius * 2f);

            // Make it semi-transparent
            var mr = brushIndicator.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = new Color(1f, 1f, 0f, 0.3f);
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_Blend", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mr.material = mat;

            // Remove collider
            var col = brushIndicator.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        private void UpdateBrushIndicator()
        {
            if (brushIndicator == null) return;

            // Update scale if brush radius changed
            brushIndicator.transform.localScale = new Vector3(brushRadius * 2f, 0.01f, brushRadius * 2f);

            Vector2Int? gridPos = RaycastGridFromMouse();
            if (gridPos.HasValue)
            {
                Vector3 worldPos = terrainMesh.GridToWorldCenter(gridPos.Value.x, gridPos.Value.y);
                worldPos.y += 0.2f;
                brushIndicator.transform.position = worldPos;

                // Color based on tool
                var mr = brushIndicator.GetComponent<MeshRenderer>();
                if (mr != null && mr.material != null)
                {
                    Color c = currentTool switch
                    {
                        TerrainTool.Raise => new Color(0f, 1f, 0f, 0.3f),
                        TerrainTool.Lower => new Color(1f, 0.3f, 0f, 0.3f),
                        TerrainTool.Flatten => new Color(0.3f, 0.6f, 1f, 0.3f),
                        TerrainTool.Smooth => new Color(0.8f, 0.8f, 0.8f, 0.3f),
                        TerrainTool.Flood => new Color(0f, 0.5f, 1f, 0.3f),
                        _ => new Color(1f, 1f, 0f, 0.3f),
                    };
                    mr.material.color = c;
                }
            }
        }

        private static bool IsMouseOverUI()
        {
            return Input.mousePosition.x < 240 && Input.mousePosition.y > Screen.height - 520;
        }
    }
}
