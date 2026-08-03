using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using GridMap.Core;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.Economy;
using GridMap.Citizens;
using GridMap.Survival;
using GridMap.WorldTime;
using GridMap.UI;
using GridMap.CameraController;
using GridMap.Module.Config;
using GridMap.Module;

namespace GridMap.Module.Editor
{
    /// <summary>
    /// One-click setup menu for GridMap plugin.
    /// Creates all runtime GameObjects, wires references via SerializedObject, configures defaults.
    /// Menu: Tools/GridMap/一键安装
    /// </summary>
    public static class GridMapSetupMenu
    {
        [MenuItem("Tools/GridMap/一键安装运行时系统")]
        public static void SetupRuntimeSystems()
        {
            var refs = GridMapSceneRefs.Find();
            var gm = refs != null ? refs.gameManager : Object.FindObjectOfType<GameManager>();
            if (gm == null)
            {
                Debug.LogError("[GridMapSetup] GameManager not found in scene!");
                return;
            }

            var gmSO = new SerializedObject(gm);
            var config = gmSO.FindProperty("config").objectReferenceValue as GridMapConfigSO;

            // 1. ResourceInventory
            var invGO = new GameObject("ResourceInventory");
            invGO.transform.SetParent(gm.transform, false);
            var inventory = invGO.AddComponent<ResourceInventory>();
            gmSO.FindProperty("inventory").objectReferenceValue = inventory;

            // 2. ResourceHarvestSystem on Main Camera
            var cam = Camera.main;
            if (cam != null)
            {
                var harvest = cam.gameObject.GetComponent<ResourceHarvestSystem>();
                if (harvest == null)
                    harvest = cam.gameObject.AddComponent<ResourceHarvestSystem>();
                var audioSrc = cam.gameObject.GetComponent<AudioSource>();
                if (audioSrc == null)
                {
                    audioSrc = cam.gameObject.AddComponent<AudioSource>();
                    audioSrc.playOnAwake = false;
                }
                gmSO.FindProperty("harvestSystem").objectReferenceValue = harvest;
                // Wire registries to harvest system
                var harvestSO = new SerializedObject(harvest);
                if (config != null)
                {
                    harvestSO.FindProperty("resourceTypeRegistry").objectReferenceValue = config.resourceTypeRegistry;
                    harvestSO.FindProperty("buildingSystem").objectReferenceValue = refs?.buildingSystem;
                    harvestSO.FindProperty("terrainEditor").objectReferenceValue = refs?.terrainEditor;
                }
                harvestSO.ApplyModifiedProperties();
            }

            // 3. BuildingEconomySystem
            var ecoGO = new GameObject("BuildingEconomySystem");
            ecoGO.transform.SetParent(gm.transform, false);
            var economy = ecoGO.AddComponent<BuildingEconomySystem>();
            gmSO.FindProperty("economySystem").objectReferenceValue = economy;
            // Wire category registry to economy system
            if (config != null)
            {
                var ecoSO = new SerializedObject(economy);
                ecoSO.FindProperty("categoryRegistry").objectReferenceValue = config.buildingCategoryRegistry;
                ecoSO.ApplyModifiedProperties();
            }

            // 4. CitizenSystem
            var citGO = new GameObject("CitizenSystem");
            citGO.transform.SetParent(gm.transform, false);
            var citizens = citGO.AddComponent<CitizenSystem>();
            gmSO.FindProperty("citizenSystem").objectReferenceValue = citizens;

            // 5. DayNightCycle on Directional Light
            var dirLightGO = GameObject.Find("Directional Light");
            if (dirLightGO == null)
            {
                dirLightGO = new GameObject("Directional Light");
                dirLightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                var light = dirLightGO.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.3f;
                light.color = new Color(1.0f, 0.95f, 0.82f);
            }
            var dayNight = dirLightGO.GetComponent<DayNightCycle>();
            if (dayNight == null)
                dayNight = dirLightGO.AddComponent<DayNightCycle>();
            gmSO.FindProperty("dayNightCycle").objectReferenceValue = dayNight;

            // 6. SurvivalSystem
            var survGO = new GameObject("SurvivalSystem");
            survGO.transform.SetParent(gm.transform, false);
            var survival = survGO.AddComponent<SurvivalSystem>();
            gmSO.FindProperty("survivalSystem").objectReferenceValue = survival;

            gmSO.ApplyModifiedProperties();

            // Mark scene dirty and save
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[GridMapSetup] All runtime systems created and wired to GameManager!");
        }

        [MenuItem("Tools/GridMap/创建默认配方资产")]
        public static void CreateDefaultRecipes()
        {
            string folder = "Assets/GridMapConfig/Recipes";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/GridMapConfig", "Recipes");

            // Woodcut recipe: no input → output wood
            var woodcut = ScriptableObject.CreateInstance<ProductionRecipeSO>();
            woodcut.recipeName = "伐木";
            woodcut.outputTypeIds = new[] { 1 };
            woodcut.outputAmounts = new[] { 2 };
            woodcut.outputTypeNames = new[] { "树木" };
            woodcut.productionTime = 5f;
            woodcut.workersRequired = 1;
            woodcut.description = "砍伐树木产出木材";
            AssetDatabase.CreateAsset(woodcut, $"{folder}/Woodcut.asset");

            // Quarry recipe: input wood → output stone
            var quarry = ScriptableObject.CreateInstance<ProductionRecipeSO>();
            quarry.recipeName = "采石";
            quarry.outputTypeIds = new[] { 2 };
            quarry.outputAmounts = new[] { 1 };
            quarry.outputTypeNames = new[] { "石头" };
            quarry.productionTime = 8f;
            quarry.workersRequired = 1;
            quarry.description = "开采石头";
            AssetDatabase.CreateAsset(quarry, $"{folder}/Quarry.asset");

            // Farm recipe: no input → output food
            var farm = ScriptableObject.CreateInstance<ProductionRecipeSO>();
            farm.recipeName = "种植";
            farm.outputTypeIds = new[] { 4 };
            farm.outputAmounts = new[] { 3 };
            farm.outputTypeNames = new[] { "食物" };
            farm.productionTime = 10f;
            farm.workersRequired = 2;
            farm.description = "种植作物产出食物";
            AssetDatabase.CreateAsset(farm, $"{folder}/Farm.asset");

            // Sawmill recipe: input wood → output more wood (processing)
            var sawmill = ScriptableObject.CreateInstance<ProductionRecipeSO>();
            sawmill.recipeName = "锯木加工";
            sawmill.inputTypeIds = new[] { 1 };
            sawmill.inputAmounts = new[] { 2 };
            sawmill.inputTypeNames = new[] { "树木" };
            sawmill.outputTypeIds = new[] { 1 };
            sawmill.outputAmounts = new[] { 4 };
            sawmill.outputTypeNames = new[] { "树木" };
            sawmill.productionTime = 6f;
            sawmill.workersRequired = 1;
            sawmill.description = "原木加工为木板，产量翻倍";
            AssetDatabase.CreateAsset(sawmill, $"{folder}/Sawmill.asset");

            // Well recipe: no input → output food (fishing)
            var wellRecipe = ScriptableObject.CreateInstance<ProductionRecipeSO>();
            wellRecipe.recipeName = "水井捕鱼";
            wellRecipe.outputTypeIds = new[] { 4 };
            wellRecipe.outputAmounts = new[] { 1 };
            wellRecipe.outputTypeNames = new[] { "食物" };
            wellRecipe.productionTime = 12f;
            wellRecipe.workersRequired = 1;
            wellRecipe.description = "水井旁可捕鱼获取少量食物";
            AssetDatabase.CreateAsset(wellRecipe, $"{folder}/WellFishing.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GridMapSetup] Created 5 recipe assets in Assets/GridMapConfig/Recipes/");
        }

        [MenuItem("Tools/GridMap/配置建筑成本与配方")]
        public static void ConfigureBuildingCosts()
        {
            string folder = "Assets/GridMapConfig/Recipes";

            // House: cost 10 wood
            ConfigureBuilding("Assets/GridMapConfig/Buildings/House.asset",
                new[] { 1 }, new[] { 10 },
                new[] { $"{folder}/Woodcut.asset" },
                maxWorkers: 4);

            // LargeHouse: cost 20 wood, 5 stone
            ConfigureBuilding("Assets/GridMapConfig/Buildings/LargeHouse.asset",
                new[] { 1, 2 }, new[] { 20, 5 },
                new[] { $"{folder}/Woodcut.asset" },
                maxWorkers: 8);

            // Farm: cost 8 wood
            ConfigureBuilding("Assets/GridMapConfig/Buildings/Farm.asset",
                new[] { 1 }, new[] { 8 },
                new[] { $"{folder}/Farm.asset" },
                maxWorkers: 2);

            // Barn: cost 15 wood, 5 stone
            ConfigureBuilding("Assets/GridMapConfig/Buildings/Barn.asset",
                new[] { 1, 2 }, new[] { 15, 5 },
                new string[0],
                maxWorkers: 0);

            // Woodcutter: cost 5 wood
            ConfigureBuilding("Assets/GridMapConfig/Buildings/Woodcutter.asset",
                new[] { 1 }, new[] { 5 },
                new[] { $"{folder}/Woodcut.asset" },
                maxWorkers: 1);

            // Sawmill: cost 10 wood, 3 stone
            ConfigureBuilding("Assets/GridMapConfig/Buildings/Sawmill.asset",
                new[] { 1, 2 }, new[] { 10, 3 },
                new[] { $"{folder}/Sawmill.asset" },
                maxWorkers: 1);

            // Well: cost 5 stone
            ConfigureBuilding("Assets/GridMapConfig/Buildings/Well.asset",
                new[] { 2 }, new[] { 5 },
                new[] { $"{folder}/WellFishing.asset" },
                maxWorkers: 1);

            AssetDatabase.SaveAssets();
            Debug.Log("[GridMapSetup] Configured costs and recipes for 7 buildings!");
        }

        private static void ConfigureBuilding(string path, int[] costIds, int[] costAmounts,
            string[] recipePaths, int maxWorkers)
        {
            var b = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path);
            if (b == null)
            {
                Debug.LogWarning($"[GridMapSetup] Building not found: {path}");
                return;
            }
            b.costTypeIds = costIds;
            b.costAmounts = costAmounts;
            b.maxWorkers = maxWorkers;

            var recipes = new System.Collections.Generic.List<ProductionRecipeSO>();
            foreach (var rp in recipePaths)
            {
                var r = AssetDatabase.LoadAssetAtPath<ProductionRecipeSO>(rp);
                if (r != null) recipes.Add(r);
            }
            b.availableRecipes = recipes.ToArray();
            EditorUtility.SetDirty(b);
        }
    }
}
