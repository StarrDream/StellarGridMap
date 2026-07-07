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
    /// GridMap 配置工具 — 左侧 Tab 侧边栏 + 中间操作台布局。
    /// 支持拖入自定义资产（贴图/预制体）、运行时数据保存/加载。
    /// 菜单: Tools/GridMap/配置工具
    /// </summary>
    public class GridMapConfigWindow : EditorWindow
    {
        private int currentTab = 0;
        private readonly string[] tabNames = { "初始化", "地形", "地貌贴图", "资源", "建筑", "数据" };
        private readonly string[] tabIcons = { "🚀", "⛰", "🎨", "🌳", "🏠", "💾" };

        private GridMapConfigSO config;
        private Vector2 contentScroll;
        private string statusMsg = "";

        [MenuItem("Tools/GridMap/配置工具")]
        public static void Open()
        {
            var win = GetWindow<GridMapConfigWindow>("GridMap 配置工具");
            win.minSize = new Vector2(700, 600);
        }

        private void OnEnable()
        {
            var guids = AssetDatabase.FindAssets("t:GridMapConfigSO");
            if (guids.Length > 0)
                config = AssetDatabase.LoadAssetAtPath<GridMapConfigSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void OnGUI()
        {
            DrawTopBar();
            EditorGUILayout.BeginHorizontal();
            DrawLeftSidebar();
            DrawContentArea();
            EditorGUILayout.EndHorizontal();
            DrawStatusBar();
        }

        // ─── 顶部栏 ───

        private void DrawTopBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField("GridMap 配置工具", EditorStyles.boldLabel, GUILayout.Width(150));
            GUILayout.FlexibleSpace();
            config = (GridMapConfigSO)EditorGUILayout.ObjectField(config, typeof(GridMapConfigSO), false, GUILayout.Width(250));
            if (GUILayout.Button("保存", EditorStyles.toolbarButton, GUILayout.Width(50)))
            {
                if (config != null) { EditorUtility.SetDirty(config); AssetDatabase.SaveAssets(); statusMsg = "✅ 已保存"; }
            }
            EditorGUILayout.EndHorizontal();
        }

        // ─── 左侧侧边栏 ───

        private void DrawLeftSidebar()
        {
            EditorGUILayout.BeginVertical("box", GUILayout.Width(130));
            for (int i = 0; i < tabNames.Length; i++)
            {
                Color bg = (i == currentTab) ? new Color(0.2f, 0.5f, 0.85f) : GUI.color;
                GUI.color = bg;
                if (GUILayout.Button($"{tabIcons[i]} {tabNames[i]}", GUILayout.Height(36)))
                    currentTab = i;
                GUI.color = Color.white;
            }
            EditorGUILayout.Space();
            if (config != null)
            {
                EditorGUILayout.LabelField("状态", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"地形: {(config.terrainConfig ? "✅" : "❌")}");
                EditorGUILayout.LabelField($"贴图: {(config.biomeTextureConfig ? "✅" : "❌")}");
                EditorGUILayout.LabelField($"建筑: {config.buildings?.Length ?? 0}");
                EditorGUILayout.LabelField($"资源: {config.resources?.Length ?? 0}");
            }
            EditorGUILayout.EndVertical();
        }

        // ─── 中间+右侧内容区 ───

        private void DrawContentArea()
        {
            EditorGUILayout.BeginVertical("box");
            contentScroll = EditorGUILayout.BeginScrollView(contentScroll);
            switch (currentTab)
            {
                case 0: DrawInitTab(); break;
                case 1: DrawTerrainTab(); break;
                case 2: DrawBiomeTextureTab(); break;
                case 3: DrawResourceTab(); break;
                case 4: DrawBuildingTab(); break;
                case 5: DrawDataTab(); break;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        // ─── 底部状态栏 ───

        private void DrawStatusBar()
        {
            if (string.IsNullOrEmpty(statusMsg)) return;
            EditorGUILayout.BeginHorizontal("box");
 EditorGUILayout.LabelField(statusMsg);
            EditorGUILayout.EndHorizontal();
        }

        // ════════ Tab 0: 初始化 ════════

        private string BasePath => "Assets/GridMapConfig";

        private void EnsureDir(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parts = path.Split('/');
                var current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    var next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }
        }

        private void DrawInitTab()
        {
            EditorGUILayout.LabelField("一键初始化", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "点击后将自动创建:\n" +
                "• GridMapConfigSO + 地形配置 + 地貌贴图配置\n" +
                "• 7 个默认建筑 SO (住宅/农场/伐木场等)\n" +
                "• 2 个默认资源 SO (树木/石头)\n" +
                "• 场景中创建所有 GameObject 并自动接线\n" +
                "• 设置相机和灯光\n\n" +
                "完成后在「地形」页点「生成地形预览」", MessageType.Info);
            EditorGUILayout.Space();

            if (GUILayout.Button("🚀 一键初始化全部", GUILayout.Height(50)))
                AutoInitAll();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("单独操作", EditorStyles.boldLabel);
            if (GUILayout.Button("仅创建配置 SO", GUILayout.Height(28))) AutoInitConfigs();
            if (GUILayout.Button("仅创建场景对象", GUILayout.Height(28))) AutoInitScene();
            if (GUILayout.Button("仅创建默认建筑", GUILayout.Height(28))) AutoInitBuildings();
            if (GUILayout.Button("仅创建默认资源", GUILayout.Height(28))) AutoInitResources();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("预览操作", EditorStyles.boldLabel);
            if (GUILayout.Button("🌱 生成地形预览", GUILayout.Height(28)))
                GenerateTerrainPreview();
            if (GUILayout.Button("🧹 清理地形预览", GUILayout.Height(28)))
                ClearTerrainPreview();
        }

        // ════════ Tab 1: 地形 ════════

        private void DrawTerrainTab()
        {
            if (config?.terrainConfig == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            var tc = config.terrainConfig;

            EditorGUILayout.LabelField("地图尺寸", EditorStyles.boldLabel);
            tc.mapSize = (MapSize)EditorGUILayout.EnumPopup("尺寸", tc.mapSize);
            if (tc.mapSize == MapSize.Custom)
            {
                tc.customWidth = EditorGUILayout.IntField("宽度", tc.customWidth);
                tc.customHeight = EditorGUILayout.IntField("高度", tc.customHeight);
            }
            EditorGUILayout.LabelField($"实际: {tc.mapWidth} × {tc.mapHeight}");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("噪声", EditorStyles.boldLabel);
            tc.elevationScale = EditorGUILayout.FloatField("海拔缩放", tc.elevationScale);
            tc.elevationOctaves = EditorGUILayout.IntSlider("倍频", tc.elevationOctaves, 1, 8);
            tc.terrainSmoothness = EditorGUILayout.Slider("平滑度", tc.terrainSmoothness, 0, 1);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("阈值", EditorStyles.boldLabel);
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

        // ════════ Tab 2: 地貌贴图 ════════

        private void DrawBiomeTextureTab()
        {
            if (config?.biomeTextureConfig == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            var btc = config.biomeTextureConfig;
            var reg = config?.biomeRegistry;

            EditorGUILayout.LabelField("贴图参数", EditorStyles.boldLabel);
            btc.textureTileSize = EditorGUILayout.IntField("贴图分辨率", btc.textureTileSize);
            btc.pixelsPerCell = EditorGUILayout.IntSlider("每格像素", btc.pixelsPerCell, 2, 16);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("地貌ID自动生成，无需手动指定。添加新地貌后可在资源和建筑中通过名称选择。\n同时管理地貌注册表（寻路成本、是否水域等属性）。", MessageType.Info);
            EditorGUILayout.Space();

            // ── 地貌注册表 ──
            if (reg != null)
            {
                EditorGUILayout.LabelField("地貌注册表", EditorStyles.boldLabel);
                for (int i = 0; i < reg.biomes.Count; i++)
                {
                    var def = reg.biomes[i];
                    if (def == null) continue;
                    EditorGUILayout.BeginVertical("box");

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(def.displayName, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("ID: " + def.id, EditorStyles.miniLabel, GUILayout.Width(120));
                    if (GUILayout.Button("删除", GUILayout.Width(50)))
                    {
                        // 同时从注册表和贴图配置中移除
                        reg.RemoveBiome(def);
                        var entry = btc.GetEntry(def.id);
                        if (entry != null) btc.biomes.Remove(entry);
                        EditorUtility.SetDirty(reg);
                        EditorUtility.SetDirty(btc);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    def.displayName = EditorGUILayout.TextField("名称", def.displayName);
                    def.color = EditorGUILayout.ColorField("标识色", def.color);
                    def.isWater = EditorGUILayout.Toggle("是否水域", def.isWater);
                    def.pathCost = EditorGUILayout.IntSlider("寻路成本", def.pathCost, 0, 255);

                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }

                if (GUILayout.Button("+ 添加地貌", GUILayout.Height(28)))
                {
                    var def = reg.AddBiome("新地貌");
                    btc.AddEntry(reg, "新地貌");
                    EditorUtility.SetDirty(reg);
                    EditorUtility.SetDirty(btc);
                }
            }

            // ── 贴图参数（只读ID + 贴图配置）──
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("贴图配置", EditorStyles.boldLabel);
            for (int i = 0; i < btc.biomes.Count; i++)
            {
                var b = btc.biomes[i];
                if (b == null) continue;
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(b.displayName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("ID: " + b.biomeId, EditorStyles.miniLabel, GUILayout.Width(120));
                EditorGUILayout.EndHorizontal();

                b.displayName = EditorGUILayout.TextField("名称", b.displayName);
                var newTex = (Texture2D)EditorGUILayout.ObjectField("自定义贴图", b.customTexture, typeof(Texture2D), false);
                if (newTex != b.customTexture) { b.customTexture = newTex; EditorUtility.SetDirty(btc); }

                if (b.customTexture == null)
                {
                    b.baseColor = EditorGUILayout.ColorField("基础色", b.baseColor);
                    b.variationColor = EditorGUILayout.ColorField("变化色", b.variationColor);
                    b.noiseScale = EditorGUILayout.Slider("噪声缩放", b.noiseScale, 0.01f, 0.2f);
                    b.variationStrength = EditorGUILayout.Slider("变化强度", b.variationStrength, 0, 1);
                    b.spotCount = EditorGUILayout.IntSlider("斑点数", b.spotCount, 0, 30);
                    if (b.spotCount > 0) b.spotColor = EditorGUILayout.ColorField("斑点色", b.spotColor);
                }
                else
                    EditorGUILayout.LabelField("→ 使用自定义贴图");

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }

            if (GUI.changed) { EditorUtility.SetDirty(btc); if (reg != null) EditorUtility.SetDirty(reg); }
        }

        // ════════ Tab 3: 资源 ════════

        private void DrawResourceTab()
        {
            if (config == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            if (config.resources == null) config.resources = new ResourceNodeSO[0];

            EditorGUILayout.HelpBox("添加资源 SO 后可在下方配置全部参数。可拖入预制体替代程序化模型。", MessageType.Info);
            EditorGUILayout.Space();

            for (int i = 0; i < config.resources.Length; i++)
            {
                var r = config.resources[i];
                if (r == null) continue;
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(r.displayName, EditorStyles.boldLabel);
                if (GUILayout.Button("删除", GUILayout.Width(50)))
                {
                    var list = new System.Collections.Generic.List<ResourceNodeSO>(config.resources);
                    list.RemoveAt(i);
                    config.resources = list.ToArray();
                    EditorUtility.SetDirty(config);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                r.displayName = EditorGUILayout.TextField("名称", r.displayName);
                r.resourceType = (ResourceType)EditorGUILayout.EnumPopup("类型", r.resourceType);
                r.prefab = (GameObject)EditorGUILayout.ObjectField("预制体", r.prefab, typeof(GameObject), false);
                r.density = EditorGUILayout.Slider("密度", r.density, 0, 1);
                r.primaryColor = EditorGUILayout.ColorField("主色", r.primaryColor);
                r.secondaryColor = EditorGUILayout.ColorField("副色", r.secondaryColor);
                r.minHeight = EditorGUILayout.FloatField("最小高度", r.minHeight);
                r.maxHeight = EditorGUILayout.FloatField("最大高度", r.maxHeight);

                // 地形条件
                EditorGUILayout.LabelField("可分布地形", EditorStyles.boldLabel);
                DrawBiomeSelector(ref r.validBiomes);

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
                if (GUI.changed) EditorUtility.SetDirty(r);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 新建资源 SO", GUILayout.Height(28)))
            {
                EnsureDir(BasePath + "/Resources");
                var so = ScriptableObject.CreateInstance<ResourceNodeSO>();
                so.displayName = "新资源";
                so.validBiomes = new[] { 3 }; // 草地
                var path = AssetDatabase.GenerateUniqueAssetPath(BasePath + "/Resources/NewResource.asset");
                AssetDatabase.CreateAsset(so, path);
                AssetDatabase.SaveAssets();
                var list = new System.Collections.Generic.List<ResourceNodeSO>(config.resources);
                list.Add(so);
                config.resources = list.ToArray();
                EditorUtility.SetDirty(config);
            }
            if (GUILayout.Button("+ 拖入已有 SO", GUILayout.Height(28)))
            {
                var list = new System.Collections.Generic.List<ResourceNodeSO>(config.resources);
                list.Add(null); // 占位，用户拖入后填充
                config.resources = list.ToArray();
                EditorUtility.SetDirty(config);
            }
            EditorGUILayout.EndHorizontal();

            // 显示拖入槽（对 null 占位项）
            for (int i = 0; i < config.resources.Length; i++)
            {
                if (config.resources[i] != null) continue;
                var so = (ResourceNodeSO)EditorGUILayout.ObjectField("拖入资源 SO", null, typeof(ResourceNodeSO), false);
                if (so != null)
                {
                    config.resources[i] = so;
                    EditorUtility.SetDirty(config);
                }
            }
        }

        // ════════ Tab 4: 建筑 ════════

        private void DrawBuildingTab()
        {
            if (config == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            if (config.buildings == null) config.buildings = new BuildingDataSO[0];

            EditorGUILayout.HelpBox("添加建筑 SO 后可在下方配置全部参数，包括建造区域规则。", MessageType.Info);
            EditorGUILayout.Space();

            for (int i = 0; i < config.buildings.Length; i++)
            {
                var b = config.buildings[i];
                if (b == null) continue;
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(b.buildingName, EditorStyles.boldLabel);
                if (GUILayout.Button("删除", GUILayout.Width(50)))
                {
                    var list = new System.Collections.Generic.List<BuildingDataSO>(config.buildings);
                    list.RemoveAt(i);
                    config.buildings = list.ToArray();
                    EditorUtility.SetDirty(config);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                b.buildingName = EditorGUILayout.TextField("名称", b.buildingName);
                b.category = (BuildingCategory)EditorGUILayout.EnumPopup("分类", b.category);
                b.size = EditorGUILayout.Vector2IntField("尺寸", b.size);
                b.prefab = (GameObject)EditorGUILayout.ObjectField("预制体", b.prefab, typeof(GameObject), false);
                b.height = EditorGUILayout.FloatField("高度", b.height);
                b.color = EditorGUILayout.ColorField("颜色", b.color);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("建造限制", EditorStyles.boldLabel);
                b.maxSlopeDiff = EditorGUILayout.Slider("最大落差", b.maxSlopeDiff, 0, 5);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("建造区域规则", EditorStyles.boldLabel);
                b.zoneRule = (BuildZoneRule)EditorGUILayout.EnumPopup("规则类型", b.zoneRule);

                switch (b.zoneRule)
                {
                    case BuildZoneRule.AnyOf:
                    case BuildZoneRule.AllOf:
                        EditorGUILayout.LabelField("需要地形:", EditorStyles.miniLabel);
                        DrawBiomeSelector(ref b.requiredBiomes);
                        break;
                    case BuildZoneRule.NotIn:
                        EditorGUILayout.LabelField("禁止地貌:", EditorStyles.miniLabel);
                        DrawBiomeSelector(ref b.forbiddenBiomes);
                        break;
                    case BuildZoneRule.RequireWater:
                        EditorGUILayout.HelpBox("建筑必须放置在水中。", MessageType.Info);
                        break;
                    case BuildZoneRule.AdjacentWater:
                        EditorGUILayout.HelpBox("建筑必须相邻水域。", MessageType.Info);
                        EditorGUILayout.LabelField("自身可建地貌:", EditorStyles.miniLabel);
                        DrawBiomeSelector(ref b.requiredBiomes);
                        break;
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
                if (GUI.changed) EditorUtility.SetDirty(b);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 新建建筑 SO", GUILayout.Height(28)))
            {
                EnsureDir(BasePath + "/Buildings");
                var so = ScriptableObject.CreateInstance<BuildingDataSO>();
                so.buildingName = "新建筑";
                so.requiredBiomes = new[] { 3 }; // 草地
                var path = AssetDatabase.GenerateUniqueAssetPath(BasePath + "/Buildings/NewBuilding.asset");
                AssetDatabase.CreateAsset(so, path);
                AssetDatabase.SaveAssets();
                var list = new System.Collections.Generic.List<BuildingDataSO>(config.buildings);
                list.Add(so);
                config.buildings = list.ToArray();
                EditorUtility.SetDirty(config);
            }
            if (GUILayout.Button("+ 拖入已有 SO", GUILayout.Height(28)))
            {
                var list = new System.Collections.Generic.List<BuildingDataSO>(config.buildings);
                list.Add(null);
                config.buildings = list.ToArray();
                EditorUtility.SetDirty(config);
            }
            EditorGUILayout.EndHorizontal();

            for (int i = 0; i < config.buildings.Length; i++)
            {
                if (config.buildings[i] != null) continue;
                var so = (BuildingDataSO)EditorGUILayout.ObjectField("拖入建筑 SO", null, typeof(BuildingDataSO), false);
                if (so != null)
                {
                    config.buildings[i] = so;
                    EditorUtility.SetDirty(config);
                }
            }
        }

        // ─── 地貌多选器 (基于 BiomeRegistrySO，用户只看到名称) ───

        private void DrawBiomeSelector(ref int[] current)
        {
            var reg = config?.biomeRegistry;
            if (reg == null || reg.biomes == null || reg.biomes.Count == 0)
            {
                EditorGUILayout.LabelField("暂无地貌定义，请先在地貌贴图页添加");
                return;
            }

            var currentSet = new System.Collections.Generic.HashSet<int>(current ?? new int[0]);

            int cols = 4;
            int rows = Mathf.CeilToInt(reg.biomes.Count / (float)cols);
            for (int row = 0; row < rows; row++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    if (idx >= reg.biomes.Count) { GUILayout.FlexibleSpace(); continue; }
                    var def = reg.biomes[idx];
                    if (def == null) { GUILayout.FlexibleSpace(); continue; }
                    bool on = currentSet.Contains(def.id);
                    bool newVal = GUILayout.Toggle(on, def.displayName, "Button", GUILayout.Height(24));
                    if (newVal != on)
                    {
                        if (newVal) currentSet.Add(def.id);
                        else currentSet.Remove(def.id);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            var list = new System.Collections.Generic.List<int>(currentSet);
            list.Sort();
            current = list.ToArray();
        }

        // ════════ Tab 5: 数据 ════════

        private void DrawDataTab()
        {
            EditorGUILayout.LabelField("数据存储", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "运行时数据保存到 persistentDataPath，下次启动时自动加载。\n" +
                "路径: " + Application.persistentDataPath, MessageType.Info);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("地图数据", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("存档存在: " + (MapDataSO.HasSaveFile() ? "是" : "否"));
            if (GUILayout.Button("保存当前地图到文件", GUILayout.Height(30)))
            {
                var gen = FindObjectOfType<TerrainGenerator>();
                if (gen != null && gen.IsGenerated)
                {
                    var data = ScriptableObject.CreateInstance<MapDataSO>();
                    data.SaveFromGenerator(gen);
                    data.SaveToFile();
                    statusMsg = "✅ 地图数据已保存到 persistentDataPath";
                }
                else statusMsg = "❌ 请先生成地形";
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("建筑数据", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("存档存在: " + (BuildingSaveDataSO.HasSaveFile() ? "是" : "否"));
            if (GUILayout.Button("保存当前建筑到文件", GUILayout.Height(30)))
            {
                var bs = FindObjectOfType<GridBuildingSystem>();
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    var field = typeof(GridBuildingSystem).GetField("placedBuildings",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var dict = field?.GetValue(bs) as System.Collections.Generic.Dictionary<Vector2Int, GameObject>;
                    if (dict != null) data.SaveFromSystem(dict);
                    data.SaveToFile();
                    statusMsg = "✅ 建筑数据已保存到 persistentDataPath";
                }
                else statusMsg = "❌ 暂无建筑";
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("编辑器保存 (SO 资产)", EditorStyles.boldLabel);
            if (GUILayout.Button("保存地图数据为 SO 资产", GUILayout.Height(28)))
            {
                var gen = FindObjectOfType<TerrainGenerator>();
                if (gen != null && gen.IsGenerated)
                {
                    var data = ScriptableObject.CreateInstance<MapDataSO>();
                    data.SaveFromGenerator(gen);
                    var path = EditorUtility.SaveFilePanelInProject("保存", "MapData", "asset", "");
                    if (!string.IsNullOrEmpty(path)) { AssetDatabase.CreateAsset(data, path); AssetDatabase.SaveAssets(); statusMsg = "✅ 已保存 SO"; }
                }
            }
            if (GUILayout.Button("保存建筑数据为 SO 资产", GUILayout.Height(28)))
            {
                var bs = FindObjectOfType<GridBuildingSystem>();
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    var field = typeof(GridBuildingSystem).GetField("placedBuildings",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var dict = field?.GetValue(bs) as System.Collections.Generic.Dictionary<Vector2Int, GameObject>;
                    if (dict != null) data.SaveFromSystem(dict);
                    var path = EditorUtility.SaveFilePanelInProject("保存", "BuildingData", "asset", "");
                    if (!string.IsNullOrEmpty(path)) { AssetDatabase.CreateAsset(data, path); AssetDatabase.SaveAssets(); statusMsg = "✅ 已保存 SO"; }
                }
            }
        }

        // ════════ 自动化方法 ════════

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
                AutoInitConfigs();
                AutoInitBuildings();
                AutoInitResources();
                AutoInitScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                statusMsg = "✅ 全部初始化完成！切到「地形」页点「生成地形预览」";
            }
            catch (System.Exception e) { statusMsg = "❌ " + e.Message; Debug.LogError(e); }
        }

        private void AutoInitConfigs()
        {
            EnsureDir(BasePath);
            if (config == null) config = CreateSO<GridMapConfigSO>(BasePath + "/GridMapConfig.asset");
            if (config.terrainConfig == null) config.terrainConfig = CreateSO<TerrainConfigSO>(BasePath + "/TerrainConfig.asset");

            // 先创建地貌注册表
            if (config.biomeRegistry == null)
            {
                config.biomeRegistry = BiomeRegistrySO.CreateDefault();
                AssetDatabase.CreateAsset(config.biomeRegistry, BasePath + "/BiomeRegistry.asset");
                // 保存默认地貌定义 SO
                for (int i = 0; i < config.biomeRegistry.biomes.Count; i++)
                {
                    var def = config.biomeRegistry.biomes[i];
                    if (def != null)
                        AssetDatabase.AddObjectToAsset(def, config.biomeRegistry);
                }
            }

            if (config.biomeTextureConfig == null)
            {
                config.biomeTextureConfig = BiomeTextureConfigSO.CreateDefault(config.biomeRegistry);
                AssetDatabase.CreateAsset(config.biomeTextureConfig, BasePath + "/BiomeTextureConfig.asset");
            }
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private void AutoInitBuildings()
        {
            if (config == null) AutoInitConfigs();
            EnsureDir(BasePath + "/Buildings");
            var defs = new (string name, BuildingCategory cat, int sx, int sy, Color color, float h, float slope)[]
            {
                ("House", BuildingCategory.Housing, 1, 1, new Color(0.72f, 0.50f, 0.28f), 1.5f, 1.0f),
                ("LargeHouse", BuildingCategory.Housing, 1, 2, new Color(0.68f, 0.45f, 0.22f), 2.0f, 1.2f),
                ("Farm", BuildingCategory.Food, 2, 2, new Color(0.55f, 0.78f, 0.20f), 0.5f, 1.0f),
                ("Barn", BuildingCategory.Storage, 2, 3, new Color(0.55f, 0.45f, 0.35f), 1.8f, 1.5f),
                ("Woodcutter", BuildingCategory.Production, 1, 1, new Color(0.38f, 0.25f, 0.12f), 1.2f, 1.0f),
                ("Sawmill", BuildingCategory.Production, 1, 2, new Color(0.42f, 0.30f, 0.15f), 1.5f, 1.2f),
                ("Well", BuildingCategory.Decorative, 1, 1, new Color(0.25f, 0.55f, 0.85f), 1.0f, 1.0f),
            };
            var list = new System.Collections.Generic.List<BuildingDataSO>();
            foreach (var d in defs)
            {
                var path = $"{BasePath}/Buildings/{d.name}.asset";
                var bld = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path) ?? CreateSO<BuildingDataSO>(path);
                bld.buildingName = d.name; bld.category = d.cat; bld.size = new Vector2Int(d.sx, d.sy);
                bld.color = d.color; bld.height = d.h; bld.maxSlopeDiff = d.slope; bld.requiredBiomes = new[] { 3, 2, 4 };
                EditorUtility.SetDirty(bld); list.Add(bld);
            }
            config.buildings = list.ToArray();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private void AutoInitResources()
        {
            if (config == null) AutoInitConfigs();
            EnsureDir(BasePath + "/Resources");
            var tree = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>($"{BasePath}/Resources/Tree.asset") ?? CreateSO<ResourceNodeSO>($"{BasePath}/Resources/Tree.asset");
            tree.displayName = "树木"; tree.resourceType = ResourceType.Tree; tree.primaryColor = new Color(0.18f, 0.42f, 0.15f);
            tree.validBiomes = new[] { 4, 5, 3 }; tree.density = 0.25f; tree.minHeight = 1.2f; tree.maxHeight = 2.5f;
            EditorUtility.SetDirty(tree);

            var stone = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>($"{BasePath}/Resources/Stone.asset") ?? CreateSO<ResourceNodeSO>($"{BasePath}/Resources/Stone.asset");
            stone.displayName = "石头"; stone.resourceType = ResourceType.Stone; stone.primaryColor = new Color(0.55f, 0.52f, 0.48f);
            stone.validBiomes = new[] { 6, 3, 4 }; stone.density = 0.04f; stone.minHeight = 0.3f; stone.maxHeight = 0.6f;
            EditorUtility.SetDirty(stone);

            config.resources = new ResourceNodeSO[] { tree, stone };
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private void AutoInitScene()
        {
            if (config == null) AutoInitConfigs();
            var scene = EditorSceneManager.GetActiveScene();
            string[] toRemove = { "Terrain", "TerrainGenerator", "BuildingSystem", "TerrainEditor", "ResourceScatterer", "GameUI", "GameManager", "Main Camera", "Directional Light", "WaterPlane", "GridLines", "Buildings", "Resources" };
            foreach (var name in toRemove) { var go = GameObject.Find(name); if (go != null) Object.DestroyImmediate(go); }

            var terrainGO = new GameObject("Terrain");
            terrainGO.AddComponent<MeshFilter>(); terrainGO.AddComponent<MeshRenderer>(); terrainGO.AddComponent<MeshCollider>();
            var terrainMesh = terrainGO.AddComponent<TerrainMeshGenerator>();

            var genGO = new GameObject("TerrainGenerator");
            var gen = genGO.AddComponent<TerrainGenerator>();
            var genSO = new SerializedObject(gen); genSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig; genSO.ApplyModifiedProperties();

            var teGO = new GameObject("TerrainEditor");
            var te = teGO.AddComponent<TerrainEditor>();
            var teSO = new SerializedObject(te);
            teSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            teSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            var camGO = GameObject.Find("Main Camera") ?? new GameObject("Main Camera");
            if (camGO.GetComponent<Camera>() == null) camGO.AddComponent<Camera>();
            camGO.tag = "MainCamera";
            if (camGO.GetComponent<AudioListener>() == null) camGO.AddComponent<AudioListener>();
            teSO.FindProperty("mainCamera").objectReferenceValue = camGO.GetComponent<Camera>();
            teSO.ApplyModifiedProperties();

            var rsGO = new GameObject("ResourceScatterer");
            var rs = rsGO.AddComponent<ResourceScatterer>();
            var rsSO = new SerializedObject(rs);
            rsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            rsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            if (config.resources != null) { rsSO.FindProperty("treeResource").objectReferenceValue = System.Array.Find(config.resources, r => r.resourceType == ResourceType.Tree);
            rsSO.FindProperty("stoneResource").objectReferenceValue = System.Array.Find(config.resources, r => r.resourceType == ResourceType.Stone); }
            rsSO.ApplyModifiedProperties();

            var bsGO = new GameObject("BuildingSystem");
            var bs = bsGO.AddComponent<GridBuildingSystem>();
            var bsSO = new SerializedObject(bs);
            bsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            bsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            bsSO.FindProperty("mainCamera").objectReferenceValue = camGO.GetComponent<Camera>();
            if (config.buildings != null) { var ap = bsSO.FindProperty("availableBuildings"); ap.arraySize = config.buildings.Length; for (int i = 0; i < config.buildings.Length; i++) ap.GetArrayElementAtIndex(i).objectReferenceValue = config.buildings[i]; }
            bsSO.ApplyModifiedProperties();

            var uiGO = new GameObject("GameUI"); uiGO.AddComponent<GameUI>();

            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.52f, 0.68f, 0.85f);
            cam.orthographic = false; cam.fieldOfView = 50f; cam.allowHDR = false; cam.allowMSAA = false;
            if (camGO.GetComponent<TopDownCameraController>() == null) camGO.AddComponent<TopDownCameraController>();

            var lightGO = new GameObject("Directional Light");
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.3f; light.color = new Color(1.0f, 0.95f, 0.82f); light.shadows = LightShadows.Soft;

            var gmGO = new GameObject("GameManager");
            var gm = gmGO.AddComponent<GameManager>();
            var gmSO = new SerializedObject(gm);
            gmSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig;
            gmSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            gmSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            gmSO.FindProperty("terrainEditor").objectReferenceValue = te;
            gmSO.FindProperty("resourceScatterer").objectReferenceValue = rs;
            gmSO.FindProperty("buildingSystem").objectReferenceValue = bs;
            gmSO.FindProperty("gameUI").objectReferenceValue = uiGO.GetComponent<GameUI>();
            gmSO.FindProperty("cameraController").objectReferenceValue = camGO.GetComponent<TopDownCameraController>();
            gmSO.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            statusMsg = "✅ 场景已创建并保存";
        }

        private void GenerateTerrainPreview()
        {
            if (config?.terrainConfig == null) { statusMsg = "❌ 请先初始化"; return; }
            var gen = FindObjectOfType<TerrainGenerator>();
            var mesh = FindObjectOfType<TerrainMeshGenerator>();
            if (gen == null || mesh == null) { statusMsg = "❌ 未找到场景对象，请先初始化场景"; return; }
            var field = typeof(TerrainGenerator).GetField("terrainData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(gen, config.terrainConfig);
            gen.Generate();
            mesh.GenerateMesh(gen.Grid, gen.Width, gen.Height, config.terrainConfig.seed);
            var camCtrl = Camera.main?.GetComponent<TopDownCameraController>();
            if (camCtrl != null) { camCtrl.SetBounds(gen.Width, gen.Height); camCtrl.FocusOn(new Vector3(gen.Width / 2f, 0, gen.Height / 2f)); }
            var rs = FindObjectOfType<ResourceScatterer>();
            if (rs != null) { rs.startingAreaCenter = new Vector2Int(gen.Width / 2, gen.Height / 2); rs.startingAreaRadius = config.terrainConfig.startingAreaRadius; rs.SetSeed(config.terrainConfig.seed); rs.globalDensity = config.terrainConfig.resourceDensity; rs.Scatter(); }
            statusMsg = $"✅ 地形已生成: {gen.Width}×{gen.Height}, 河流 {gen.Rivers?.Count ?? 0}, 资源 {rs?.ResourceCount ?? 0}";
        }

        private void ClearTerrainPreview()
        {
            var mesh = FindObjectOfType<TerrainMeshGenerator>();
            var rs = FindObjectOfType<ResourceScatterer>();
            var bs = FindObjectOfType<GridBuildingSystem>();

            if (mesh != null) mesh.Clear();
            if (rs != null) rs.Clear();

            // Clear buildings
            if (bs != null)
            {
                var field = typeof(GridBuildingSystem).GetField("placedBuildings",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var dict = field?.GetValue(bs) as System.Collections.Generic.Dictionary<Vector2Int, GameObject>;
                if (dict != null)
                {
                    foreach (var kvp in dict)
                        if (kvp.Value != null) Object.DestroyImmediate(kvp.Value);
                    dict.Clear();
                }
                var occField = typeof(GridBuildingSystem).GetField("occupiedCells",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var occSet = occField?.GetValue(bs) as System.Collections.Generic.HashSet<Vector2Int>;
                occSet?.Clear();
            }

            // Clear water plane
            var waterGO = GameObject.Find("WaterPlane");
            if (waterGO != null) Object.DestroyImmediate(waterGO);

            // Clear grid lines
            var gridGO = GameObject.Find("GridLines");
            if (gridGO != null) Object.DestroyImmediate(gridGO);

            statusMsg = "🧹 地形预览已清理";
            Debug.Log("[GridMap] 地形预览已清理");
        }
    }
}
