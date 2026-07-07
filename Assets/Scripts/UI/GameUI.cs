using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.UI
{
    /// <summary>
    /// Combined IMGUI panel for Build Menu and Terrain Editor with mode switching.
    /// Supports map size, rivers, starting area, and resource controls.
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
        private Texture2D panelBg;
        private Texture2D activeBtnBg;

        private TerrainPreset selectedPreset = TerrainPreset.Valley;
        private MapSize selectedMapSize = MapSize.Medium;
        private string seedInput = "1337";
        private bool showAdvanced = false;

        public void Initialize(
            GridBuildingSystem buildSys,
            TerrainEditor terrainEdit,
            TerrainGenerator terrainGen,
            TerrainMeshGenerator terrainMeshGen,
            ResourceScatterer scatterer = null)
        {
            buildingSystem = buildSys;
            terrainEditor = terrainEdit;
            terrainGenerator = terrainGen;
            terrainMesh = terrainMeshGen;
            resourceScatterer = scatterer;

            if (buildingSystem != null)
                buildingSystem.OnPlacementModeChanged += active => placementActive = active;
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Tab)
            {
                showMenu = !showMenu;
                Event.current.Use();
            }

            if (showMenu)
            {
                DrawModeBar();
                if (currentMode == UIMode.Build)
                    DrawBuildMenu();
                else
                    DrawTerrainEditor();
            }

            DrawStatusBar();
        }

        private void DrawModeBar()
        {
            EnsureTextures();
            GUI.DrawTexture(new Rect(5, 5, 210, 30), panelBg);

            GUILayout.BeginArea(new Rect(10, 7, 200, 26));
            GUILayout.BeginHorizontal();

            var buildStyle = new GUIStyle(GUI.skin.button);
            if (currentMode == UIMode.Build) { buildStyle.normal.background = activeBtnBg; buildStyle.fontStyle = FontStyle.Bold; }
            var terrainStyle = new GUIStyle(GUI.skin.button);
            if (currentMode == UIMode.Terrain) { terrainStyle.normal.background = activeBtnBg; terrainStyle.fontStyle = FontStyle.Bold; }

            if (GUILayout.Button("Build", buildStyle, GUILayout.Height(22)))
                SwitchMode(UIMode.Build);
            if (GUILayout.Button("Terrain", terrainStyle, GUILayout.Height(22)))
                SwitchMode(UIMode.Terrain);

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void SwitchMode(UIMode mode)
        {
            currentMode = mode;
            if (mode == UIMode.Build)
            {
                if (terrainEditor != null) terrainEditor.SetActive(false);
            }
            else
            {
                if (buildingSystem != null) buildingSystem.CancelPlacement();
                if (terrainEditor != null) terrainEditor.SetActive(true);
            }
        }

        // ─── Build Menu ───

        private void DrawBuildMenu()
        {
            EnsureTextures();
            GUI.DrawTexture(new Rect(5, 40, 210, 380), panelBg);

            GUILayout.BeginArea(new Rect(10, 45, 200, 370));
            GUILayout.Label("<b>Build Menu</b>", LabelStyle(14));

            if (buildingSystem == null || buildingSystem.AvailableBuildings == null)
            {
                GUILayout.Label("No buildings available.");
                GUILayout.EndArea();
                return;
            }

            string currentCategory = "";
            foreach (var b in buildingSystem.AvailableBuildings)
            {
                string cat = b.category.ToString();
                if (cat != currentCategory)
                {
                    currentCategory = cat;
                    GUILayout.Space(4);
                    GUILayout.Label($"<b>{cat}</b>", LabelStyle(11));
                }

                string label = $"{b.buildingName}  [{b.size.x}x{b.size.y}]";
                if (GUILayout.Button(label, GUILayout.Height(26)))
                    buildingSystem.StartPlacement(b);
            }

            GUILayout.Space(6);
            if (placementActive)
            {
                if (GUILayout.Button("Cancel (Esc)", GUILayout.Height(26)))
                    buildingSystem.CancelPlacement();
            }

            GUILayout.Space(4);
            // Grid toggle in build mode too
            if (terrainMesh != null)
            {
                bool newGrid = GUILayout.Toggle(terrainMesh.showGrid, "Show Grid Lines");
                if (newGrid != terrainMesh.showGrid)
                    terrainMesh.ToggleGrid();
            }
            GUILayout.Label("Tab: Toggle Panel", LabelStyle(9));
            GUILayout.EndArea();
        }

        // ─── Terrain Editor ───

        private void DrawTerrainEditor()
        {
            EnsureTextures();
            float panelY = 40;
            float panelH = Screen.height - panelY - 10;
            GUI.DrawTexture(new Rect(5, panelY, 210, panelH), panelBg);

            GUILayout.BeginArea(new Rect(10, panelY + 5, 200, panelH - 10));

            // ─── Brush Tools ───
            GUILayout.Label("<b>Terrain Editor</b>", LabelStyle(14));
            GUILayout.Space(2);

            if (terrainEditor == null)
            {
                GUILayout.Label("TerrainEditor not assigned.");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("<b>Brush Tool</b>", LabelStyle(11));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Raise", ToolBtnStyle(TerrainTool.Raise), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.Raise);
            if (GUILayout.Button("Lower", ToolBtnStyle(TerrainTool.Lower), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.Lower);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flatten", ToolBtnStyle(TerrainTool.Flatten), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.Flatten);
            if (GUILayout.Button("Smooth", ToolBtnStyle(TerrainTool.Smooth), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.Smooth);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flood", ToolBtnStyle(TerrainTool.Flood), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.Flood);
            if (GUILayout.Button("None", ToolBtnStyle(TerrainTool.None), GUILayout.Height(22)))
                terrainEditor.SetTool(TerrainTool.None);
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label($"Brush: {terrainEditor.brushRadius:F0}", LabelStyle(10));
            terrainEditor.brushRadius = GUILayout.HorizontalSlider(terrainEditor.brushRadius, 1f, 12f);
            GUILayout.Label($"Strength: {terrainEditor.brushStrength:F3}", LabelStyle(10));
            terrainEditor.brushStrength = GUILayout.HorizontalSlider(terrainEditor.brushStrength, 0.002f, 0.05f);
            terrainEditor.continuousEdit = GUILayout.Toggle(terrainEditor.continuousEdit, "Continuous Edit");

            GUILayout.Space(4);
            // Grid overlay toggle — available in both modes
            if (terrainMesh != null)
            {
                bool newGrid = GUILayout.Toggle(terrainMesh.showGrid, "Show Grid Lines");
                if (newGrid != terrainMesh.showGrid)
                    terrainMesh.ToggleGrid();
            }

            GUILayout.Space(8);

            // ─── Map Generation ───
            GUILayout.Label("<b>Map Generation</b>", LabelStyle(11));

            GUILayout.Label("Preset:", LabelStyle(10));
            string[] presetNames = System.Enum.GetNames(typeof(TerrainPreset));
            int presetIdx = (int)selectedPreset;
            int newPresetIdx = GUILayout.SelectionGrid(presetIdx, presetNames, 2, GUILayout.Height(45));
            if (newPresetIdx != presetIdx)
                selectedPreset = (TerrainPreset)newPresetIdx;

            GUILayout.Space(3);
            GUILayout.Label("Map Size:", LabelStyle(10));
            string[] sizeNames = { "Small", "Medium", "Large", "Huge" };
            int sizeIdx = (int)selectedMapSize;
            int newSizeIdx = GUILayout.SelectionGrid(sizeIdx, sizeNames, 4, GUILayout.Height(22));
            if (newSizeIdx != sizeIdx)
                selectedMapSize = (MapSize)newSizeIdx;

            GUILayout.Space(3);
            GUILayout.Label("Seed:", LabelStyle(10));
            GUILayout.BeginHorizontal();
            seedInput = GUILayout.TextField(seedInput, GUILayout.Width(120));
            if (GUILayout.Button("R", GUILayout.Width(20), GUILayout.Height(20)))
                seedInput = Random.Range(1, 99999).ToString();
            GUILayout.EndHorizontal();

            // Advanced settings
            showAdvanced = GUILayout.Toggle(showAdvanced, "Advanced Settings");
            if (showAdvanced && terrainGenerator?.Data != null)
            {
                var td = terrainGenerator.Data;
                GUILayout.Label($"Rivers: {td.riverCount}", LabelStyle(10));
                td.riverCount = (int)GUILayout.HorizontalSlider(td.riverCount, 0, 5);
                GUILayout.Label($"Start Area: {td.startingAreaRadius:F0}", LabelStyle(10));
                td.startingAreaRadius = GUILayout.HorizontalSlider(td.startingAreaRadius, 3, 20);
                GUILayout.Label($"Resource Density: {td.resourceDensity:F2}", LabelStyle(10));
                td.resourceDensity = GUILayout.HorizontalSlider(td.resourceDensity, 0f, 1f);
            }

            GUILayout.Space(4);
            if (GUILayout.Button("Generate New Map", GUILayout.Height(28)))
            {
                if (int.TryParse(seedInput, out int s))
                {
                    terrainGenerator.Regenerate(selectedPreset, selectedMapSize, s);
                    terrainMesh.RebuildMesh();
                    if (resourceScatterer != null)
                    {
                        resourceScatterer.SetSeed(s);
                        resourceScatterer.Scatter();
                    }
                    Debug.Log($"[GameUI] Generated: preset={selectedPreset}, size={selectedMapSize}, seed={s}");
                }
            }

            GUILayout.Space(4);
            if (GUILayout.Button("Scatter Resources", GUILayout.Height(24)))
            {
                if (resourceScatterer != null)
                {
                    if (int.TryParse(seedInput, out int s))
                        resourceScatterer.SetSeed(s);
                    resourceScatterer.Scatter();
                }
            }

            GUILayout.Space(4);
            GUILayout.Label("Tab: Toggle Panel", LabelStyle(9));
            GUILayout.EndArea();
        }

        // ─── Status Bar ───

        private void DrawStatusBar()
        {
            EnsureTextures();
            string hint = "";

            if (currentMode == UIMode.Build && placementActive)
            {
                hint = "Left Click: Place  |  Right Click/Esc: Cancel  |  R: Rotate";
            }
            else if (currentMode == UIMode.Terrain && terrainEditor != null && terrainEditor.IsActive)
            {
                string tool = terrainEditor.CurrentTool.ToString();
                hint = $"Tool: {tool}  |  Hold LMB to edit  |  Tab: Toggle Panel";
            }

            if (!string.IsNullOrEmpty(hint))
            {
                Rect r = new Rect(Screen.width / 2 - 220, Screen.height - 30, 440, 25);
                GUI.DrawTexture(r, panelBg);
                GUI.Label(r, $"<b>{hint}</b>", CenteredLabel(12));
            }
        }

        // ─── Styles & Textures ───

        private GUIStyle ToolBtnStyle(TerrainTool tool)
        {
            var s = new GUIStyle(GUI.skin.button);
            if (terrainEditor != null && terrainEditor.CurrentTool == tool)
            {
                s.normal.background = activeBtnBg;
                s.fontStyle = FontStyle.Bold;
            }
            return s;
        }

        private GUIStyle LabelStyle(int fontSize)
        {
            return new GUIStyle(GUI.skin.label) { richText = true, fontSize = fontSize };
        }

        private GUIStyle CenteredLabel(int fontSize)
        {
            return new GUIStyle(GUI.skin.label) { richText = true, fontSize = fontSize, alignment = TextAnchor.MiddleCenter };
        }

        private void EnsureTextures()
        {
            if (panelBg == null)
            {
                panelBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                panelBg.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.12f, 0.85f));
                panelBg.Apply();
            }
            if (activeBtnBg == null)
            {
                activeBtnBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                activeBtnBg.SetPixel(0, 0, new Color(0.20f, 0.45f, 0.80f, 1f));
                activeBtnBg.Apply();
            }
        }
    }
}
