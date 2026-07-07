using UnityEngine;
using UnityEditor;
using GridMap.Module;
using GridMap.Module.Config;
using GridMap.Module.Data;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.Module.Editor
{
    /// <summary>
    /// GridMap 配置工具窗口。通过菜单 Tools/GridMap/配置工具 打开。
    /// 分页管理地形、地貌贴图、资源、建筑、预设、数据存储。
    /// </summary>
    public class GridMapConfigWindow : EditorWindow
    {
        private int tab = 0;
        private readonly string[] tabNames = { "地形配置", "地貌贴图", "资源管理", "建筑管理", "预设管理", "数据存储", "导出" };

        // 当前编辑的配置
        private GridMapConfigSO config;
        private Vector2 scroll;

        [MenuItem("Tools/GridMap/配置工具")]
        public static void Open()
        {
            var win = GetWindow<GridMapConfigWindow>("GridMap 配置工具");
            win.minSize = new Vector2(500, 600);
        }

        private void OnEnable()
        {
            // 尝试加载已有配置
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
                case 0: DrawTerrainTab(); break;
                case 1: DrawBiomeTextureTab(); break;
                case 2: DrawResourceTab(); break;
                case 3: DrawBuildingTab(); break;
                case 4: DrawPresetTab(); break;
                case 5: DrawDataStorageTab(); break;
                case 6: DrawExportTab(); break;
            }

            EditorGUILayout.EndScrollView();
        }

        // ─── Tab: 地形配置 ───

        private void DrawTerrainTab()
        {
            EditorGUILayout.LabelField("地形配置", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            config = (GridMapConfigSO)EditorGUILayout.ObjectField("总配置", config, typeof(GridMapConfigSO), false);

            if (config == null)
            {
                if (GUILayout.Button("新建总配置", GUILayout.Height(30)))
                {
                    config = GridMapConfigSO.CreateDefault();
                    AssetDatabase.CreateAsset(config, "Assets/GridMapConfig.asset");
                    AssetDatabase.SaveAssets();
                }
                return;
            }

            if (config.terrainConfig == null)
            {
                if (GUILayout.Button("新建地形配置", GUILayout.Height(30)))
                {
                    config.terrainConfig = CreateInstance<TerrainConfigSO>();
                    AssetDatabase.CreateAsset(config.terrainConfig, "Assets/TerrainConfig.asset");
                    AssetDatabase.SaveAssets();
                    EditorUtility.SetDirty(config);
                }
                return;
            }

            // 编辑地形参数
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
            tc.elevationPersistence = EditorGUILayout.Slider("持续度", tc.elevationPersistence, 0, 1);
            tc.terrainSmoothness = EditorGUILayout.Slider("平滑度", tc.terrainSmoothness, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("地貌阈值", EditorStyles.boldLabel);
            tc.seaLevel = EditorGUILayout.Slider("海平面", tc.seaLevel, 0, 1);
            tc.beachLevel = EditorGUILayout.Slider("海滩线", tc.beachLevel, 0, 1);
            tc.mountainLevel = EditorGUILayout.Slider("山脉线", tc.mountainLevel, 0, 1);
            tc.snowLevel = EditorGUILayout.Slider("雪线", tc.snowLevel, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("分布倾向", EditorStyles.boldLabel);
            tc.waterBias = EditorGUILayout.Slider("水域倾向", tc.waterBias, -0.3f, 0.3f);
            tc.mountainBias = EditorGUILayout.Slider("山脉倾向", tc.mountainBias, -0.3f, 0.3f);
            tc.flatnessBias = EditorGUILayout.Slider("平坦度", tc.flatnessBias, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("河流与起始区域", EditorStyles.boldLabel);
            tc.riverCount = EditorGUILayout.IntSlider("河流数量", tc.riverCount, 0, 8);
            tc.startingAreaRadius = EditorGUILayout.Slider("起始区域半径", tc.startingAreaRadius, 3, 30);
            tc.resourceDensity = EditorGUILayout.Slider("资源密度", tc.resourceDensity, 0, 1);

            if (GUI.changed) EditorUtility.SetDirty(tc);
        }

        // ─── Tab: 地貌贴图 ───

        private void DrawBiomeTextureTab()
        {
            EditorGUILayout.LabelField("地貌贴图配置", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (config?.biomeTextureConfig == null)
            {
                if (GUILayout.Button("新建地貌贴图配置", GUILayout.Height(30)))
                {
                    config.biomeTextureConfig = BiomeTextureConfigSO.CreateDefault();
                    AssetDatabase.CreateAsset(config.biomeTextureConfig, "Assets/BiomeTextureConfig.asset");
                    AssetDatabase.SaveAssets();
                    EditorUtility.SetDirty(config);
                }
                return;
            }

            var btc = config.biomeTextureConfig;
            btc.textureTileSize = EditorGUILayout.IntField("贴图分辨率", btc.textureTileSize);
            btc.pixelsPerCell = EditorGUILayout.IntSlider("每格像素", btc.pixelsPerCell, 2, 16);

            EditorGUILayout.Space();
            if (btc.biomes != null)
            {
                for (int i = 0; i < btc.biomes.Length; i++)
                {
                    var b = btc.biomes[i];
                    EditorGUILayout.LabelField($"地貌 {i}: {b.displayName}", EditorStyles.boldLabel);
                    b.displayName = EditorGUILayout.TextField("名称", b.displayName);
                    b.baseColor = EditorGUILayout.ColorField("基础色", b.baseColor);
                    b.variationColor = EditorGUILayout.ColorField("变化色", b.variationColor);
                    b.noiseScale = EditorGUILayout.Slider("噪声缩放", b.noiseScale, 0.01f, 0.2f);
                    b.variationStrength = EditorGUILayout.Slider("变化强度", b.variationStrength, 0, 1);
                    b.spotCount = EditorGUILayout.IntSlider("斑点数", b.spotCount, 0, 30);
                    if (b.spotCount > 0)
                        b.spotColor = EditorGUILayout.ColorField("斑点色", b.spotColor);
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

            if (config?.resources == null || config.resources.Length == 0)
            {
                EditorGUILayout.LabelField("暂无资源配置");
            }
            else
            {
                for (int i = 0; i < config.resources.Length; i++)
                {
                    var r = config.resources[i] as ResourceNodeSO;
                    if (r == null) continue;
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField($"资源 {i}: {r.displayName}", EditorStyles.boldLabel);
                    r.displayName = EditorGUILayout.TextField("名称", r.displayName);
                    r.density = EditorGUILayout.Slider("密度", r.density, 0, 1);
                    r.minHeight = EditorGUILayout.FloatField("最小高度", r.minHeight);
                    r.maxHeight = EditorGUILayout.FloatField("最大高度", r.maxHeight);
                    r.primaryColor = EditorGUILayout.ColorField("主色", r.primaryColor);
                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                    {
                        var list = new System.Collections.Generic.List<ResourceNodeSO>(config.resources);
                        list.RemoveAt(i);
                        config.resources = list.ToArray();
                        EditorUtility.SetDirty(config);
                        break;
                    }
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }
            }

            if (GUILayout.Button("添加资源", GUILayout.Height(30)))
            {
                var newRes = CreateInstance<ResourceNodeSO>();
                newRes.displayName = "新资源";
                AssetDatabase.CreateAsset(newRes, $"Assets/ScriptableObjects/Terrain/NewResource_{System.DateTime.Now.Ticks}.asset");
                AssetDatabase.SaveAssets();
                var list = new System.Collections.Generic.List<ResourceNodeSO>(config.resources ?? new ResourceNodeSO[0]);
                list.Add(newRes);
                config.resources = list.ToArray();
                EditorUtility.SetDirty(config);
            }
        }

        // ─── Tab: 建筑管理 ───

        private void DrawBuildingTab()
        {
            EditorGUILayout.LabelField("建筑管理", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (config?.buildings == null || config.buildings.Length == 0)
            {
                EditorGUILayout.LabelField("暂无建筑配置");
            }
            else
            {
                for (int i = 0; i < config.buildings.Length; i++)
                {
                    var b = config.buildings[i] as BuildingDataSO;
                    if (b == null) continue;
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField($"建筑 {i}: {b.buildingName}", EditorStyles.boldLabel);
                    b.buildingName = EditorGUILayout.TextField("名称", b.buildingName);
                    b.category = (BuildingCategory)EditorGUILayout.EnumPopup("分类", b.category);
                    b.size = EditorGUILayout.Vector2IntField("尺寸", b.size);
                    b.height = EditorGUILayout.FloatField("高度", b.height);
                    b.color = EditorGUILayout.ColorField("颜色", b.color);
                    b.maxSlopeDiff = EditorGUILayout.Slider("最大落差", b.maxSlopeDiff, 0, 5);
                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                    {
                        var list = new System.Collections.Generic.List<BuildingDataSO>(config.buildings);
                        list.RemoveAt(i);
                        config.buildings = list.ToArray();
                        EditorUtility.SetDirty(config);
                        break;
                    }
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }
            }

            if (GUILayout.Button("添加建筑", GUILayout.Height(30)))
            {
                var newBld = CreateInstance<BuildingDataSO>();
                newBld.buildingName = "新建筑";
                AssetDatabase.CreateAsset(newBld, $"Assets/ScriptableObjects/Buildings/NewBuilding_{System.DateTime.Now.Ticks}.asset");
                AssetDatabase.SaveAssets();
                var list = new System.Collections.Generic.List<BuildingDataSO>(config.buildings ?? new BuildingDataSO[0]);
                list.Add(newBld);
                config.buildings = list.ToArray();
                EditorUtility.SetDirty(config);
            }
        }

        // ─── Tab: 预设管理 ───

        private void DrawPresetTab()
        {
            EditorGUILayout.LabelField("预设管理", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (GUILayout.Button("新建预设", GUILayout.Height(30)))
            {
                var preset = CreateInstance<PresetConfigSO>();
                preset.presetName = "新预设";
                preset.terrainConfig = Instantiate(config?.terrainConfig);
                AssetDatabase.CreateAsset(preset, $"Assets/ScriptableObjects/Terrain/Preset_{System.DateTime.Now.Ticks}.asset");
                AssetDatabase.SaveAssets();
                var list = new System.Collections.Generic.List<PresetConfigSO>(config?.presets ?? new PresetConfigSO[0]);
                list.Add(preset);
                if (config != null) { config.presets = list.ToArray(); EditorUtility.SetDirty(config); }
            }

            if (config?.presets != null)
            {
                foreach (var p in config.presets)
                {
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField(p.presetName, EditorStyles.boldLabel);
                    EditorGUILayout.ObjectField("配置", p.terrainConfig, typeof(TerrainConfigSO), false);
                    if (GUILayout.Button("应用此预设") && config?.terrainConfig != null)
                    {
                        p.ApplyTo(config.terrainConfig);
                        EditorUtility.SetDirty(config.terrainConfig);
                    }
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }
            }
        }

        // ─── Tab: 数据存储 ───

        private void DrawDataStorageTab()
        {
            EditorGUILayout.LabelField("数据存储", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("在 Play Mode 下生成地形后，可将地图数据和建筑数据保存为 SO 资产，供其他场景加载使用。", MessageType.Info);
            EditorGUILayout.Space();

            if (GUILayout.Button("保存当前地图数据", GUILayout.Height(30)))
            {
                var gen = FindObjectOfType<TerrainGenerator>();
                if (gen != null && gen.IsGenerated)
                {
                    var data = ScriptableObject.CreateInstance<MapDataSO>();
                    data.SaveFromGenerator(gen);
                    var path = EditorUtility.SaveFilePanelInProject("保存地图数据", "MapData", "asset", "选择保存路径");
                    if (!string.IsNullOrEmpty(path))
                    {
                        AssetDatabase.CreateAsset(data, path);
                        AssetDatabase.SaveAssets();
                        Debug.Log($"[GridMapConfig] 地图数据已保存: {path}");
                    }
                }
                else
                    EditorUtility.DisplayDialog("提示", "请先在 Play Mode 生成地形", "确定");
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("保存当前建筑数据", GUILayout.Height(30)))
            {
                var bs = FindObjectOfType<GridBuildingSystem>();
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    var field = typeof(GridBuildingSystem).GetField("placedBuildings",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var dict = field?.GetValue(bs) as System.Collections.Generic.Dictionary<Vector2Int, GameObject>;
                    if (dict != null)
                    data.SaveFromSystem(dict);
                    var path = EditorUtility.SaveFilePanelInProject("保存建筑数据", "BuildingData", "asset", "选择保存路径");
                    if (!string.IsNullOrEmpty(path))
                    {
                        AssetDatabase.CreateAsset(data, path);
                        AssetDatabase.SaveAssets();
                        Debug.Log($"[GridMapConfig] 建筑数据已保存: {path}");
                    }
                }
                else
                    EditorUtility.DisplayDialog("提示", "暂无已放置建筑", "确定");
            }
        }

        // ─── Tab: 导出 ───

        private void DrawExportTab()
        {
            EditorGUILayout.LabelField("导出配置", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (config == null)
            {
                EditorGUILayout.LabelField("请先在「地形配置」页创建或加载总配置");
                return;
            }

            EditorGUILayout.LabelField("当前配置概览:");
            EditorGUILayout.LabelField($"  地形配置: {(config.terrainConfig != null ? "已配置" : "未配置")}");
            EditorGUILayout.LabelField($"  地貌贴图: {(config.biomeTextureConfig != null ? "已配置" : "未配置")}");
            EditorGUILayout.LabelField($"  建筑数量: {config.buildings?.Length ?? 0}");
            EditorGUILayout.LabelField($"  资源数量: {config.resources?.Length ?? 0}");
            EditorGUILayout.LabelField($"  预设数量: {config.presets?.Length ?? 0}");

            EditorGUILayout.Space();
            if (GUILayout.Button("保存所有更改", GUILayout.Height(30)))
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[GridMapConfig] 所有配置已保存");
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "插件使用方式:\n" +
                "1. 在场景中添加 GridMapRuntime 组件\n" +
                "2. 将 GridMapConfigSO 拖入 config 字段\n" +
                "3. 调用 GenerateTerrain() / ScatterResources() / PlaceBuilding() 等方法\n" +
                "4. 也可通过 IGridMapModule 接口编程调用",
                MessageType.Info);
        }
    }
}
