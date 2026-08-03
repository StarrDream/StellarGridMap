using UnityEngine;
using System.Collections;
using GridMap.Terrain;
using GridMap.Generation;
using GridMap.Building;

namespace GridMap.Economy
{
    /// <summary>
    /// Click-to-harvest system. Raycasts terrain on left-click, looks up resource nodes,
    /// harvests amounts, depletes nodes, updates RuntimeModificationLayer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ResourceHarvestSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private ResourceScatterer resourceScatterer;
        [SerializeField] private ResourceInventory inventory;
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private TerrainEditor terrainEditor;
        [SerializeField] private TypeDefRegistrySO resourceTypeRegistry;

        [Header("Harvest Settings")]
        [SerializeField] private float maxRaycastDistance = 500f;
        [SerializeField] private int harvestPerClick = 1;
        [SerializeField] private float harvestCooldown = 0.15f;

        [Header("Floating Text")]
        [SerializeField] private float floatTextDuration = 1.2f;
        [SerializeField] private float floatTextHeight = 2f;

        [Header("Dust Effect")]
        [SerializeField] private int dustParticleCount = 12;

        private Camera cam;
        private float lastHarvestTime;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                if (Time.time - lastHarvestTime < harvestCooldown) return;
                TryHarvestAtMouse();
            }
        }

        private void TryHarvestAtMouse()
        {
            Vector2Int? gridPos = RaycastGridFromMouse();
            if (!gridPos.HasValue) return;

            // Check if a building is being placed — defer to GridBuildingSystem
            if (buildingSystem != null && buildingSystem.IsPlacing) return;

            // Check if terrain editor is active
            if (terrainEditor != null && terrainEditor.IsActive) return;

            Vector2Int pos = gridPos.Value;
            if (!terrainGenerator.InBounds(pos.x, pos.y)) return;

            // Skip water
            if (terrainGenerator.IsWater(pos.x, pos.y)) return;

            // Check if there's a resource at this position via ResourceScatterer
            if (resourceScatterer == null || !resourceScatterer.HasResourceAt(pos)) return;

            lastHarvestTime = Time.time;
            HarvestResource(pos);
        }

        private void HarvestResource(Vector2Int gridPos)
        {
            // Determine resource type from scatterer
            int typeId = resourceScatterer.GetResourceTypeIdAt(gridPos);
            if (typeId <= 0) return;

            // Harvest amount (1 per click)
            int amount = harvestPerClick;

            // Add to inventory
            if (inventory != null)
                inventory.Add(typeId, amount);

            // Get world position for effects
            Vector3 worldPos = terrainMesh.GridToWorldCenter(gridPos.x, gridPos.y);
            worldPos.y = terrainMesh.GetCellWorldHeight(gridPos.x, gridPos.y);

            // Show floating text
            string resName = resourceTypeRegistry != null ? resourceTypeRegistry.GetName(typeId) : "资源";
            SpawnFloatingText(worldPos + Vector3.up * floatTextHeight, $"+{amount} {resName}");

            // Dust effect
            SpawnHarvestDust(worldPos);

            // Update RuntimeModificationLayer
            var runtimeMod = terrainGenerator.RuntimeMod;
            if (runtimeMod != null && !runtimeMod.IsResourceRemoved(gridPos))
                runtimeMod.RemoveResource(gridPos, Time.time);

            // Deplete visual instance
            resourceScatterer.HarvestAt(gridPos);

            // Play sound
            PlayHarvestSound(typeId);

            // Debug
            Debug.Log($"[Harvest] {resName} +{amount} at ({gridPos.x}, {gridPos.y}) | Inventory: {inventory?.Get(typeId) ?? 0}");
        }

        private Vector2Int? RaycastGridFromMouse()
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (terrainMesh != null && terrainMesh.Raycast(ray, out RaycastHit hit, maxRaycastDistance))
                return terrainMesh.WorldToGrid(hit.point);

            // Fallback: XZ plane at y=0
            float t = -ray.origin.y / ray.direction.y;
            if (t > 0 && t < maxRaycastDistance)
            {
                Vector3 point = ray.origin + ray.direction * t;
                return terrainMesh.WorldToGrid(point);
            }
            return null;
        }

        // ─── Floating Text ───

        private void SpawnFloatingText(Vector3 pos, string text)
        {
            var go = new GameObject("FloatText");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 20;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(1f, 0.95f, 0.4f);
            // Billboard
            go.transform.LookAt(cam.transform);
            go.transform.Rotate(0, 180, 0);
            StartCoroutine(FloatTextRoutine(go, floatTextDuration));
        }

        private IEnumerator FloatTextRoutine(GameObject go, float duration)
        {
            Vector3 startPos = go.transform.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                go.transform.position = startPos + Vector3.up * (t * 1.5f);
                // Fade
                if (go.TryGetComponent<TextMesh>(out var tm))
                {
                    var c = tm.color;
                    c.a = 1f - t;
                    tm.color = c;
                }
                // Keep facing camera
                if (cam != null)
                {
                    go.transform.LookAt(cam.transform);
                    go.transform.Rotate(0, 180, 0);
                }
                yield return null;
            }
            Destroy(go);
        }

        // ─── Dust Effect ───

        private void SpawnHarvestDust(Vector3 pos)
        {
            var dustGO = new GameObject("HarvestDust");
            dustGO.transform.position = pos;
            var ps = dustGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(0.7f, 0.65f, 0.5f, 0.7f);
            main.startSize = 0.15f;
            main.startLifetime = 0.4f;
            main.maxParticles = dustParticleCount;
            main.simulationSpeed = 2f;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0;
            emission.burstCount = 1;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, (short)dustParticleCount));
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.4f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            Destroy(dustGO, 1f);
        }

        // ─── Sound ───

        private void PlayHarvestSound(int typeId)
        {
            // Procedural click sound via AudioSource
            var src = GetComponent<AudioSource>();
            if (src == null) return;
            // Simple pitch variation: look up resource display name for variation
            string rn = resourceTypeRegistry != null ? resourceTypeRegistry.GetName(typeId) : "";
            float pitch = rn == "树木" ? 1.0f : rn == "石头" ? 0.7f : 0.85f;
            src.pitch = pitch;
            src.PlayOneShot(src.clip, 0.5f);
        }

        // ─── UI Check ───

        private static bool IsPointerOverUI()
        {
            return UnityEngine.EventSystems.EventSystem.current != null &&
                   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
    }
}
