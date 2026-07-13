using UnityEngine;
using System.Reflection;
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
            EnsureWiring();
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

            // 清理旧的建筑
            if (buildingSystem != null)
            {
                var buildingsGO = GameObject.Find("Buildings");
                if (buildingsGO != null) Destroy(buildingsGO);
            }

            // 强制 GC 清理编辑模式残留
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
        }

        /// <summary>运行时确保所有引用正确接线</summary>
        private void EnsureWiring()
        {
            // 如果有 config，从中获取 biomeRegistry 并接线
            BiomeRegistrySO biomeRegistry = null;
            if (config != null)
            {
                biomeRegistry = config.biomeRegistry;
                if (terrainData == null && config.terrainConfig != null)
                    terrainData = config.terrainConfig;
            }

            if (terrainGenerator != null && biomeRegistry != null)
            {
                var brField = typeof(TerrainGenerator).GetField("biomeRegistry",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                brField?.SetValue(terrainGenerator, biomeRegistry);
            }

            if (terrainMesh != null && biomeRegistry != null)
            {
                var brField = typeof(TerrainMeshGenerator).GetField("biomeRegistry",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                brField?.SetValue(terrainMesh, biomeRegistry);
            }

            if (terrainMesh != null && terrainData != null)
            {
                terrainMesh.seaLevel = terrainData.seaLevel;
                terrainMesh.heightScale = terrainData.heightScale;
            }

            // 接线 ResourceScatterer
            if (resourceScatterer != null)
            {
                var rsType = typeof(ResourceScatterer);
                var tgField = rsType.GetField("terrainGenerator", BindingFlags.NonPublic | BindingFlags.Instance);
                if (tgField != null && tgField.GetValue(resourceScatterer) == null)
                    tgField.SetValue(resourceScatterer, terrainGenerator);

                var tmField = rsType.GetField("terrainMesh", BindingFlags.NonPublic | BindingFlags.Instance);
                if (tmField != null && tmField.GetValue(resourceScatterer) == null)
                    tmField.SetValue(resourceScatterer, terrainMesh);

                // 接线资源配置
                if (config != null && config.resources != null && config.resources.Length > 0)
                {
                    var trField = rsType.GetField("treeResource", BindingFlags.NonPublic | BindingFlags.Instance);
                    var srField = rsType.GetField("stoneResource", BindingFlags.NonPublic | BindingFlags.Instance);
                    trField?.SetValue(resourceScatterer, System.Array.Find(config.resources, r => r.typeId == 1));
                    srField?.SetValue(resourceScatterer, System.Array.Find(config.resources, r => r.typeId == 2));
                }
            }

            // 接线 ResourceHarvestSystem
            if (harvestSystem != null)
            {
                var hType = typeof(ResourceHarvestSystem);
                var tgField = hType.GetField("terrainGenerator", BindingFlags.NonPublic | BindingFlags.Instance);
                tgField?.SetValue(harvestSystem, terrainGenerator);

                var tmField = hType.GetField("terrainMesh", BindingFlags.NonPublic | BindingFlags.Instance);
                tmField?.SetValue(harvestSystem, terrainMesh);

                var rsField = hType.GetField("resourceScatterer", BindingFlags.NonPublic | BindingFlags.Instance);
                rsField?.SetValue(harvestSystem, resourceScatterer);

                var invField = hType.GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance);
                invField?.SetValue(harvestSystem, inventory);
            }

            // 接线 BuildingEconomySystem
            if (economySystem != null)
            {
                var eType = typeof(BuildingEconomySystem);
                var invField = eType.GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance);
                invField?.SetValue(economySystem, inventory);

                var bsField = eType.GetField("buildingSystem", BindingFlags.NonPublic | BindingFlags.Instance);
                bsField?.SetValue(economySystem, buildingSystem);
            }

            // 接线 GridBuildingSystem 的库存引用
            if (buildingSystem != null)
            {
                var type = typeof(GridBuildingSystem);
                var invField = type.GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance);
                invField?.SetValue(buildingSystem, inventory);

                var ecoField = type.GetField("economySystem", BindingFlags.NonPublic | BindingFlags.Instance);
                ecoField?.SetValue(buildingSystem, economySystem);
            }

            // 接线 CitizenSystem
            if (citizenSystem != null)
            {
                var cType = typeof(CitizenSystem);
                var invField = cType.GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance);
                invField?.SetValue(citizenSystem, inventory);

                var ecoField = cType.GetField("economySystem", BindingFlags.NonPublic | BindingFlags.Instance);
                ecoField?.SetValue(citizenSystem, economySystem);
            }

            // 接线 SurvivalSystem
            if (survivalSystem != null)
            {
                var sType = typeof(SurvivalSystem);
                var invField = sType.GetField("inventory", BindingFlags.NonPublic | BindingFlags.Instance);
                invField?.SetValue(survivalSystem, inventory);

                var citField = sType.GetField("citizenSystem", BindingFlags.NonPublic | BindingFlags.Instance);
                citField?.SetValue(survivalSystem, citizenSystem);

                var dnField = sType.GetField("dayNightCycle", BindingFlags.NonPublic | BindingFlags.Instance);
                dnField?.SetValue(survivalSystem, dayNightCycle);
            }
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
