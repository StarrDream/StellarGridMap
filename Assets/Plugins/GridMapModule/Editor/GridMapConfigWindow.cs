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
using GridMap.Generation;
using GridMap.Economy;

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
        private readonly string[] tabNames = { "初始化", "地形", "地貌贴图", "资源", "建筑", "数据", "模板", "调试" };
        private readonly string[] tabIcons = { "🚀", "⛰", "🎨", "🌳", "🏠", "💾", "📋", "🔍" };

        private GridMapConfigSO config;
        private Vector2 contentScroll;
        private string statusMsg = "";

        // 模板
        private WorldProfileSO worldProfile;
        // 调试
        private Generation.DebugOverlayView.DebugLayer debugLayer = Generation.DebugOverlayView.DebugLayer.关闭;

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
                EditorGUILayout.LabelField($"地貌注册表: {(config.biomeRegistry ? "✅" : "❌")}");
                EditorGUILayout.LabelField($"地貌数量: {config.biomeRegistry?.biomes.Count ?? 0}");
                EditorGUILayout.LabelField($"地形配置: {(config.terrainConfig ? "✅" : "❌")}");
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
                case 6: DrawTemplateTab(); break;
                case 7: DrawDebugTab(); break;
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
                "• 设置相机和灯光\n" +
                "• 生成静态代码 (GridMapGenerated.cs)\n\n" +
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

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("代码生成", EditorStyles.boldLabel);
            if (GUILayout.Button("⚙ 生成静态代码 (GridMapGenerated.cs)", GUILayout.Height(28)))
                GridMapCodeGenerator.Generate();
        }

        // ════════ Tab 1: 地形 ════════

        private void DrawTerrainTab()
        {
            if (config?.terrainConfig == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            var tc = config.terrainConfig;

            // ─── 地形预设 ───
            EditorGUILayout.LabelField("地形预设", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("⛰ 山谷", GUILayout.Height(36)))
            {
                tc.ApplyPreset(TerrainPreset.Valley);
                ApplyPresetAndPreview();
            }
            if (GUILayout.Button("🌿 平原", GUILayout.Height(36)))
            {
                tc.ApplyPreset(TerrainPreset.Plains);
                ApplyPresetAndPreview();
            }
            if (GUILayout.Button("🌊 水世界", GUILayout.Height(36)))
            {
                tc.ApplyPreset(TerrainPreset.WaterWorld);
                ApplyPresetAndPreview();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();

            // ─── 地图尺寸 ───
            EditorGUILayout.LabelField("地图尺寸", EditorStyles.boldLabel);
            tc.mapSize = (MapSize)EditorGUILayout.EnumPopup("尺寸", tc.mapSize);
            if (tc.mapSize == MapSize.Custom)
            {
                tc.customWidth = EditorGUILayout.IntField("宽度", tc.customWidth);
                tc.customHeight = EditorGUILayout.IntField("高度", tc.customHeight);
            }
            EditorGUILayout.LabelField($"实际: {tc.mapWidth} × {tc.mapHeight}");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("种子", EditorStyles.boldLabel);
            tc.seedString = EditorGUILayout.TextField("种子(字符串)", tc.seedString);
            if (string.IsNullOrEmpty(tc.seedString))
                tc.seed = EditorGUILayout.IntField("种子(数字)", tc.seed);
            else
                EditorGUILayout.LabelField($"有效种子: {tc.effectiveSeed}", EditorStyles.miniLabel);

            // ═══ 地形配置 ═══
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("地形配置", EditorStyles.boldLabel);
            tc.flatness = EditorGUILayout.Slider("平坦度", tc.flatness, 0, 1);
            tc.mountainStrength = EditorGUILayout.Slider("山峦强度", tc.mountainStrength, 0, 0.5f);
            tc.smoothness = EditorGUILayout.Slider("平滑度", tc.smoothness, 0, 1);
            tc.moisture = EditorGUILayout.Slider("湿度", tc.moisture, 0, 1);
            EditorGUILayout.LabelField("0=干燥(沙地/草原) 0.5=正常 1=湿润(雨林)", EditorStyles.miniLabel);

            // ═══ 水系统配置 ═══
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("水系统配置", EditorStyles.boldLabel);
            tc.waterMode = (TerrainDataSO.WaterMode)EditorGUILayout.EnumPopup("水域模式", tc.waterMode);
            if (tc.waterMode == TerrainDataSO.WaterMode.水域为主)
            {
                tc.landRatio = EditorGUILayout.Slider("陆地占比", tc.landRatio, 0.05f, 0.8f);
                EditorGUILayout.LabelField("先铺满水，噪声高的地方生成陆地岛屿", EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.LabelField("地形噪声生成陆地，水系统挖河流和湖泊", EditorStyles.miniLabel);
            }
            tc.seaLevel = EditorGUILayout.Slider("水位基准", tc.seaLevel, 0.1f, 0.6f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("河流", EditorStyles.boldLabel);
            tc.riverCount = EditorGUILayout.IntSlider("河流数量", tc.riverCount, 0, 8);
            tc.riverWidth = EditorGUILayout.IntSlider("河道宽度", tc.riverWidth, 1, 5);
            tc.riverMinLength = EditorGUILayout.Slider("最小长度", tc.riverMinLength, 0.5f, 3f);
            tc.riverMeander = EditorGUILayout.Slider("蜿蜒强度", tc.riverMeander, 0.3f, 0.8f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("湖泊", EditorStyles.boldLabel);
            tc.generateLakes = EditorGUILayout.Toggle("生成湖泊", tc.generateLakes);
            if (tc.generateLakes)
            {
                tc.lakeCount = EditorGUILayout.IntSlider("数量上限", tc.lakeCount, 0, 20);
                tc.lakeMinRadius = EditorGUILayout.Slider("最小半径", tc.lakeMinRadius, 0.02f, 0.12f);
                tc.lakeMaxRadius = EditorGUILayout.Slider("最大半径", tc.lakeMaxRadius, 0.05f, 0.20f);
                tc.lakeIrregularity = EditorGUILayout.Slider("岸线曲折度", tc.lakeIrregularity, 0.3f, 0.7f);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("其他", EditorStyles.boldLabel);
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
            if (config == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            var reg = config.biomeRegistry;
            var btc = config.biomeTextureConfig;

            if (reg == null)
            {
                EditorGUILayout.LabelField("地貌注册表未创建");
                if (GUILayout.Button("创建地貌注册表", GUILayout.Height(28)))
                {
                    reg = BiomeRegistrySO.CreateDefault();
                    AssetDatabase.CreateAsset(reg, BasePath + "/BiomeRegistry.asset");
                    AssetDatabase.SaveAssets();
                    config.biomeRegistry = reg;
                    EditorUtility.SetDirty(config);
                }
                return;
            }

            // 全局贴图参数
            if (btc != null)
            {
                EditorGUILayout.LabelField("贴图渲染参数", EditorStyles.boldLabel);
                btc.textureTileSize = EditorGUILayout.IntField("贴图分辨率", btc.textureTileSize);
                btc.pixelsPerCell = EditorGUILayout.IntSlider("每格像素", btc.pixelsPerCell, 2, 16);
                EditorGUILayout.Space();
            }

            EditorGUILayout.HelpBox("每个地貌有唯一递增 ID。添加新地貌后，资源和建筑可通过名称选择。", MessageType.Info);
            EditorGUILayout.Space();

            // 地貌列表（注册表 + 贴图参数合一）
            EditorGUILayout.LabelField("地貌列表 (" + reg.biomes.Count + ")", EditorStyles.boldLabel);

            for (int i = 0; i < reg.biomes.Count; i++)
            {
                var b = reg.biomes[i];
                if (b == null) continue;
                EditorGUILayout.BeginVertical("box");

                // 标题行：名称 + ID + 删除
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(b.displayName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("ID: " + b.id, EditorStyles.miniLabel, GUILayout.Width(80));
                if (GUILayout.Button("删除", GUILayout.Width(50)))
                {
                    reg.RemoveBiome(b.id);
                    EditorUtility.SetDirty(reg);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                // 基本信息
                b.displayName = EditorGUILayout.TextField("名称", b.displayName);
                b.color = EditorGUILayout.ColorField("标识色", b.color);
                b.isWater = EditorGUILayout.Toggle("是否水域", b.isWater);
                b.pathCost = EditorGUILayout.IntSlider("寻路成本", b.pathCost, 0, 255);

                // 地貌判定阈值
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("地貌判定阈值", EditorStyles.boldLabel);
                b.minElevation = EditorGUILayout.Slider("最低高度", b.minElevation, 0, 1);
                b.maxElevation = EditorGUILayout.Slider("最高高度", b.maxElevation, 0, 1);
                b.minMoisture = EditorGUILayout.Slider("最低湿度", b.minMoisture, 0, 1);
                b.maxMoisture = EditorGUILayout.Slider("最高湿度", b.maxMoisture, 0, 1);
                b.priority = EditorGUILayout.IntField("优先级", b.priority);

                // 贴图参数
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("贴图", EditorStyles.boldLabel);
                var newTex = (Texture2D)EditorGUILayout.ObjectField("自定义贴图", b.customTexture, typeof(Texture2D), false);
                if (newTex != b.customTexture) { b.customTexture = newTex; EditorUtility.SetDirty(reg); }

                if (b.customTexture == null)
                {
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

            if (GUILayout.Button("+ 添加地貌", GUILayout.Height(28)))
            {
                reg.AddBiome("新地貌");
                EditorUtility.SetDirty(reg);
            }

            if (GUI.changed) EditorUtility.SetDirty(reg);
        }

        // ════════ Tab 3: 资源 ════════

        private void DrawResourceTab()
        {
            if (config == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            if (config.resources == null) config.resources = new ResourceNodeSO[0];
            var reg = config.resourceTypeRegistry;

            // 资源类型注册表
            if (reg != null)
            {
                EditorGUILayout.LabelField("资源类型注册表", EditorStyles.boldLabel);
                for (int i = 0; i < reg.defs.Count; i++)
                {
                    var d = reg.defs[i];
                    EditorGUILayout.BeginHorizontal("box");
                    EditorGUILayout.LabelField("ID: " + d.id, EditorStyles.miniLabel, GUILayout.Width(60));
                    d.displayName = EditorGUILayout.TextField(d.displayName, GUILayout.Width(100));
                    d.color = EditorGUILayout.ColorField(d.color, GUILayout.Width(80));
                    if (GUILayout.Button("删除", GUILayout.Width(50)))
                    {
                        reg.Remove(d.id);
                        EditorUtility.SetDirty(reg);
                    }
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("+ 添加资源类型", GUILayout.Height(24)))
                {
                    reg.Add("新类型");
                    EditorUtility.SetDirty(reg);
                }
                EditorGUILayout.Space();
            }

            EditorGUILayout.HelpBox("添加资源 SO 后配置全部参数。类型和地貌都通过 ID 关联。", MessageType.Info);
            EditorGUILayout.Space();

            for (int i = 0; i < config.resources.Length; i++)
            {
                var r = config.resources[i];
                if (r == null) continue;
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(r.displayName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("ID: " + r.typeId, EditorStyles.miniLabel, GUILayout.Width(60));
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
                DrawTypeSelector("资源类型", ref r.typeId, reg);
                r.prefab = (GameObject)EditorGUILayout.ObjectField("预制体", r.prefab, typeof(GameObject), false);
                r.proceduralMeshType = EditorGUILayout.IntPopup("程序化模型", r.proceduralMeshType, new[] { "树木", "石头" }, new[] { 0, 1 });
                r.density = EditorGUILayout.Slider("密度", r.density, 0, 1);
                r.primaryColor = EditorGUILayout.ColorField("主色", r.primaryColor);
                r.minHeight = EditorGUILayout.FloatField("最小高度", r.minHeight);
                r.maxHeight = EditorGUILayout.FloatField("最大高度", r.maxHeight);

                EditorGUILayout.LabelField("可分布地貌", EditorStyles.boldLabel);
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
                so.validBiomes = new[] { 3 };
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
                list.Add(null);
                config.resources = list.ToArray();
                EditorUtility.SetDirty(config);
            }
            EditorGUILayout.EndHorizontal();

            for (int i = 0; i < config.resources.Length; i++)
            {
                if (config.resources[i] != null) continue;
                var so = (ResourceNodeSO)EditorGUILayout.ObjectField("拖入资源 SO", null, typeof(ResourceNodeSO), false);
                if (so != null) { config.resources[i] = so; EditorUtility.SetDirty(config); }
            }
        }

        // ════════ Tab 4: 建筑 ════════

        private void DrawBuildingTab()
        {
            if (config == null) { EditorGUILayout.LabelField("请先初始化"); return; }
            if (config.buildings == null) config.buildings = new BuildingDataSO[0];
            var reg = config.buildingCategoryRegistry;

            // 建筑分类注册表
            if (reg != null)
            {
                EditorGUILayout.LabelField("建筑分类注册表", EditorStyles.boldLabel);
                for (int i = 0; i < reg.defs.Count; i++)
                {
                    var d = reg.defs[i];
                    EditorGUILayout.BeginHorizontal("box");
                    EditorGUILayout.LabelField("ID: " + d.id, EditorStyles.miniLabel, GUILayout.Width(60));
                    d.displayName = EditorGUILayout.TextField(d.displayName, GUILayout.Width(100));
                    d.color = EditorGUILayout.ColorField(d.color, GUILayout.Width(80));
                    if (GUILayout.Button("删除", GUILayout.Width(50)))
                    {
                        reg.Remove(d.id);
                        EditorUtility.SetDirty(reg);
                    }
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("+ 添加建筑分类", GUILayout.Height(24)))
                {
                    reg.Add("新分类");
                    EditorUtility.SetDirty(reg);
                }
                EditorGUILayout.Space();
            }

            EditorGUILayout.HelpBox("添加建筑 SO 后配置全部参数。分类和地貌都通过 ID 关联。", MessageType.Info);
            EditorGUILayout.Space();

            for (int i = 0; i < config.buildings.Length; i++)
            {
                var b = config.buildings[i];
                if (b == null) continue;
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(b.buildingName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("分类ID: " + b.categoryId, EditorStyles.miniLabel, GUILayout.Width(80));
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
                DrawTypeSelector("分类", ref b.categoryId, reg);
                // Sync categoryName from registry for runtime use
                if (reg != null) b.categoryName = reg.GetName(b.categoryId);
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
                    case BuildZoneRule.任一匹配:
                    case BuildZoneRule.全部匹配:
                        EditorGUILayout.LabelField("需要地貌:", EditorStyles.miniLabel);
                        DrawBiomeSelector(ref b.requiredBiomes);
                        break;
                    case BuildZoneRule.排除地貌:
                        EditorGUILayout.LabelField("禁止地貌:", EditorStyles.miniLabel);
                        DrawBiomeSelector(ref b.forbiddenBiomes);
                        break;
                    case BuildZoneRule.必须水域:
                        EditorGUILayout.HelpBox("建筑必须放置在水中。", MessageType.Info);
                        break;
                    case BuildZoneRule.必须邻水:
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
                so.requiredBiomes = new[] { 3 };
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
                if (so != null) { config.buildings[i] = so; EditorUtility.SetDirty(config); }
            }
        }

        // ─── 类型选择器 (从 TypeDefRegistrySO 读取，显示名称，绑定 ID) ───

        private void DrawTypeSelector(string label, ref int current, TypeDefRegistrySO reg)
        {
            if (reg == null || reg.defs.Count == 0)
            {
                EditorGUILayout.LabelField(label, "无可用类型");
                return;
            }
            var names = reg.GetAllNames();
            var ids = reg.GetAllIds();
            int selectedIdx = 0;
            for (int i = 0; i < ids.Length; i++) if (ids[i] == current) { selectedIdx = i; break; }
            int newIdx = EditorGUILayout.Popup(label, selectedIdx, names);
            if (newIdx >= 0 && newIdx < ids.Length) current = ids[newIdx];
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
                var refs = GridMapSceneRefs.Find();
                var gen = refs != null ? refs.terrainGenerator : null;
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
                var refs = GridMapSceneRefs.Find();
                var bs = refs != null ? refs.buildingSystem : null;
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    data.SaveFromSystem(bs.GetPlacedBuildings());
                    data.SaveToFile();
                    statusMsg = "✅ 建筑数据已保存到 persistentDataPath";
                }
                else statusMsg = "❌ 暂无建筑";
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("编辑器保存 (SO 资产)", EditorStyles.boldLabel);
            if (GUILayout.Button("保存地图数据为 SO 资产", GUILayout.Height(28)))
            {
                var refs = GridMapSceneRefs.Find();
                var gen = refs != null ? refs.terrainGenerator : null;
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
                var refs = GridMapSceneRefs.Find();
                var bs = refs != null ? refs.buildingSystem : null;
                if (bs != null && bs.PlacedCount > 0)
                {
                    var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
                    data.SaveFromSystem(bs.GetPlacedBuildings());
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
                GridMapCodeGenerator.Generate();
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
            }

            // 资源类型注册表
            if (config.resourceTypeRegistry == null)
            {
                config.resourceTypeRegistry = TypeDefRegistrySO.CreateDefault(
                    ("树木", new Color(0.18f, 0.42f, 0.15f)),
                    ("石头", new Color(0.55f, 0.52f, 0.48f))
                );
                AssetDatabase.CreateAsset(config.resourceTypeRegistry, BasePath + "/ResourceTypeRegistry.asset");
            }

            // 建筑分类注册表
            if (config.buildingCategoryRegistry == null)
            {
                config.buildingCategoryRegistry = TypeDefRegistrySO.CreateDefault(
                    ("住房", new Color(0.72f, 0.50f, 0.28f)),
                    ("食物", new Color(0.55f, 0.78f, 0.20f)),
                    ("生产", new Color(0.38f, 0.25f, 0.12f)),
                    ("仓库", new Color(0.50f, 0.50f, 0.56f)),
                    ("装饰", new Color(0.25f, 0.55f, 0.85f))
                );
                AssetDatabase.CreateAsset(config.buildingCategoryRegistry, BasePath + "/BuildingCategoryRegistry.asset");
            }

            if (config.biomeTextureConfig == null)
            {
                config.biomeTextureConfig = CreateInstance<BiomeTextureConfigSO>();
                AssetDatabase.CreateAsset(config.biomeTextureConfig, BasePath + "/BiomeTextureConfig.asset");
            }
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private void AutoInitBuildings()
        {
            if (config == null) AutoInitConfigs();
            EnsureDir(BasePath + "/Buildings");
            var defs = new (string name, int catId, string catName, int sx, int sy, Color color, float h, float slope)[]
            {
                ("House", 1, "住房", 1, 1, new Color(0.72f, 0.50f, 0.28f), 1.5f, 1.0f),
                ("LargeHouse", 1, "住房", 1, 2, new Color(0.68f, 0.45f, 0.22f), 2.0f, 1.2f),
                ("Farm", 2, "食物", 2, 2, new Color(0.55f, 0.78f, 0.20f), 0.5f, 1.0f),
                ("Barn", 4, "仓库", 2, 3, new Color(0.55f, 0.45f, 0.35f), 1.8f, 1.5f),
                ("Woodcutter", 3, "生产", 1, 1, new Color(0.38f, 0.25f, 0.12f), 1.2f, 1.0f),
                ("Sawmill", 3, "生产", 1, 2, new Color(0.42f, 0.30f, 0.15f), 1.5f, 1.2f),
                ("Well", 5, "装饰", 1, 1, new Color(0.25f, 0.55f, 0.85f), 1.0f, 1.0f),
            };
            var list = new System.Collections.Generic.List<BuildingDataSO>();
            foreach (var d in defs)
            {
                var path = $"{BasePath}/Buildings/{d.name}.asset";
                var bld = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path) ?? CreateSO<BuildingDataSO>(path);
                bld.buildingName = d.name; bld.categoryId = d.catId; bld.categoryName = d.catName; bld.size = new Vector2Int(d.sx, d.sy);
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
            tree.displayName = "树木"; tree.typeId = 1; tree.primaryColor = new Color(0.18f, 0.42f, 0.15f);
            tree.validBiomes = new[] { 4, 5, 3 }; tree.density = 0.25f; tree.minHeight = 1.2f; tree.maxHeight = 2.5f;
            EditorUtility.SetDirty(tree);

            var stone = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>($"{BasePath}/Resources/Stone.asset") ?? CreateSO<ResourceNodeSO>($"{BasePath}/Resources/Stone.asset");
            stone.displayName = "石头"; stone.typeId = 2; stone.primaryColor = new Color(0.55f, 0.52f, 0.48f);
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
            string[] toRemove = { "Terrain", "TerrainGenerator", "BuildingSystem", "TerrainEditor", "ResourceScatterer", "GameUI", "GameManager", "Main Camera", "Directional Light", "WaterPlane", "GridLines", "Buildings", "Resources", "GridMapRoot" };
            foreach (var name in toRemove) { var go = GameObject.Find(name); if (go != null) Object.DestroyImmediate(go); }

            // Create root with GridMapSceneRefs
            var rootGO = new GameObject("GridMapRoot");
            var refs = rootGO.AddComponent<GridMapSceneRefs>();

            var terrainGO = new GameObject("Terrain");
            terrainGO.transform.SetParent(rootGO.transform, false);
            terrainGO.AddComponent<MeshFilter>(); terrainGO.AddComponent<MeshRenderer>(); terrainGO.AddComponent<MeshCollider>();
            var terrainMesh = terrainGO.AddComponent<TerrainMeshGenerator>();
            var tmSO = new SerializedObject(terrainMesh);
            tmSO.FindProperty("biomeRegistry").objectReferenceValue = config.biomeRegistry;
            tmSO.FindProperty("seaLevel").floatValue = config.terrainConfig.seaLevel;
            tmSO.FindProperty("heightScale").floatValue = config.terrainConfig.heightScale;
            tmSO.ApplyModifiedProperties();

            var genGO = new GameObject("TerrainGenerator");
            genGO.transform.SetParent(rootGO.transform, false);
            var gen = genGO.AddComponent<TerrainGenerator>();
            var genSO = new SerializedObject(gen);
            genSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig;
            genSO.FindProperty("biomeRegistry").objectReferenceValue = config.biomeRegistry;
            genSO.ApplyModifiedProperties();

            var teGO = new GameObject("TerrainEditor");
            teGO.transform.SetParent(rootGO.transform, false);
            var te = teGO.AddComponent<TerrainEditor>();
            var teSO = new SerializedObject(te);
            teSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            teSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
            teSO.FindProperty("mainCamera").objectReferenceValue = cam;
            teSO.ApplyModifiedProperties();

            var rsGO = new GameObject("ResourceScatterer");
            rsGO.transform.SetParent(rootGO.transform, false);
            var rs = rsGO.AddComponent<ResourceScatterer>();
            var rsSO = new SerializedObject(rs);
            rsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            rsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            if (config.resources != null) {
                rsSO.FindProperty("treeResource").objectReferenceValue = System.Array.Find(config.resources, r => r.displayName == "树木");
                rsSO.FindProperty("stoneResource").objectReferenceValue = System.Array.Find(config.resources, r => r.displayName == "石头");
            }
            rsSO.ApplyModifiedProperties();

            var bsGO = new GameObject("BuildingSystem");
            bsGO.transform.SetParent(rootGO.transform, false);
            var bs = bsGO.AddComponent<GridBuildingSystem>();
            var bsSO = new SerializedObject(bs);
            bsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            bsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            bsSO.FindProperty("mainCamera").objectReferenceValue = cam;
            bsSO.FindProperty("categoryRegistry").objectReferenceValue = config.buildingCategoryRegistry;
            bsSO.FindProperty("resourceTypeRegistry").objectReferenceValue = config.resourceTypeRegistry;
            if (config.buildings != null) { var ap = bsSO.FindProperty("availableBuildings"); ap.arraySize = config.buildings.Length; for (int i = 0; i < config.buildings.Length; i++) ap.GetArrayElementAtIndex(i).objectReferenceValue = config.buildings[i]; }
            bsSO.ApplyModifiedProperties();

            var uiGO = new GameObject("GameUI");
            uiGO.transform.SetParent(rootGO.transform, false);
            var gameUI = uiGO.AddComponent<GameUI>();
            var uiSO = new SerializedObject(gameUI);
            uiSO.FindProperty("buildingSystem").objectReferenceValue = bs;
            uiSO.FindProperty("terrainEditor").objectReferenceValue = te;
            uiSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            uiSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            uiSO.FindProperty("resourceScatterer").objectReferenceValue = rs;
            uiSO.FindProperty("resourceTypeRegistry").objectReferenceValue = config.resourceTypeRegistry;
            uiSO.ApplyModifiedProperties();

            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.52f, 0.68f, 0.85f);
            cam.orthographic = false; cam.fieldOfView = 50f; cam.allowHDR = false; cam.allowMSAA = false;
            var camCtrl = camGO.AddComponent<CameraController.TopDownCameraController>();

            var lightGO = new GameObject("Directional Light");
            lightGO.transform.SetParent(rootGO.transform, false);
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.3f; light.color = new Color(1.0f, 0.95f, 0.82f); light.shadows = LightShadows.Soft;

            var gmGO = new GameObject("GameManager");
            gmGO.transform.SetParent(rootGO.transform, false);
            var gm = gmGO.AddComponent<GameManager>();
            var gmSO = new SerializedObject(gm);
            gmSO.FindProperty("config").objectReferenceValue = config;
            gmSO.FindProperty("terrainData").objectReferenceValue = config.terrainConfig;
            gmSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            gmSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            gmSO.FindProperty("terrainEditor").objectReferenceValue = te;
            gmSO.FindProperty("resourceScatterer").objectReferenceValue = rs;
            gmSO.FindProperty("buildingSystem").objectReferenceValue = bs;
            gmSO.FindProperty("gameUI").objectReferenceValue = gameUI;
            gmSO.FindProperty("cameraController").objectReferenceValue = camCtrl;
            gmSO.ApplyModifiedProperties();

            // Populate GridMapSceneRefs
            var refsSO = new SerializedObject(refs);
            refsSO.FindProperty("terrainGenerator").objectReferenceValue = gen;
            refsSO.FindProperty("terrainMesh").objectReferenceValue = terrainMesh;
            refsSO.FindProperty("terrainEditor").objectReferenceValue = te;
            refsSO.FindProperty("resourceScatterer").objectReferenceValue = rs;
            refsSO.FindProperty("buildingSystem").objectReferenceValue = bs;
            refsSO.FindProperty("gameUI").objectReferenceValue = gameUI;
            refsSO.FindProperty("gameManager").objectReferenceValue = gm;
            refsSO.FindProperty("cameraController").objectReferenceValue = camCtrl;
            refsSO.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            statusMsg = "✅ 场景已创建并保存";
        }

        // ════════ Tab 6: 模板 ════════

        private void DrawTemplateTab()
        {
            EditorGUILayout.LabelField("世界模板", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "选择模板快速切换世界风格。每个模板预配置地形参数、资源分布、建筑规则。\n" +
                "模板不影响已生成的地图，点击「应用并生成」生效。", MessageType.Info);
            EditorGUILayout.Space();

            // 模板选择
            WorldProfileSO.TemplateType selectedTemplate = WorldProfileSO.TemplateType.自定义;
            if (worldProfile != null) selectedTemplate = worldProfile.templateType;
            selectedTemplate = (WorldProfileSO.TemplateType)EditorGUILayout.EnumPopup("模板类型", selectedTemplate);
            EditorGUILayout.Space();

            // 模板描述
            string desc = selectedTemplate switch
            {
                WorldProfileSO.TemplateType.荒野生存 => "森林比例高，水源中等偏少，基础资源靠近出生区，稀有资源远离出生区，危险区逐渐增强",
                WorldProfileSO.TemplateType.岛屿生存 => "海岸明显，淡水稀缺，可建造区集中，椰树/石头/鱼类资源，风暴/洪水风险",
                WorldProfileSO.TemplateType.殖民地经营 => "平原比例高，农业适宜区明显，矿区较远，道路候选清晰，扩张区明显",
                WorldProfileSO.TemplateType.工业经营 => "矿物资源丰富，水源和物流重要，工业区适宜性高，住宅区远离污染",
                WorldProfileSO.TemplateType.农场经营 => "地形平缓，水源充足，土壤肥力分布明显，耕地区和建筑区清晰",
                _ => "自定义参数，不使用预设模板",
            };
            EditorGUILayout.HelpBox(desc, MessageType.Info);
            EditorGUILayout.Space();

            // 管线阶段开关
            EditorGUILayout.LabelField("管线阶段", EditorStyles.boldLabel);
            if (worldProfile != null)
            {
                var p = worldProfile.pipeline;
                p.heightGeneration = EditorGUILayout.Toggle("高度生成", p.heightGeneration);
                p.waterGeneration = EditorGUILayout.Toggle("水源生成", p.waterGeneration);
                p.buildableAnalysis = EditorGUILayout.Toggle("可建造分析", p.buildableAnalysis);
                p.zoneSuitability = EditorGUILayout.Toggle("区域适宜性", p.zoneSuitability);
                p.resourceScatter = EditorGUILayout.Toggle("资源散布", p.resourceScatter);
                p.chunkBuild = EditorGUILayout.Toggle("Chunk构建", p.chunkBuild);
                EditorGUILayout.Space();
            }

            // 创建/加载 WorldProfile
            EditorGUILayout.LabelField("模板资产", EditorStyles.boldLabel);
            worldProfile = (WorldProfileSO)EditorGUILayout.ObjectField("WorldProfile", worldProfile, typeof(WorldProfileSO), false);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("创建默认模板", GUILayout.Height(28)))
            {
                EnsureDir(BasePath);
                worldProfile = CreateSO<WorldProfileSO>(BasePath + "/WorldProfile.asset");
                worldProfile.terrainConfig = config.terrainConfig;
                worldProfile.biomeRegistry = config.biomeRegistry;
                worldProfile.resources = config.resources;
                worldProfile.buildings = config.buildings;
                EditorUtility.SetDirty(worldProfile);
                AssetDatabase.SaveAssets();
                statusMsg = "✅ WorldProfile 已创建";
            }
            if (GUILayout.Button("应用模板并生成", GUILayout.Height(28)))
            {
                if (worldProfile == null) { statusMsg = "❌ 请先创建或选择 WorldProfile"; return; }
                worldProfile.ApplyTemplate(selectedTemplate);
                EditorUtility.SetDirty(worldProfile);
                AssetDatabase.SaveAssets();
                GenerateTerrainPreview();
                statusMsg = "✅ 模板已应用并生成预览";
            }
            EditorGUILayout.EndHorizontal();
        }

        // ════════ Tab 7: 调试 ════════

        private void DrawDebugTab()
        {
            EditorGUILayout.LabelField("调试图层", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "选择调试图层在 Game View 左下角显示。运行时可用。\n" +
                "需要场景中有 DebugOverlayView 组件（自动添加）。", MessageType.Info);
            EditorGUILayout.Space();

            debugLayer = (DebugOverlayView.DebugLayer)EditorGUILayout.EnumPopup("图层", debugLayer);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("图层说明", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("HeightMap: 高度灰度图", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("SlopeMap: 坡度热力图（亮=陡）", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("WaterMask: 水域蓝色/陆地灰白", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("WaterDistance: 距水距离渐变", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("BuildableMask: 可建造绿/不可建造红", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("BiomeMap: 地貌颜色图", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("ZoneSuitability: 住宅红/农业绿/工业蓝", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("ResourceDensity: 资源密度绿", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("BuildingSuitability: 建筑适宜黄", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("ChunkBoundary: Chunk边界红线", EditorStyles.miniLabel);

            EditorGUILayout.Space();
            if (GUILayout.Button("应用到场景", GUILayout.Height(30)))
            {
                var refs = GridMapSceneRefs.Find();
                DebugOverlayView overlay = refs != null ? refs.debugOverlay : null;
                if (overlay == null)
                {
                    var go = new GameObject("DebugOverlay");
                    if (refs != null) go.transform.SetParent(refs.transform, false);
                    overlay = go.AddComponent<DebugOverlayView>();
                    // Wire terrainGen via SerializedObject
                    if (refs != null && refs.terrainGenerator != null)
                    {
                        var ovSO = new SerializedObject(overlay);
                        ovSO.FindProperty("terrainGen").objectReferenceValue = refs.terrainGenerator;
                        ovSO.ApplyModifiedProperties();
                    }
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
                overlay.SetLayer(debugLayer);
                statusMsg = debugLayer == DebugOverlayView.DebugLayer.关闭
                    ? "调试图已关闭" : "✅ 调试图层: " + debugLayer;
            }

            // 生成报告
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("生成报告", EditorStyles.boldLabel);
            var sceneRefs = GridMapSceneRefs.Find();
            var gen = sceneRefs != null ? sceneRefs.terrainGenerator : null;
            if (gen != null && gen.IsGenerated)
            {
                var report = gen.Report;
                EditorGUILayout.LabelField("种子: " + report.WorldSeed);
                EditorGUILayout.LabelField("尺寸: " + report.Width + "x" + report.Height);
                EditorGUILayout.LabelField("水域: " + report.WaterRatio.ToString("F1") + "% (" + report.WaterCells + " 格)");
                EditorGUILayout.LabelField("可建造: " + report.BuildableRatio.ToString("F1") + "% (" + report.BuildableCells + " 格)");
                EditorGUILayout.LabelField("阻挡: " + report.BlockedCells + " 格");
                EditorGUILayout.LabelField("河流: " + report.RiverCells + " 格");
                EditorGUILayout.LabelField("Chunk: " + report.ChunkCount + " 个 (" + report.ChunkSize + " 格/块)");
                EditorGUILayout.LabelField("资源节点: " + (gen.Resources?.Nodes.Count ?? 0));
                EditorGUILayout.LabelField("警告: " + report.Warnings.Count + " 错误: " + report.Errors.Count);
                if (report.HasWarnings)
                    foreach (var w in report.Warnings)
                        EditorGUILayout.HelpBox("⚠ " + w, MessageType.Warning);
                if (report.HasErrors)
                    foreach (var e in report.Errors)
                        EditorGUILayout.HelpBox("❌ " + e, MessageType.Error);
            }
            else
                EditorGUILayout.LabelField("请先生成地形");
        }

        private void ApplyPresetAndPreview()
        {
            EditorUtility.SetDirty(config.terrainConfig);
            AssetDatabase.SaveAssets();
            GenerateTerrainPreview();
        }

        private void GenerateTerrainPreview()
        {
            if (config?.terrainConfig == null) { statusMsg = "❌ 请先初始化"; return; }
            var refs = GridMapSceneRefs.Find();
            var gen = refs != null ? refs.terrainGenerator : null;
            var mesh = refs != null ? refs.terrainMesh : null;
            if (gen == null || mesh == null) { statusMsg = "❌ 未找到场景对象，请先初始化场景"; return; }

            // Use public setters instead of reflection
            gen.SetTerrainData(config.terrainConfig);
            gen.SetBiomeRegistry(config.biomeRegistry);
            mesh.SetBiomeRegistry(config.biomeRegistry);
            mesh.seaLevel = config.terrainConfig.seaLevel;
            mesh.heightScale = config.terrainConfig.heightScale;

            gen.Generate();
            mesh.GenerateMesh(gen.Grid, gen.Width, gen.Height, config.terrainConfig.seed);

            var camCtrl = Camera.main?.GetComponent<TopDownCameraController>();
            if (camCtrl != null)
            {
                int border = config.terrainConfig.effectiveBorderWidth;
                int coreW = config.terrainConfig.coreWidth;
                camCtrl.SetBounds(coreW, coreW, border);
                camCtrl.FocusOn(new Vector3(border + coreW / 2f, 0, border + coreW / 2f));
            }

            var rs = refs != null ? refs.resourceScatterer : null;
            if (rs != null)
            {
                int border = config.terrainConfig.effectiveBorderWidth;
                rs.startingAreaCenter = new Vector2Int(border + config.terrainConfig.coreWidth / 2, border + config.terrainConfig.coreHeight / 2);
                rs.startingAreaRadius = config.terrainConfig.startingAreaRadius;
                rs.SetSeed(config.terrainConfig.seed);
                rs.globalDensity = config.terrainConfig.resourceDensity;
                rs.Scatter();
            }
            statusMsg = $"✅ 地形已生成: {gen.Width}x{gen.Height} (核心{config.terrainConfig.coreWidth}+边界{config.terrainConfig.effectiveBorderWidth*2}), 河流 {gen.Rivers?.Count ?? 0}, 资源 {rs?.ResourceCount ?? 0}";
        }

        private void ClearTerrainPreview()
        {
            var refs = GridMapSceneRefs.Find();
            var mesh = refs != null ? refs.terrainMesh : null;
            var rs = refs != null ? refs.resourceScatterer : null;
            var bs = refs != null ? refs.buildingSystem : null;

            // 清理地形（chunk 子对象）
            if (mesh != null) mesh.Clear();

            // 清理资源 (使用公共方法，不再用反射)
            if (rs != null)
            {
                rs.Clear();
                rs.ResetResourceParent();
            }

            // 清理建筑 (使用公共方法，不再用反射)
            if (bs != null)
                bs.ClearAllBuildings();

            statusMsg = "🧹 地形预览已清理";
            Debug.Log("[GridMap] 地形预览已清理");
        }
    }
}
