using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.UI;
using GridMap.Economy;
using GridMap.Citizens;
using GridMap.Survival;
using GridMap.WorldTime;
using GridMap.Module.Config;

namespace GridMap.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("配置")]
        [SerializeField] private GridMapConfigSO config;
        [Header("地形")]
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;

        [Header("地形编辑")]
        [SerializeField] private TerrainEditor terrainEditor;

        [Header("资源")]
        [SerializeField] private ResourceScatterer resourceScatterer;
        [SerializeField] private ResourceHarvestSystem harvestSystem;
        [SerializeField] private ResourceInventory inventory;

        [Header("建筑")]
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private BuildingEconomySystem economySystem;
        [SerializeField] private GameUI gameUI;

        [Header("居民")]
        [SerializeField] private CitizenSystem citizenSystem;

        [Header("时间与生存")]
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private SurvivalSystem survivalSystem;

        [Header("相机")]
        [SerializeField] private CameraController.TopDownCameraController cameraController;

        private void Start()
        {
            CleanupScene();
            GenerateTerrain();
            ScatterResources();
            InitializeSystems();
            CenterCamera();
        }

        /// <summary>清理场景中残留的旧 GameObject（编辑模式预览残留）</summary>
        private void CleanupScene()
        {
            // 清理旧的 Resources 父对象
            if (resourceScatterer != null)
            {
                for (int i = resourceScatterer.transform.childCount - 1; i >= 0; i--)
                {
                    var child = resourceScatterer.transform.GetChild(i);
                    if (child != null) Destroy(child.gameObject);
                }
            }

            // 清理旧建筑 (使用公共方法，不再用 GameObject.Find)
            if (buildingSystem != null)
                buildingSystem.ClearAllBuildings();

            // 强制 GC 清理编辑模式残留
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
        }

        private void GenerateTerrain()
        {
            if (terrainGenerator == null || terrainData == null)
            {
                Debug.LogError("[GameManager] TerrainGenerator 或 TerrainData 未配置！");
                return;
            }

            terrainGenerator.Generate();

            if (terrainMesh != null)
                terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, terrainData.effectiveSeed);
        }

        private void ScatterResources()
        {
            if (resourceScatterer == null) return;
            resourceScatterer.startingAreaCenter = new Vector2Int(terrainGenerator.Width / 2, terrainGenerator.Height / 2);
            resourceScatterer.startingAreaRadius = terrainData.startingAreaRadius;
            resourceScatterer.SetSeed(terrainData.effectiveSeed);
            resourceScatterer.globalDensity = terrainData.resourceDensity;
            resourceScatterer.Scatter();
        }

        private void InitializeSystems()
        {
            if (gameUI != null)
                gameUI.Initialize(buildingSystem, terrainEditor, terrainGenerator, terrainMesh, resourceScatterer);
            if (gameUI != null && inventory != null)
                gameUI.SetInventory(inventory);
            if (gameUI != null && citizenSystem != null)
                gameUI.SetCitizenSystem(citizenSystem);
            if (gameUI != null && dayNightCycle != null)
                gameUI.SetDayNightCycle(dayNightCycle);
            if (gameUI != null && survivalSystem != null)
                gameUI.SetSurvivalSystem(survivalSystem);
        }

        private void CenterCamera()
        {
            if (cameraController == null) return;
            float coreW = terrainData.coreWidth;
            float coreH = terrainData.coreHeight;
            int border = terrainData.effectiveBorderWidth;
            float cx = border + coreW / 2f;
            float cz = border + coreH / 2f;
            cameraController.SetBounds(coreW + border, coreH + border, border);

            // Set appropriate zoom distance based on map size
            float mapDiagonal = Mathf.Sqrt(coreW * coreW + coreH * coreH);
            float targetDistance = Mathf.Clamp(mapDiagonal * 0.2f, 15f, 50f);
            cameraController.SetDistance(targetDistance);
            cameraController.FocusOn(new Vector3(cx, 0, cz));
        }
    }
}
