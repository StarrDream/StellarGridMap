using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.UI
{
    /// <summary>
    /// Polished IMGUI panel with rounded background, styled buttons,
    /// tab switching, and all terrain/build controls.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private GridBuildingSystem buildingSystem;
        private TerrainEditor terrainEditor;
        private TerrainGenerator terrainGenerator;
        private TerrainMeshGenerator terrainMesh;
        private ResourceScatterer resourceScatterer;

        public enum UIMode { Build, Terrain }
        private UIMode currentMode = UIMode.Build;

        private bool showMenu = true;
        private bool placementActive;

        // Style resources
        private Texture2D bgTex, panelTex, btnTex, btnHoverTex, btnActiveTex, headerTex;
        private GUIStyle labelStyle, smallLabel, headerLabel, btnStyle, toolBtnStyle, centerLabel;
        private bool stylesReady;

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
            if (buildingSystem != null)
                buildingSystem.OnPlacementModeChanged += a => placementActive = a;
        }

        private void InitStyles()
        {
            if (stylesReady) return;

            bgTex = MakeTex(1, 1, new Color(0.07f, 0.08f, 0.10f, 0.88f));
            btnTex = MakeTex(1, 1, new Color(0.16f, 0.18f, 0.22f, 1f));
            btnHoverTex = MakeTex(1, 1, new Color(0.24f, 0.28f, 0.34f, 1f));
            btnActiveTex = MakeTex(1, 1, new Color(0.20f, 0.50f, 0.85f, 1f));
            headerTex = MakeTex(1, 1, new Color(0.14f, 0.16f, 0.20f, 1f));

            labelStyle = new GUIStyle(GUI.skin.label)
            { richText = true, fontSize = 13, normal = { textColor = new Color(0.88f, 0.90f, 0.94f) } };
            smallLabel = new GUIStyle(GUI.skin.label)
            { richText = true, fontSize = 10, normal = { textColor = new Color(0.70f, 0.74f, 0.80f) } };
            headerLabel = new GUIStyle(GUI.skin.label)
            { richText = true, fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.65f, 0.80f, 1.0f) } };
            centerLabel = new GUIStyle(GUI.skin.label)
            { richText = true, fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.85f, 0.90f, 0.95f) } };

            btnStyle = new GUIStyle(GUI.skin.button)
            { fontSize = 11, fontStyle = FontStyle.Normal, fixedHeight = 26, normal = { background = btnTex, textColor = Color.white }, hover = { background = btnHoverTex }, active = { background = btnActiveTex } };
            toolBtnStyle = new GUIStyle(btnStyle) { fixedHeight = 24, fontSize = 10 };

            stylesReady = true;
        }

        private Texture2D MakeTex(int w, int h, Color c)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void OnGUI()
        {
            InitStyles();

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Tab)
            { showMenu = !showMenu; Event.current.Use(); }

            if (showMenu)
            {
                DrawPanel();
                DrawTabBar();
                if (currentMode == UIMode.Build) DrawBuildContent();
                else DrawTerrainContent();
            }
            DrawStatusBar();
        }

        private void DrawPanel()
        {
            float pw = 235;
            float ph = Screen.height - 10;
            GUI.DrawTexture(new Rect(5, 5, pw, ph), bgTex);
        }

        private void DrawTabBar()
        {
            float ty = 10, th = 30, tw = 100, gap = 5;
            float tx = 15;
            DrawTabButton(tx, ty, tw, th, "Build", currentMode == UIMode.Build, () => SwitchMode(UIMode.Build));
            DrawTabButton(tx + tw + gap, ty, tw, th, "Terrain", currentMode == UIMode.Terrain, () => SwitchMode(UIMode.Terrain));
        }

        private void DrawTabButton(float x, float y, float w, float h, string label, bool active, System.Action onClick)
        {
            var style = new GUIStyle(btnStyle) { fixedHeight = (int)h, fontSize = 12, fontStyle = FontStyle.Bold };
            style.normal.background = active ? btnActiveTex : btnTex;
            var rect = new Rect(x, y, w, h);
            if (GUI.Button(rect, label, style)) onClick();
        }

        private void SwitchMode(UIMode mode)
        {
            currentMode = mode;
            if (mode == UIMode.Build) { terrainEditor?.SetActive(false); }
            else { buildingSystem?.CancelPlacement(); terrainEditor?.SetActive(true); }
        }

        // ─── Build ───

        private void DrawBuildContent()
        {
            float y = 50;
            float pw = 220;
            GUILayout.BeginArea(new Rect(15, y, pw, Screen.height - y - 10));

            GUILayout.Label("BUILD MENU", headerLabel);
            GUILayout.Space(6);

            if (buildingSystem?.AvailableBuildings == null) { GUILayout.EndArea(); return; }

            string cat = "";
            foreach (var b in buildingSystem.AvailableBuildings)
            {
                if (b.category.ToString() != cat)
                {
                    cat = b.category.ToString();
                    GUILayout.Space(3);
                    GUILayout.Label($"<color=#8ab4ff><b>{cat}</b></color>", smallLabel);
                }
                string label = $"{b.buildingName}  [{b.size.x}x{b.size.y}]";
                if (GUILayout.Button(label, btnStyle))
                    buildingSystem.StartPlacement(b);
            }

            GUILayout.Space(8);
            if (placementActive && GUILayout.Button("Cancel (Esc)", btnStyle))
                buildingSystem.CancelPlacement();

            GUILayout.Space(8);
            DrawGridToggle();
            GUILayout.Space(4);
            GUILayout.Label("Tab: Toggle  |  R: Rotate", smallLabel);

            GUILayout.EndArea();
        }

        // ─── Terrain ───

        private void DrawTerrainContent()
        {
            float y = 50;
            float pw = 220;
            GUILayout.BeginArea(new Rect(15, y, pw, Screen.height - y - 10));

            GUILayout.Label("TERRAIN EDITOR", headerLabel);
            GUILayout.Space(6);

            if (terrainEditor == null) { GUILayout.Label("Not assigned.", smallLabel); GUILayout.EndArea(); return; }

            GUILayout.Label("<color=#8ab4ff><b>Brush Tool</b></color>", smallLabel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Raise", ToolStyle(TerrainTool.Raise))) terrainEditor.SetTool(TerrainTool.Raise);
            if (GUILayout.Button("Lower", ToolStyle(TerrainTool.Lower))) terrainEditor.SetTool(TerrainTool.Lower);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flatten", ToolStyle(TerrainTool.Flatten))) terrainEditor.SetTool(TerrainTool.Flatten);
            if (GUILayout.Button("Smooth", ToolStyle(TerrainTool.Smooth))) terrainEditor.SetTool(TerrainTool.Smooth);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flood", ToolStyle(TerrainTool.Flood))) terrainEditor.SetTool(TerrainTool.Flood);
            if (GUILayout.Button("None", ToolStyle(TerrainTool.None))) terrainEditor.SetTool(TerrainTool.None);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label($"Brush Size: {terrainEditor.brushRadius:F0}", smallLabel);
            terrainEditor.brushRadius = GUILayout.HorizontalSlider(terrainEditor.brushRadius, 1, 12);
            GUILayout.Label($"Strength: {terrainEditor.brushStrength:F3}", smallLabel);
            terrainEditor.brushStrength = GUILayout.HorizontalSlider(terrainEditor.brushStrength, 0.002f, 0.05f);
            terrainEditor.continuousEdit = GUILayout.Toggle(terrainEditor.continuousEdit, "Continuous Edit");

            GUILayout.Space(4);
            DrawGridToggle();

            GUILayout.Space(10);
            GUILayout.Label("<color=#8ab4ff><b>Map Generation</b></color>", smallLabel);

            GUILayout.Label("Preset:", smallLabel);
            string[] pn = System.Enum.GetNames(typeof(TerrainPreset));
            int pi = (int)selectedPreset;
            int ni = GUILayout.SelectionGrid(pi, pn, 2, GUILayout.Height(48));
            if (ni != pi) selectedPreset = (TerrainPreset)ni;

            GUILayout.Space(2);
            GUILayout.Label("Size:", smallLabel);
            string[] sn = { "Small", "Medium", "Large", "Huge" };
            int si = (int)selectedMapSize;
            int nsi = GUILayout.SelectionGrid(si, sn, 4, GUILayout.Height(22));
            if (nsi != si) selectedMapSize = (MapSize)nsi;

            GUILayout.Space(2);
            GUILayout.Label("Seed:", smallLabel);
            GUILayout.BeginHorizontal();
            seedInput = GUILayout.TextField(seedInput, GUILayout.Width(130));
            if (GUILayout.Button("Rnd", GUILayout.Width(40), GUILayout.Height(22)))
                seedInput = Random.Range(1, 99999).ToString();
            GUILayout.EndHorizontal();

            showAdvanced = GUILayout.Toggle(showAdvanced, "Advanced");
            if (showAdvanced && terrainGenerator?.Data != null)
            {
                var td = terrainGenerator.Data;
                GUILayout.Label($"Rivers: {td.riverCount}", smallLabel);
                td.riverCount = (int)GUILayout.HorizontalSlider(td.riverCount, 0, 5);
                GUILayout.Label($"Start Area: {td.startingAreaRadius:F0}", smallLabel);
                td.startingAreaRadius = GUILayout.HorizontalSlider(td.startingAreaRadius, 3, 20);
                GUILayout.Label($"Resource Density: {td.resourceDensity:F2}", smallLabel);
                td.resourceDensity = GUILayout.HorizontalSlider(td.resourceDensity, 0f, 1f);
            }

            GUILayout.Space(6);
            if (GUILayout.Button("Generate New Map", btnStyle))
            {
                if (int.TryParse(seedInput, out int s))
                {
                    terrainGenerator.Regenerate(selectedPreset, selectedMapSize, s);
                    terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, s);
                    resourceScatterer?.SetSeed(s);
                    resourceScatterer?.Scatter();
                }
            }
            if (GUILayout.Button("Scatter Resources", btnStyle))
            {
                if (int.TryParse(seedInput, out int s)) resourceScatterer?.SetSeed(s);
                resourceScatterer?.Scatter();
            }

            GUILayout.Space(4);
            GUILayout.Label("Tab: Toggle Panel", smallLabel);
            GUILayout.EndArea();
        }

        // ─── Helpers ───

        private GUIStyle ToolStyle(TerrainTool tool)
        {
            var s = new GUIStyle(toolBtnStyle);
            if (terrainEditor != null && terrainEditor.CurrentTool == tool)
            { s.normal.background = btnActiveTex; s.fontStyle = FontStyle.Bold; }
            return s;
        }

        private void DrawGridToggle()
        {
            if (terrainMesh == null) return;
            bool g = GUILayout.Toggle(terrainMesh.showGrid, "Show Grid Lines", smallLabel);
            if (g != terrainMesh.showGrid) terrainMesh.ToggleGrid();
        }

        private void DrawStatusBar()
        {
            string hint = "";
            if (currentMode == UIMode.Build && placementActive)
                hint = "Left Click: Place  |  Right Click/Esc: Cancel  |  R: Rotate";
            else if (currentMode == UIMode.Terrain && terrainEditor != null && terrainEditor.IsActive)
                hint = $"Tool: {terrainEditor.CurrentTool}  |  Hold LMB to edit  |  Tab: Toggle Panel";

            if (!string.IsNullOrEmpty(hint))
            {
                float w = 450, h = 26;
                float x = Screen.width / 2f - w / 2f;
                float y = Screen.height - h - 5;
                GUI.DrawTexture(new Rect(x, y, w, h), bgTex);
                var r = new Rect(x, y, w, h);
                GUI.Label(r, $"<b>{hint}</b>", centerLabel);
            }
        }
    }
}
