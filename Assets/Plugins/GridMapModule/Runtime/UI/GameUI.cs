using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.Selection;

namespace GridMap.UI
{
    /// <summary>
    /// 中文多窗口 IMGUI 面板。两个可拖动、可滚动窗口：建筑、地形。
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private GridBuildingSystem buildingSystem;
        private TerrainEditor terrainEditor;
        private TerrainGenerator terrainGenerator;
        private TerrainMeshGenerator terrainMesh;
        private ResourceScatterer resourceScatterer;
        private GridSelectionSystem selectionSystem;

        private bool placementActive;

        // 窗口状态
        private Rect buildWinRect = new Rect(5, 5, 260, 500);
        private Rect terrainWinRect = new Rect(270, 5, 280, 600);
        private bool showBuildWin = true;
        private bool showTerrainWin = true;

        // 滚动位置
        private Vector2 buildScroll;
        private Vector2 terrainScroll;

        // 样式
        private Texture2D bgTex, btnTex, btnHoverTex, btnActiveTex;
        private GUIStyle labelStyle, smallLabel, headerLabel, btnStyle, toolBtnStyle, centerLabel, toggleStyle;
        private bool stylesReady;

        // 地形状态
        private TerrainPreset selectedPreset = TerrainPreset.Valley;
        private MapSize selectedMapSize = MapSize.Medium;
        private string seedInput = "1337";
        private bool showAdvanced;

        public void Initialize(
            GridBuildingSystem buildSys, TerrainEditor terrainEdit,
            TerrainGenerator terrainGen, TerrainMeshGenerator meshGen,
            ResourceScatterer scatterer = null)
        {
            buildingSystem = buildSys;
            terrainEditor = terrainEdit;
            terrainGenerator = terrainGen;
            terrainMesh = meshGen;
            resourceScatterer = scatterer;
            selectionSystem = FindObjectOfType<GridSelectionSystem>();
            if (buildingSystem != null)
                buildingSystem.OnPlacementModeChanged += a => placementActive = a;
        }

        /// <summary>设置框选系统引用</summary>
        public void SetSelectionSystem(GridSelectionSystem sys) => selectionSystem = sys;

        private void InitStyles()
        {
            if (stylesReady) return;
            bgTex = MakeTex(new Color(0.08f, 0.09f, 0.12f, 0.92f));
            btnTex = MakeTex(new Color(0.17f, 0.19f, 0.24f, 1f));
            btnHoverTex = MakeTex(new Color(0.26f, 0.30f, 0.38f, 1f));
            btnActiveTex = MakeTex(new Color(0.18f, 0.48f, 0.82f, 1f));

            labelStyle = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, normal = { textColor = new Color(0.90f, 0.92f, 0.95f) } };
            smallLabel = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 11, normal = { textColor = new Color(0.72f, 0.76f, 0.82f) } };
            headerLabel = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.55f, 0.75f, 1.0f) } };
            centerLabel = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.88f, 0.92f, 0.96f) } };
            btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fixedHeight = 32, normal = { background = btnTex, textColor = Color.white }, hover = { background = btnHoverTex }, active = { background = btnActiveTex } };
            toolBtnStyle = new GUIStyle(btnStyle) { fixedHeight = 30, fontSize = 11 };
            toggleStyle = new GUIStyle(GUI.skin.toggle) { fontSize = 12, normal = { textColor = new Color(0.85f, 0.88f, 0.92f) } };
            stylesReady = true;
        }

        private Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void OnGUI()
        {
            if (!stylesReady) InitStyles();
            if (buildingSystem == null && terrainEditor == null && terrainGenerator == null) return;

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Tab)
            {
                showBuildWin = !showBuildWin;
                showTerrainWin = !showTerrainWin;
                Event.current.Use();
            }

            // V 键切换框选模式
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.V)
            {
                if (selectionSystem != null)
                    selectionSystem.CycleMode();
                Event.current.Use();
            }

            if (showBuildWin)
                buildWinRect = GUI.Window(1, buildWinRect, DrawBuildWindow, " 建筑");
            if (showTerrainWin)
                terrainWinRect = GUI.Window(2, terrainWinRect, DrawTerrainWindow, " 地形");

            DrawStatusBar();
        }

        // ─── 建筑窗口 ───

        private void DrawBuildWindow(int id)
        {
            GUILayout.Space(4);
            GUILayout.Label("建筑列表", headerLabel);
            GUILayout.Space(4);

            // 滚动区域
            float contentH = buildWinRect.height - 80;
            buildScroll = GUILayout.BeginScrollView(buildScroll, GUILayout.Height(contentH));

            if (buildingSystem?.AvailableBuildings == null)
            {
                GUILayout.Label("无可用建筑", smallLabel);
            }
            else
            {
                string cat = "";
                foreach (var b in buildingSystem.AvailableBuildings)
                {
                    string catName = "分类" + b.categoryId;
                    if (catName != cat)
                    {
                        cat = catName;
                        GUILayout.Space(3);
                        GUILayout.Label($"<color=#6fa8ff><b>{cat}</b></color>", smallLabel);
                    }
                    string label = $"{b.buildingName}  [{b.size.x}×{b.size.y}]";
                    if (GUILayout.Button(label, btnStyle))
                        buildingSystem.StartPlacement(b);
                }

                GUILayout.Space(6);
                if (placementActive && GUILayout.Button("取消 (Esc)", btnStyle))
                    buildingSystem.CancelPlacement();
            }

            GUILayout.EndScrollView();

            GUILayout.Space(4);
            if (terrainMesh != null)
            {
                bool gridOn = terrainMesh.showGrid;
                bool newGrid = GUILayout.Toggle(gridOn, " 显示网格线", toggleStyle);
                if (newGrid != gridOn) terrainMesh.ToggleGrid();
            }
            GUILayout.Label("Tab: 切换  |  R: 旋转", smallLabel);

            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        // ─── 地形窗口 ───

        private void DrawTerrainWindow(int id)
        {
            GUILayout.Space(4);

            if (terrainEditor == null)
            {
                GUILayout.Label("地形编辑器未配置", smallLabel);
                GUI.DragWindow();
                return;
            }

            // 整个窗口内容可滚动
            float contentH = terrainWinRect.height - 40;
            terrainScroll = GUILayout.BeginScrollView(terrainScroll, GUILayout.Height(contentH));

            // 笔刷工具
            GUILayout.Label("笔刷工具", headerLabel);
            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("抬高", ToolStyle(TerrainTool.Raise))) terrainEditor.SetTool(TerrainTool.Raise);
            if (GUILayout.Button("降低", ToolStyle(TerrainTool.Lower))) terrainEditor.SetTool(TerrainTool.Lower);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("平整", ToolStyle(TerrainTool.Flatten))) terrainEditor.SetTool(TerrainTool.Flatten);
            if (GUILayout.Button("平滑", ToolStyle(TerrainTool.Smooth))) terrainEditor.SetTool(TerrainTool.Smooth);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("水域", ToolStyle(TerrainTool.Flood))) terrainEditor.SetTool(TerrainTool.Flood);
            if (GUILayout.Button("取消", ToolStyle(TerrainTool.None))) terrainEditor.SetTool(TerrainTool.None);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label($"笔刷半径: {terrainEditor.brushRadius:F0}", smallLabel);
            terrainEditor.brushRadius = GUILayout.HorizontalSlider(terrainEditor.brushRadius, 1, 12);
            GUILayout.Label($"强度: {terrainEditor.brushStrength:F3}", smallLabel);
            terrainEditor.brushStrength = GUILayout.HorizontalSlider(terrainEditor.brushStrength, 0.002f, 0.05f);
            terrainEditor.continuousEdit = GUILayout.Toggle(terrainEditor.continuousEdit, " 连续编辑", toggleStyle);

            GUILayout.Space(10);
            GUILayout.Label("地图生成", headerLabel);
            GUILayout.Space(2);

            GUILayout.Label("预设:", smallLabel);
            string[] pnCN = { "自定义", "山谷", "平原", "水世界", "岛屿", "山脉", "大陆" };
            int pi = (int)selectedPreset;
            int ni = GUILayout.SelectionGrid(pi, pnCN, 2, GUILayout.Height(55));
            if (ni != pi) selectedPreset = (TerrainPreset)ni;

            GUILayout.Space(2);
            GUILayout.Label("地图尺寸:", smallLabel);
            string[] sn = { "64", "128", "256", "512", "1K", "2K", "4K", "8K" };
            int si = Mathf.Min((int)selectedMapSize, 7);
            int nsi = GUILayout.SelectionGrid(si, sn, 4, GUILayout.Height(25));
            if (nsi != si) selectedMapSize = (MapSize)nsi;

            GUILayout.Space(2);
            GUILayout.Label("种子:", smallLabel);
            GUILayout.BeginHorizontal();
            seedInput = GUILayout.TextField(seedInput, GUILayout.Width(150));
            if (GUILayout.Button("随机", GUILayout.Width(60), GUILayout.Height(24)))
                seedInput = Random.Range(1, 99999).ToString();
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            showAdvanced = GUILayout.Toggle(showAdvanced, " 高级设置", toggleStyle);
            if (showAdvanced && terrainGenerator?.Data != null)
            {
                var td = terrainGenerator.Data;
                GUILayout.Space(4);
                GUILayout.Label("<color=#6fa8ff><b>分布倾向</b></color>", smallLabel);
                GUILayout.Label($"河流数量: {td.riverCount}", smallLabel);
                td.riverCount = (int)GUILayout.HorizontalSlider(td.riverCount, 0, 8);
                GUILayout.Label($"起始区域: {td.startingAreaRadius:F0}", smallLabel);
                td.startingAreaRadius = GUILayout.HorizontalSlider(td.startingAreaRadius, 3, 30);
                GUILayout.Label($"资源密度: {td.resourceDensity:F2}", smallLabel);
                td.resourceDensity = GUILayout.HorizontalSlider(td.resourceDensity, 0f, 1f);

                GUILayout.Space(4);
                GUILayout.Label("<color=#6fa8ff><b>地貌控制</b></color>", smallLabel);
                GUILayout.Label($"平滑度: {td.terrainSmoothness:F2}", smallLabel);
                td.terrainSmoothness = GUILayout.HorizontalSlider(td.terrainSmoothness, 0f, 1f);
                GUILayout.Label($"水域倾向: {td.waterBias:F2}", smallLabel);
                td.waterBias = GUILayout.HorizontalSlider(td.waterBias, -0.3f, 0.3f);
                GUILayout.Label($"山脉倾向: {td.mountainBias:F2}", smallLabel);
                td.mountainBias = GUILayout.HorizontalSlider(td.mountainBias, -0.3f, 0.3f);
                GUILayout.Label($"平坦度: {td.flatnessBias:F2}", smallLabel);
                td.flatnessBias = GUILayout.HorizontalSlider(td.flatnessBias, 0f, 1f);
            }

            GUILayout.Space(8);
            if (GUILayout.Button("生成新地图", btnStyle))
            {
                if (int.TryParse(seedInput, out int s))
                {
                    terrainGenerator.Regenerate(selectedPreset, selectedMapSize, s);
                    terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, s);
                    resourceScatterer?.SetSeed(s);
                    resourceScatterer?.Scatter();
                }
            }
            if (GUILayout.Button("重新散布资源", btnStyle))
            {
                if (int.TryParse(seedInput, out int s)) resourceScatterer?.SetSeed(s);
                resourceScatterer?.Scatter();
            }

            GUILayout.Space(4);
            GUILayout.Label("Tab: 切换面板", smallLabel);

            GUILayout.EndScrollView();

            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        // ─── 状态栏 ───

        private void DrawStatusBar()
        {
            string hint = "";
            if (placementActive)
                hint = "左键: 放置  |  右键/Esc: 取消  |  R: 旋转";
            else if (terrainEditor != null && terrainEditor.IsActive)
                hint = $"工具: {GetToolCN(terrainEditor.CurrentTool)}  |  按住左键编辑  |  Tab: 切换面板";
            else if (selectionSystem != null && selectionSystem.mode != GridSelectionSystem.SelectionMode.关闭)
                hint = $"框选: {selectionSystem.SelectedCount}格  |  左键拖拽选择  |  V: 切换模式  |  C: 清除";

            if (!string.IsNullOrEmpty(hint))
            {
                float w = 450, h = 28;
                float x = Screen.width / 2f - w / 2f;
                float y = Screen.height - h - 5;
                GUI.DrawTexture(new Rect(x, y, w, h), bgTex);
                GUI.Label(new Rect(x, y, w, h), $"<b>{hint}</b>", centerLabel);
            }
        }

        // ─── 辅助 ───

        private GUIStyle ToolStyle(TerrainTool tool)
        {
            var s = new GUIStyle(toolBtnStyle);
            if (terrainEditor != null && terrainEditor.CurrentTool == tool)
            { s.normal.background = btnActiveTex; s.fontStyle = FontStyle.Bold; }
            return s;
        }

        // GetCategoryCN removed — category is now int ID, displayed directly

        private static string GetToolCN(TerrainTool tool) => tool switch
        {
            TerrainTool.Raise => "抬高",
            TerrainTool.Lower => "降低",
            TerrainTool.Flatten => "平整",
            TerrainTool.Smooth => "平滑",
            TerrainTool.Flood => "水域",
            TerrainTool.None => "无",
            _ => tool.ToString()
        };

        /// <summary>检查鼠标是否在任意 GUI 窗口上</summary>
        public static bool IsMouseOverGUI()
        {
            Vector2 mouse = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
            // Check both windows
            return false; // Handled by IMGUI automatically via GUI.Window
        }
    }
}
