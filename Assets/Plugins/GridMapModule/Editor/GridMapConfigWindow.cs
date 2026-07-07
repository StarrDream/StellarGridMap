using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using GridMap.Module;
using GridMap.Module.Config;
using GridMap.Module.Data;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.CameraController;
using GridMap.UI;
using GridMap.Core;

namespace GridMap.Module.Editor
{
    /// <summary>
    /// GridMap 全自动配置工具窗口。
    /// 菜单: Tools/GridMap/配置工具
    /// 一键初始化 → 自动创建所有 SO + 场景 GameObject + 引用接线 → 一键生成地形预览
    /// </summary>
    public class GridMapConfigWindow : EditorWindow
    {
        private int tab = 0;
        private readonly string[] tabNames = { "一键初始化", "地形配置", "地貌贴图", "资源管理", "建筑管理", "数据存储" };
        private GridMapConfigSO config;
        private Vector2 scroll;
        private string statusMsg = "";

        [MenuItem("Tools/GridMap/配置工具")]
        public static void Open()
        {
            var win = GetWindow<GridMapConfigWindow>("GridMap 配置工具");
            win.minSize = new Vector2(520, 620);
        }

        private void OnEnable()
        {
            var configs = AssetDatabase.FindAssets("t:GridMapConfigSO");
            if (configs.Length > 0)
                config = AssetDatabase.LoadAssetAtPath<GridMapConfigSO>(AssetDatabase.GUIDToAssetPath(configs[0]));
        }

        private void OnGUI()
        {
            tab = GUILayout.Toolbar(tab, tabNames);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawAutoInitTab(); break;
                case 1: DrawTerrainTab(); break;
                case 2: DrawBiomeTextureTab(); break;
                case 3: DrawResourceTab(); break;
                case 4: DrawBuildingTab(); break;
                case 5: DrawDataStorageTab(); break;
            }
            EditorGUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(statusMsg))
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(statusMsg, MessageType.Info);
            }
        }

        // ─── Tab 0: 一键初始化 ───

        private void DrawAutoInitTab()
        {
            EditorGUILayout.LabelField("一键初始化", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "点击下方按钮将自动完成:\n" +
                "1. 创建 GridMapConfigSO 及所有子配置 (地形/贴图)\n" +
                "2. 创建默认资源 SO (树木、石头)\n" +
                "3. 创建默认建筑 SO (7种)\n" +
                "4. 创建默认预设 (山谷)\n" +
                "5. 在当前场景创建所有 GameObject 并接线\n" +
                "6. 设置相机和灯光\n\n" +
                "完成后切换到「地形配置」页点「生成地形预览」即可。",
                MessageType.Info);
            EditorGUILayout.Space();

            if (GUILayout.Button("🚀 一键初始化全部", GUILayout.Height(50)))
            {
                AutoInitAll();
            }

            EditorGUILayout.Space();
            if (config != null)
            {
                EditorGUILayout.LabelField("当前配置状态:", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"  总配置: {AssetDatabase.GetAssetPath(config)}");
                EditorGUILayout.LabelField($"  地形配置: {(config.terrainConfig != null ? "✅" : "❌")}");
                EditorGUILayout.LabelField($"  地貌贴图: {(config.biomeTextureConfig != null ? "✅" : "❌")}");
                EditorGUILayout.LabelField($"  建筑数量: {config.buildings?.Length ?? 0}");
                EditorGUILayout.LabelField($"  资源数量: {config.resources?.Length ?? 0}");
                EditorGUILayout.LabelField($"  预设数量: {config.presets?.Length ?? 0}");

                EditorGUILayout.Space();
                if (GUILayout.Button("🌱 生成地形预览 (编辑器内)", GUILayout.Height(40)))
                {
                    GenerateTerrainPreview();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("单独操作:", EditorStyles.boldLabel);
            if (GUILayout.Button("仅创建配置 SO", GUILayout.Height(30))) AutoInitConfigs();
            if (GUILayout.Button("仅创建场景对象", GUILayout.Height(30))) AutoInitScene();
            if (GUILayout.Button("仅创建默认建筑", GUILayout.Height(30))) AutoInitBuildings();
            if (GUILayout.Button("仅创建默认资源", GUILayout.Height(30))) AutoInitResources();
        }

        // ─── 自动化方法 ───

        private string BasePath => "Assets/GridMapConfig";

        private void EnsureDir(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                var name = System.IO.Path.GetFileName(path);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private T CreateSO<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        private void AutoInitAll()
        {
            try
            {
                EnsureDir(BasePath);
                EnsureDir(BasePath + "/Buildings");
                EnsureDir(BasePath + "/Resources");
                EnsureDir(BasePath + "/Presets");

                AutoInitConfigs();
                AutoInitBuildings();
                AutoInitResources();
                AutoInitScene();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                statusMsg = "✅ 全部初始化完成！切换到「地形配置」页点「生成地形预览」即可。";
                Debug.Log("[GridMap] 全自动初始化完成");
            }
            catch (System.Exception e)
            {
                statusMsg = "❌ 初始化失败: " + e.Message;
                Debug.LogError("[GridMap] 初始化失败: " + e);
            }
        }

        private void AutoInitConfigs()
        {
            EnsureDir(BasePath);

            // 总配置
            if (config == null)
            {
                config = CreateSO<GridMapConfigSO>(BasePath + "/GridMapConfig.asset");
            }

            // 地形配置
            if (config.terrainConfig == null)
            {
                config.terrainConfig = CreateSO<TerrainConfigSO>(BasePath + "/TerrainConfig.asset");
            }

            // 地貌贴图配置
            if (config.biomeTextureConfig == null)
            {
                config.biomeTextureConfig = BiomeTextureConfigSO.CreateDefault();
                AssetDatabase.CreateAsset(config.biomeTextureConfig, BasePath + "/BiomeTextureConfig.asset");
            }

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            statusMsg = "✅ 配置 SO 已创建";
        }

        private void AutoInitBuildings()
        {
            if (config == null) AutoInitConfigs();
            EnsureDir(BasePath + "/Buildings");

            var defs = new (string name, BuildingCategory cat, int sx, int sy, Color color, float height, float slope, TerrainType[] terrain)[]
            {
                ("House", BuildingCategory.Housing, 1, 1, new Color(0.72f, 0.50f, 0.28f), 1.5f, 1.0f,
                    new[] { TerrainType.Grass, TerrainType.Sand, TerrainType.Forest }),
                ("LargeHouse", BuildingCategory.Housing, 1, 2, new Color(0.68f, 0.45f, 0.22f), 2.0f, 1.2f,
                    new[] { TerrainType.Grass, TerrainType.Sand }),
                ("Farm", BuildingCategory.Food, 2, 2, new Color(0.55f, 0.78f, 0.20f), 0.5f, 1.0f,
                    new[] { TerrainType.Grass }),
                ("Barn", BuildingCategory.Storage, 2, 3, new Color(0.55f, 0.45f, 0.35f), 1.8f, 1.5f,
                    new[] { TerrainType.Grass, TerrainType.Sand }),
                ("Woodcutter", BuildingCategory.Production, 1, 1, new Color(0.38f, 0.25f, 0.12f), 1.2f, 1.0f,
                    new[] { TerrainType.Forest, TerrainType.DenseForest, TerrainType.Grass }),
                ("Sawmill", BuildingCategory.Production, 1, 2, new Color(0.42f, 0.30f, 0.15f), 1.5f, 1.2f,
                    new[] { TerrainType.Grass, TerrainType.Forest, TerrainType.Sand }),
                ("Well", BuildingCategory.Decorative, 1, 1, new Color(0.25f, 0.55f, 0.85f), 1.0f, 1.0f,
                    new[] { TerrainType.Grass, TerrainType.Sand }),
            };

            var list = new System.Collections.Generic.List<BuildingDataSO>();
            foreach (var d in defs)
            {
                var path = $"{BasePath}/Buildings/{d.name}.asset";
                var bld = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path);
                if (bld == null)
                {
                    bld = ScriptableObject.CreateInstance<BuildingDataSO>();
                    AssetDatabase.CreateAsset(bld, path);
                }
                bld.buildingName = d.name;
                bld.category = d.cat;
                bld.size = new Vector2Int(d.sx, d.sy);
                bld.color = d.color;
                bld.height = d.height;
                bld.maxSlopeDiff = d.slope;
                bld.buildableTerrain = d.terrain;
                EditorUtility.SetDirty(bld);
                list.Add(bld);
            }
            config.buildings = list.ToArray();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            statusMsg = $"✅ 已创建 {list.Count} 个建筑配置";
        }

        private void AutoInitResources()
        {
            if (config == null) AutoInitConfigs();
            EnsureDir(BasePath + "/Resources");

            // 树木
            var treePath = $"{BasePath}/Resources/Tree.asset";
            var tree = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(treePath);
            if (tree == null)
            {
                tree = ScriptableObject.CreateInstance<ResourceNodeSO>();
                AssetDatabase.CreateAsset(tree, treePath);
            }
            tree.displayName = "树木";
            tree.resourceType = ResourceType.Tree;
            tree.primaryColor = new Color(0.18f, 0.42f, 0.15f);
            tree.validTerrain = new[] { TerrainType.Forest, TerrainType.DenseForest, TerrainType.Grass };
            tree.density = 0.25f;
            tree.minHeight = 1.2f;
            tree.maxHeight = 2.5f;
            EditorUtility.SetDirty(tree);

            // 石头
            var stonePath = $"{BasePath}/Resources/Stone.asset";
            var stone = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(stonePath);
            if (stone == null)
            {
                stone = ScriptableObject.CreateInstance<ResourceNodeSO>();
                AssetDatabase.CreateAsset(stone, stonePath);
            }
            stone.displayName = "石头";
            stone.resourceType = ResourceType.Stone;
            stone.primaryColor = new Color(0.55f, 0.52f, 0.48f);
            stone.validTerrain = new[] { TerrainType.Rock, TerrainType.Grass, TerrainType.Forest };
            stone.density = 0.04f;
            stone.minHeight = 0.3f;
            stone.maxHeight = 0.6f;
            EditorUtility.SetDirty(stone);

            config.resources = new ResourceNodeSO[] { tree, stone };
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            statusMsg = "✅ 已创建 2 个资源配置 (树木、石头)";
        }

        private void AutoInitScene()
        {
            if (config == null) AutoInitConfigs();
            var scene = EditorSceneManager.GetActiveScene();

            // 清理旧对象
            string[] toRemove = { "Terrain", "TerrainGenerator", "BuildingSystem", "TerrainEditor", "ResourceScatterer", "GameUI", "GameManager", "Main Camera", "Directional Light", "WaterPlane", "GridLines", "Buildings", "Resources" };
            foreach (var name in toRemove)
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }

            // Terrain (mesh)
            var terrainGO = new GameObject("Terrain");
            terrainGO.AddComponent<MeshFilter>();
            terrainGO.AddComponent<MeshRenderer>();
            terrainGO.AddComponent<MeshCollider>();
            var terrainMesh = terrainGO.AddComponent<TerrainMeshGenerator>();

            // TerrainGenerator
            var genGO = new GameObject("TerrainGenerator");
            var gen = genGO.AddComponent<TerrainGenerator>();
            var genSO = new SerializedObject(gen);
            genSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig;
            genSO.ApplyModifiedProperties();

            // TerrainEditor
            var teGO = new GameObject("TerrainEditor");
            var te = teGO.AddComponent<TerrainEditor>();
            var teSO = new SerializedObject(te);
            teSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            teSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            var cam = Camera.main ?? new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            teSO.FindProperty("mainCamera").objectReferenceValue = cam;
            teSO.ApplyModifiedProperties();

            // ResourceScatterer
            var rsGO = new GameObject("ResourceScatterer");
            var rs = rsGO.AddComponent<ResourceScatterer>();
            var rsSO = new SerializedObject(rs);
            rsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            rsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            // Assign resources
            if (config.resources != null && config.resources.Length > 0)
            {
                var treeField = rsSO.FindProperty("treeResource");
                var stoneField = rsSO.FindProperty("stoneResource");
                foreach (var r in config.resources)
                {
                    if (r.resourceType == ResourceType.Tree && treeField != null) treeField.objectReferenceValue = r;
                    if (r.resourceType == ResourceType.Stone && stoneField != null) stoneField.objectReferenceValue = r;
                }
            }
            rsSO.ApplyModifiedProperties();

            // BuildingSystem
            var bsGO = new GameObject("BuildingSystem");
            var bs = bsGO.AddComponent<GridBuildingSystem>();
            var bsSO = new SerializedObject(bs);
            bsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            bsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            bsSO.FindProperty("mainCamera").objectReferenceValue = cam;
            // Assign buildings
            if (config.buildings != null && config.buildings.Length > 0)
            {
                var availProp = bsSO.FindProperty("availableBuildings");
                availProp.arraySize = config.buildings.Length;
                for (int i = 0; i < config.buildings.Length; i++)
                    availProp.GetArrayElementAtIndex(i).objectReferenceValue = config.buildings[i];
            }
            bsSO.ApplyModifiedProperties();

            // GameUI
            var uiGO = new GameObject("GameUI");
            var ui = uiGO.AddComponent<GameUI>();

            // Camera setup
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.52f, 0.68f, 0.85f);
                cam.orthographic = false;
                cam.fieldOfView = 50f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                var camCtrl = cam.GetComponent<TopDownCameraController>();
                if (camCtrl == null) camCtrl = cam.gameObject.AddComponent<TopDownCameraController>();
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }

            // Light
            var lightGO = new GameObject("Directional Light");
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1.0f, 0.95f, 0.82f);
            light.shadows = LightShadows.Soft;

            // GameManager
            var gmGO = new GameObject("GameManager");
            var gm = gmGO.AddComponent<GameManager>();
            var gmSO = new SerializedObject(gm);
            gmSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig;
            gmSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            gmSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            gmSO.FindProperty("terrainEditor").objectReferenceValue = te;
            gmSO.FindProperty("resourceScatterer").objectReferenceValue = rs;
            gmSO.FindProperty("buildingSystem").objectReferenceValue = bs;
            gmSO.FindProperty("gameUI").objectReferenceValue = ui;
            gmSO.FindProperty("cameraController").objectReferenceValue = cam?.GetComponent<TopDownCameraController>();
            gmSO.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            statusMsg = "✅ 场景对象已创建并接线，已保存场景";
            Debug.Log("[GridMap] 场景自动创建完成");
        }

        private void GenerateTerrainPreview()
        {
            if (config?.terrainConfig == null)
            {
                statusMsg = "❌ 请先初始化配置";
                return;
            }

            var gen = FindObjectOfType<TerrainGenerator>();
            var mesh = FindObjectOfType<TerrainMeshGenerator>();

            if (gen == null || mesh == null)
            {
                statusMsg = "❌ 场景中未找到 TerrainGenerator 或 TerrainMeshGenerator，请先初始化场景";
                return;
            }

            // Assign config
            var field = typeof(TerrainGenerator).GetField("terrainData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(gen, config.terrainConfig);

            gen.Generate();
            mesh.GenerateMesh(gen.Grid, gen.Width, gen.Height, config.terrainConfig.seed);

            // Center camera
            var camCtrl = Camera.main?.GetComponent<TopDownCameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetBounds(gen.Width, gen.Height);
                camCtrl.FocusOn(new Vector3(gen.Width / 2f, 0, gen.Height / 2f));
            }

            // Scatter resources
            var rs = FindObjectOfType<ResourceScatterer>();
            if (rs != null)
            {
                rs.startingAreaCenter = new Vector2Int(gen.Width / 2, gen.Height / 2);
                rs.startingAreaRadius = config.terrainConfig.startingAreaRadius;
                rs.SetSeed(config.terrainConfig.seed);
                rs.globalDensity = config.terrainConfig.resourceDensity;
                rs.Scatter();
            }

            statusMsg = $"✅ 地形已生成: {gen.Width}×{gen.Height}, 河流 {gen.Rivers?.Count ?? 0} 条, 资源 {rs?.ResourceCount ?? 0} 个";
            Debug.Log("[GridMap] 地形预览生成完成");
        }

        // ─── Tab: 地形配置 ───

        private void DrawTerrainTab()
        {
            EditorGUILayout.LabelField("地形配置", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            config = (GridMapConfigSO)EditorGUILayout.ObjectField("总配置", config, typeof(GridMapConfigSO), false);
            if (config?.terrainConfig == null) { EditorGUILayout.LabelField("请先在「一键初始化」页初始化"); return; }

            var tc = config.terrainConfig;
            EditorGUILayout.LabelField("地图尺寸", EditorStyles.boldLabel);
            tc.mapSize = (MapSize)EditorGUILayout.EnumPopup("尺寸", tc.mapSize);
            if (tc.mapSize == MapSize.Custom)
            {
                tc.customWidth = EditorGUILayout.IntField("宽度", tc.customWidth);
                tc.customHeight = EditorGUILayout.IntField("高度", tc.customHeight);
            }
            EditorGUILayout.LabelField($"实际尺寸: {tc.mapWidth} × {tc.mapHeight}");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("噪声参数", EditorStyles.boldLabel);
            tc.elevationScale = EditorGUILayout.FloatField("海拔缩放", tc.elevationScale);
            tc.elevationOctaves = EditorGUILayout.IntSlider("海拔倍频", tc.elevationOctaves, 1, 8);
            tc.terrainSmoothness = EditorGUILayout.Slider("平滑度", tc.terrainSmoothness, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("地貌阈值", EditorStyles.boldLabel);
            tc.seaLevel = EditorGUILayout.Slider("海平面", tc.seaLevel, 0, 1);
            tc.mountainLevel = EditorGUILayout.Slider("山脉线", tc.mountainLevel, 0, 1);
            tc.snowLevel = EditorGUILayout.Slider("雪线", tc.snowLevel, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("分布倾向", EditorStyles.boldLabel);
            tc.waterBias = EditorGUILayout.Slider("水域倾向", tc.waterBias, -0.3f, 0.3f);
            tc.mountainBias = EditorGUILayout.Slider("山脉倾向", tc.mountainBias, -0.3f, 0.3f);
            tc.flatnessBias = EditorGUILayout.Slider("平坦度", tc.flatnessBias, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("河流与资源", EditorStyles.boldLabel);
            tc.riverCount = EditorGUILayout.IntSlider("河流数量", tc.riverCount, 0, 8);
            tc.startingAreaRadius = EditorGUILayout.Slider("起始区域", tc.startingAreaRadius, 3, 30);
            tc.resourceDensity = EditorGUILayout.Slider("资源密度", tc.resourceDensity, 0, 1);

            EditorGUILayout.Space();
            if (GUILayout.Button("🌱 生成地形预览", GUILayout.Height(40)))
                GenerateTerrainPreview();

            if (GUI.changed) EditorUtility.SetDirty(tc);
        }

        // ─── Tab: 地貌贴图 ───

        private void DrawBiomeTextureTab()
        {
            EditorGUILayout.LabelField("地貌贴图配置", EditorStyles.boldLabel);
            if (config?.biomeTextureConfig == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            var btc = config.biomeTextureConfig;
            btc.textureTileSize = EditorGUILayout.IntField("贴图分辨率", btc.textureTileSize);
            btc.pixelsPerCell = EditorGUILayout.IntSlider("每格像素", btc.pixelsPerCell, 2, 16);
            EditorGUILayout.Space();
            if (btc.biomes != null)
            {
                for (int i = 0; i < btc.biomes.Length; i++)
                {
                    var b = btc.biomes[i];
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField(b.displayName, EditorStyles.boldLabel);
                    b.baseColor = EditorGUILayout.ColorField("基础色", b.baseColor);
                    b.variationColor = EditorGUILayout.ColorField("变化色", b.variationColor);
                    b.noiseScale = EditorGUILayout.Slider("噪声缩放", b.noiseScale, 0.01f, 0.2f);
                    b.variationStrength = EditorGUILayout.Slider("变化强度", b.variationStrength, 0, 1);
                    b.spotCount = EditorGUILayout.IntSlider("斑点数", b.spotCount, 0, 30);
                    if (b.spotCount > 0) b.spotColor = EditorGUILayout.ColorField("斑点色", b.spotColor);
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }
            }
            if (GUI.changed) EditorUtility.SetDirty(btc);
        }

        // ─── Tab: 资源管理 ───

        private void DrawResourceTab()
        {
            EditorGUILayout.LabelField("资源管理", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            if (config?.resources == null || config.resources.Length == 0) { EditorGUILayout.LabelField("暂无资源"); return; }
            for (int i = 0; i < config.resources.Length; i++)
            {
                var r = config.resources[i];
                if (r == null) continue;
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField(r.displayName, EditorStyles.boldLabel);
                r.density = EditorGUILayout.Slider("密度", r.density, 0, 1);
                r.primaryColor = EditorGUILayout.ColorField("颜色", r.primaryColor);
                r.minHeight = EditorGUILayout.FloatField("最小高度", r.minHeight);
                r.maxHeight = EditorGUILayout.FloatField("最大高度", r.maxHeight);
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }
            if (GUI.changed) { foreach (var r in config.resources) EditorUtility.SetDirty(r); }
        }

        // ─── Tab: 建筑管理 ───

        private void DrawBuildingTab()
        {
            EditorGUILayout.LabelField("建筑管理", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            if (config?.buildings == null || config.buildings.Length == 0) { EditorGUILayout.LabelField("暂无建筑"); return; }
            for (int i = 0; i < config.buildings.Length; i++)
            {
                var b = config.buildings[i];
                if (b == null) continue;
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField(b.buildingName, EditorStyles.boldLabel);
                b.category = (BuildingCategory)EditorGUILayout.EnumPopup("分类", b.category);
                b.size = EditorGUILayout.Vector2IntField("尺寸", b.size);
                b.height = EditorGUILayout.FloatField("高度", b.height);
                b.color = EditorGUILayout.ColorField("颜色", b.color);
                b.maxSlopeDiff = EditorGUILayout.Slider("最大落差", b.maxSlopeDiff, 0, 5);
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }
            if (GUI.changed) { foreach (var b in config.buildings) EditorUtility.SetDirty(b); }
        }

        // ─── Tab: 数据存储 ───

        private void DrawDataStorageTab()
        {
            EditorGUILayout.LabelField("数据存储", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("在 Play Mode 生成地形后，可将地图数据和建筑数据保存为 SO 资产。", MessageType.Info);
            EditorGUILayout.Space();

            if (GUILayout.Button("保存当前地图数据", GUILayout.Height(30)))
            {
                var gen = FindObjectOfType<TerrainGenerator>();
                if (gen != null && gen.IsGenerated)
                {
                    var data = ScriptableObject.CreateInstance<MapDataSO>();
                    data.SaveFromGenerator(gen);
                    var path = EditorUtility.SaveFilePanelInProject("保存地图", "MapData", "asset", "");
                    if (!string.IsNullOrEmpty(path)) { AssetDatabase.CreateAsset(data, path); AssetDatabase.SaveAssets(); statusMsg = "✅ 地图数据已保存"; }
                }
                else statusMsg = "❌ 请先生成地形";
            }

            if (GUILayout.Button("保存当前建筑数据", GUILayout.Height(30)))
            {
                var bs = FindObjectOfType<GridBuildingSystem>();
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    var field = typeof(GridBuildingSystem).GetField("placedBuildings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var dict = field?.GetValue(bs) as System.Collections.Generic.Dictionary<Vector2Int, GameObject>;
                    if (dict != null) data.SaveFromSystem(dict);
                    var path = EditorUtility.SaveFilePanelInProject("保存建筑", "BuildingData", "asset", "");
                    if (!string.IsNullOrEmpty(path)) { AssetDatabase.CreateAsset(data, path); AssetDatabase.SaveAssets(); statusMsg = "✅ 建筑数据已保存"; }
                }
                else statusMsg = "❌ 暂无建筑";
            }
        }
    }
}
