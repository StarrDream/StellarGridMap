using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using GridMap.Terrain;
using GridMap.Building;

namespace GridMap.UI
{
    /// <summary>
    /// UGUI-based interface with Build/Terrain tabs, building list,
    /// terrain tools, sliders, and preset selector.
    /// Replaces the old IMGUI GameUI.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class UGUIManager : MonoBehaviour
    {
        private GridBuildingSystem buildingSystem;
        private TerrainEditor terrainEditor;
        private TerrainGenerator terrainGenerator;
        private TerrainMeshGenerator terrainMesh;
        private ResourceScatterer resourceScatterer;

        private Canvas canvas;
        private GameObject buildPanel;
        private GameObject terrainPanel;
        private Text statusText;
        private bool placementActive;

        // Colors for UI theme
        private static readonly Color PanelBg = new Color(0.10f, 0.11f, 0.14f, 0.92f);
        private static readonly Color TabActive = new Color(0.18f, 0.45f, 0.80f, 1f);
        private static readonly Color TabInactive = new Color(0.15f, 0.16f, 0.20f, 1f);
        private static readonly Color BtnNormal = new Color(0.18f, 0.19f, 0.23f, 1f);
        private static readonly Color BtnHover = new Color(0.25f, 0.27f, 0.33f, 1f);
        private static readonly Color TextColor = new Color(0.85f, 0.87f, 0.90f, 1f);
        private static readonly Color HeaderColor = new Color(0.70f, 0.80f, 1.0f, 1f);

        private TerrainPreset selectedPreset = TerrainPreset.Valley;
        private MapSize selectedMapSize = MapSize.Medium;
        private string seedInput = "1337";

        public void Initialize(
            GridBuildingSystem buildSys, TerrainEditor terrainEdit,
            TerrainGenerator terrainGen, TerrainMeshGenerator meshGen,
            ResourceScatterer scatterer)
        {
            buildingSystem = buildSys;
            terrainEditor = terrainEdit;
            terrainGenerator = terrainGen;
            terrainMesh = meshGen;
            resourceScatterer = scatterer;

            if (buildingSystem != null)
                buildingSystem.OnPlacementModeChanged += active =>
                {
                    placementActive = active;
                    UpdateStatusBar();
                };

            ShowBuildPanel();
            UpdateStatusBar();
        }

        void Awake()
        {
            BuildUI();
        }

        // ─── UI Construction ───

        private void BuildUI()
        {
            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            // Ensure EventSystem
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // Left panel container
            var leftPanel = CreatePanel("LeftPanel", transform);
            var leftRT = leftPanel.GetComponent<RectTransform>();
            leftRT.anchorMin = new Vector2(0, 0);
            leftRT.anchorMax = new Vector2(0, 1);
            leftRT.pivot = new Vector2(0, 0.5f);
            leftRT.offsetMin = new Vector2(10, 10);
            leftRT.offsetMax = new Vector2(260, -10);
            leftRT.sizeDelta = new Vector2(250, 0);

            // Tab bar
            var tabBar = CreatePanel("TabBar", leftPanel.transform);
            var tabRT = tabBar.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0, 1);
            tabRT.anchorMax = new Vector2(1, 1);
            tabRT.pivot = new Vector2(0.5f, 1);
            tabRT.offsetMin = new Vector2(0, -40);
            tabRT.offsetMax = Vector2.zero;

            var tabLayout = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 2;
            tabLayout.padding = new RectOffset(2, 2, 2, 2);
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            var buildTab = CreateTabButton("BuildTab", "Build", tabBar.transform, true);
            buildTab.onClick.AddListener(ShowBuildPanel);
            var terrainTab = CreateTabButton("TerrainTab", "Terrain", tabBar.transform, false);
            terrainTab.onClick.AddListener(ShowTerrainPanel);

            // Build panel content
            buildPanel = CreatePanel("BuildPanel", leftPanel.transform);
            var bpRT = buildPanel.GetComponent<RectTransform>();
            bpRT.anchorMin = Vector2.zero;
            bpRT.anchorMax = Vector2.one;
            bpRT.offsetMin = new Vector2(0, 0);
            bpRT.offsetMax = new Vector2(0, -42);
            bpRT.gameObject.SetActive(false);
            BuildBuildPanelContent(buildPanel.transform);

            // Terrain panel content
            terrainPanel = CreatePanel("TerrainPanel", leftPanel.transform);
            var tpRT = terrainPanel.GetComponent<RectTransform>();
            tpRT.anchorMin = Vector2.zero;
            tpRT.anchorMax = Vector2.one;
            tpRT.offsetMin = new Vector2(0, 0);
            tpRT.offsetMax = new Vector2(0, -42);
            tpRT.gameObject.SetActive(false);
            BuildTerrainPanelContent(terrainPanel.transform);

            // Status bar
            var statusBar = CreatePanel("StatusBar", transform);
            var sbRT = statusBar.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0);
            sbRT.anchorMax = new Vector2(0.5f, 0);
            sbRT.pivot = new Vector2(0.5f, 0);
            sbRT.sizeDelta = new Vector2(500, 30);
            sbRT.anchoredPosition = new Vector2(0, 5);

            statusText = CreateText("StatusText", statusBar.transform, "", 14, TextAnchor.MiddleCenter);
            var stRT = statusText.GetComponent<RectTransform>();
            stRT.anchorMin = Vector2.zero;
            stRT.anchorMax = Vector2.one;
            stRT.offsetMin = Vector2.zero;
            stRT.offsetMax = Vector2.zero;
        }

        private void ShowBuildPanel()
        {
            buildPanel.SetActive(true);
            terrainPanel.SetActive(false);
            if (terrainEditor != null) terrainEditor.SetActive(false);
            UpdateTabColors();
            UpdateStatusBar();
        }

        private void ShowTerrainPanel()
        {
            buildPanel.SetActive(false);
            terrainPanel.SetActive(true);
            if (buildingSystem != null) buildingSystem.CancelPlacement();
            if (terrainEditor != null) terrainEditor.SetActive(true);
            UpdateTabColors();
            UpdateStatusBar();
        }

        private void UpdateTabColors()
        {
            transform.Find("LeftPanel/TabBar/BuildTab").GetComponent<Image>().color =
                buildPanel.activeSelf ? TabActive : TabInactive;
            transform.Find("LeftPanel/TabBar/TerrainTab").GetComponent<Image>().color =
                terrainPanel.activeSelf ? TabActive : TabInactive;
        }

        // ─── Build Panel ───

        private void BuildBuildPanelContent(Transform parent)
        {
            var scroll = CreateScrollView("BuildingScroll", parent);
            var content = scroll.GetComponent<ScrollRect>().content;

            // Header
            CreateLabel("BuildHeader", content, "BUILD MENU", 16, HeaderColor, 30);

            // Grid toggle
            var gridToggle = CreateToggle("GridToggle", content, "Show Grid Lines", 28);
            gridToggle.isOn = terrainMesh != null && terrainMesh.showGrid;
            gridToggle.onValueChanged.AddListener(val =>
            {
                if (terrainMesh != null) terrainMesh.ToggleGrid();
            });

            // Building buttons populated at runtime
            if (buildingSystem != null && buildingSystem.AvailableBuildings != null)
            {
                string currentCat = "";
                foreach (var b in buildingSystem.AvailableBuildings)
                {
                    string cat = b.category.ToString();
                    if (cat != currentCat)
                    {
                        currentCat = cat;
                        CreateLabel($"Cat_{cat}", content, cat, 12, HeaderColor, 20);
                    }
                    var btn = CreateButton($"Btn_{b.buildingName}", content,
                        $"{b.buildingName}  [{b.size.x}x{b.size.y}]", 28);
                    btn.onClick.AddListener(() => buildingSystem.StartPlacement(b));
                }
            }

            CreateLabel("HintBuild", content, "Tab: Toggle Panel | R: Rotate", 10, TextColor, 20);
        }

        // ─── Terrain Panel ───

        private void BuildTerrainPanelContent(Transform parent)
        {
            var scroll = CreateScrollView("TerrainScroll", parent);
            var content = scroll.GetComponent<ScrollRect>().content;

            CreateLabel("TerrainHeader", content, "TERRAIN EDITOR", 16, HeaderColor, 30);

            // Brush tools
            CreateLabel("ToolLabel", content, "Brush Tool", 12, HeaderColor, 20);
            var toolGrid = CreatePanel("ToolGrid", content);
            var tgLayout = toolGrid.AddComponent<VerticalLayoutGroup>();
            tgLayout.spacing = 2;

            string[] toolNames = { "Raise", "Lower", "Flatten", "Smooth", "Flood", "None" };
            TerrainTool[] tools = {
                TerrainTool.Raise, TerrainTool.Lower, TerrainTool.Flatten,
                TerrainTool.Smooth, TerrainTool.Flood, TerrainTool.None
            };

            for (int i = 0; i < toolNames.Length; i += 2)
            {
                var row = CreatePanel($"ToolRow_{i}", toolGrid.transform);
                var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 2;
                rowLayout.childForceExpandWidth = true;
                rowLayout.childControlHeight = true;
                var rt = row.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0, 24);

                var btn1 = CreateButton($"Tool_{toolNames[i]}", row.transform, toolNames[i], 24);
                int idx1 = i;
                btn1.onClick.AddListener(() => terrainEditor?.SetTool(tools[idx1]));

                if (i + 1 < toolNames.Length)
                {
                    var btn2 = CreateButton($"Tool_{toolNames[i + 1]}", row.transform, toolNames[i + 1], 24);
                    int idx2 = i + 1;
                    btn2.onClick.AddListener(() => terrainEditor?.SetTool(tools[idx2]));
                }
            }

            // Brush radius slider
            CreateLabel("RadiusLabel", content, "Brush Size: 5", 11, TextColor, 20);
            var radiusSlider = CreateSlider("RadiusSlider", content, 1, 12, 5);
            var radiusLabel = content.Find("RadiusLabel").GetComponent<Text>();
            radiusSlider.onValueChanged.AddListener(v =>
            {
                if (terrainEditor != null) terrainEditor.brushRadius = v;
                radiusLabel.text = $"Brush Size: {v:F0}";
            });

            // Brush strength slider
            CreateLabel("StrengthLabel", content, "Strength: 0.020", 11, TextColor, 20);
            var strengthSlider = CreateSlider("StrengthSlider", content, 2, 50, 20);
            var strengthLabel = content.Find("StrengthLabel").GetComponent<Text>();
            strengthSlider.onValueChanged.AddListener(v =>
            {
                float actual = v / 1000f;
                if (terrainEditor != null) terrainEditor.brushStrength = actual;
                strengthLabel.text = $"Strength: {actual:F3}";
            });

            // Continuous toggle
            var contToggle = CreateToggle("ContToggle", content, "Continuous Edit", 24);
            contToggle.isOn = true;
            contToggle.onValueChanged.AddListener(v =>
            {
                if (terrainEditor != null) terrainEditor.continuousEdit = v;
            });

            // Grid toggle (terrain panel too)
            var gridToggle2 = CreateToggle("GridToggle2", content, "Show Grid Lines", 24);
            gridToggle2.isOn = terrainMesh != null && terrainMesh.showGrid;
            gridToggle2.onValueChanged.AddListener(val =>
            {
                if (terrainMesh != null) terrainMesh.ToggleGrid();
            });

            // Map generation
            CreateLabel("GenHeader", content, "MAP GENERATION", 14, HeaderColor, 24);
            CreateLabel("PresetLabel", content, "Preset:", 11, TextColor, 18);

            string[] presetNames = System.Enum.GetNames(typeof(TerrainPreset));
            for (int i = 0; i < presetNames.Length; i += 3)
            {
                var row = CreatePanel($"PresetRow_{i}", content);
                var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 2;
                rowLayout.childForceExpandWidth = true;
                rowLayout.childControlHeight = true;
                var rt = row.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0, 22);

                for (int j = 0; j < 3 && i + j < presetNames.Length; j++)
                {
                    int idx = i + j;
                    var btn = CreateButton($"Preset_{presetNames[idx]}", row.transform, presetNames[idx], 22);
                    btn.onClick.AddListener(() => selectedPreset = (TerrainPreset)idx);
                }
            }

            // Map size
            CreateLabel("SizeLabel", content, "Map Size:", 11, TextColor, 18);
            string[] sizeNames = { "Small", "Medium", "Large", "Huge" };
            var sizeRow = CreatePanel("SizeRow", content);
            var sizeLayout = sizeRow.AddComponent<HorizontalLayoutGroup>();
            sizeLayout.spacing = 2;
            sizeLayout.childForceExpandWidth = true;
            sizeLayout.childControlHeight = true;
            var sizeRT = sizeRow.GetComponent<RectTransform>();
            sizeRT.sizeDelta = new Vector2(0, 22);
            for (int i = 0; i < sizeNames.Length; i++)
            {
                int idx = i;
                var btn = CreateButton($"Size_{sizeNames[i]}", sizeRow.transform, sizeNames[i], 22);
                btn.onClick.AddListener(() => selectedMapSize = (MapSize)idx);
            }

            // Seed input
            CreateLabel("SeedLabel", content, "Seed:", 11, TextColor, 18);
            var seedRow = CreatePanel("SeedRow", content);
            var seedLayout = seedRow.AddComponent<HorizontalLayoutGroup>();
            seedLayout.spacing = 2;
            seedLayout.childForceExpandWidth = false;
            seedLayout.childControlHeight = true;
            var seedRT = seedRow.GetComponent<RectTransform>();
            seedRT.sizeDelta = new Vector2(0, 24);

            var seedInputField = CreateInputField("SeedInput", seedRow.transform, "1337", 140, 24);
            var randBtn = CreateButton("RandBtn", seedRow.transform, "R", 24);
            randBtn.onClick.AddListener(() =>
            {
                seedInput = Random.Range(1, 99999).ToString();
                seedInputField.text = seedInput;
            });

            // Generate button
            var genBtn = CreateButton("GenBtn", content, "Generate New Map", 32);
            genBtn.onClick.AddListener(() =>
            {
                seedInput = seedInputField.text;
                if (int.TryParse(seedInput, out int s))
                {
                    terrainGenerator.Regenerate(selectedPreset, selectedMapSize, s);
                    terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, s);
                    if (resourceScatterer != null)
                    {
                        resourceScatterer.SetSeed(s);
                        resourceScatterer.Scatter();
                    }
                    Debug.Log($"[UGUI] Generated: preset={selectedPreset}, size={selectedMapSize}, seed={s}");
                }
            });

            // Scatter resources button
            var scatterBtn = CreateButton("ScatterBtn", content, "Scatter Resources", 28);
            scatterBtn.onClick.AddListener(() =>
            {
                if (resourceScatterer != null)
                {
                    if (int.TryParse(seedInputField.text, out int s))
                        resourceScatterer.SetSeed(s);
                    resourceScatterer.Scatter();
                }
            });

            CreateLabel("HintTerrain", content, "Hold LMB to edit terrain", 10, TextColor, 20);
        }

        // ─── Status Bar ───

        private void UpdateStatusBar()
        {
            if (statusText == null) return;
            if (buildPanel != null && buildPanel.activeSelf && placementActive)
            {
                statusText.text = "Left Click: Place  |  Right Click/Esc: Cancel  |  R: Rotate";
            }
            else if (terrainPanel != null && terrainPanel.activeSelf && terrainEditor != null && terrainEditor.IsActive)
            {
                statusText.text = $"Tool: {terrainEditor.CurrentTool}  |  Hold LMB to edit  |  Tab: Toggle Panel";
            }
            else
            {
                statusText.text = "";
            }
        }

        // ─── UI Helper Methods ───

        private GameObject CreatePanel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = PanelBg;
            img.raycastTarget = true;
            return go;
        }

        private GameObject CreateScrollView(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0.3f);
            var goRT = go.GetComponent<RectTransform>();
            goRT.anchorMin = Vector2.zero;
            goRT.anchorMax = Vector2.one;
            goRT.offsetMin = Vector2.zero;
            goRT.offsetMax = Vector2.zero;

            // ScrollRect
            var sr = go.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;

            // Content
            var content = new GameObject("Content", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            content.transform.SetParent(go.transform, false);
            content.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0, 1);
            contentRT.anchorMax = Vector2.one;
            contentRT.pivot = new Vector2(0.5f, 1);
            contentRT.offsetMin = new Vector2(2, 0);
            contentRT.offsetMax = new Vector2(-2, 0);

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.MinSize;

            sr.content = contentRT;
            return go;
        }

        private Button CreateTabButton(string name, string label, Transform parent, bool active)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = active ? TabActive : TabInactive;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = active ? TabActive : TabInactive;
            colors.highlightedColor = BtnHover;
            btn.colors = colors;

            var text = CreateText("Label", go.transform, label, 12, TextAnchor.MiddleCenter);
            var textRT = text.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = Vector2.zero;
            textRT.offsetMax = Vector2.zero;
            return btn;
        }

        private Button CreateButton(string name, Transform parent, string label, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = BtnNormal;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = BtnNormal;
            colors.highlightedColor = BtnHover;
            colors.pressedColor = new Color(0.15f, 0.35f, 0.60f, 1f);
            btn.colors = colors;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, height);

            var text = CreateText("Label", go.transform, label, 11, TextAnchor.MiddleCenter);
            var textRT = text.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = Vector2.zero;
            textRT.offsetMax = Vector2.zero;
            return btn;
        }

        private Text CreateLabel(string name, Transform parent, string text, int fontSize, Color color, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, height);
            return CreateText("Text", go.transform, text, fontSize, TextAnchor.MiddleLeft, color);
        }

        private Text CreateText(string name, Transform parent, string text, int fontSize, TextAnchor anchor, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = color ?? TextColor;
            t.raycastTarget = false;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return t;
        }

        private Toggle CreateToggle(string name, Transform parent, string label, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, height);

            var toggle = go.GetComponent<Toggle>();

            // Background + checkmark
            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(go.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0, 0.5f);
            bgRT.anchorMax = new Vector2(0, 0.5f);
            bgRT.pivot = new Vector2(0, 0.5f);
            bgRT.sizeDelta = new Vector2(20, 20);
            bgRT.anchoredPosition = new Vector2(4, 0);
            bgGO.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.26f, 1f);

            var checkGO = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGO.transform.SetParent(bgGO.transform, false);
            var checkRT = checkGO.GetComponent<RectTransform>();
            checkRT.anchorMin = Vector2.zero;
            checkRT.anchorMax = Vector2.one;
            checkRT.offsetMin = new Vector2(4, 4);
            checkRT.offsetMax = new Vector2(-4, -4);
            checkGO.GetComponent<Image>().color = new Color(0.2f, 0.6f, 1f, 1f);

            toggle.targetGraphic = bgGO.GetComponent<Image>();
            toggle.graphic = checkGO.GetComponent<Image>();

            // Label
            var labelGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGO.transform.SetParent(go.transform, false);
            var labelRT = labelGO.GetComponent<RectTransform>();
            labelRT.anchorMin = new Vector2(0, 0);
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = new Vector2(28, 0);
            labelRT.offsetMax = Vector2.zero;
            var labelText = labelGO.GetComponent<Text>();
            labelText.text = label;
            labelText.fontSize = 11;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.color = TextColor;
            labelText.raycastTarget = false;
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            return toggle;
        }

        private Slider CreateSlider(string name, Transform parent, float min, float max, float value)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 20);

            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;

            // Background
            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(go.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bgGO.GetComponent<Image>().color = new Color(0.15f, 0.16f, 0.20f, 1f);

            // Fill area
            var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGO.transform.SetParent(go.transform, false);
            var fillAreaRT = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRT.anchorMin = Vector2.zero;
            fillAreaRT.anchorMax = Vector2.one;
            fillAreaRT.offsetMin = new Vector2(2, 2);
            fillAreaRT.offsetMax = new Vector2(-2, -2);

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            var fillRT = fillGO.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.zero;
            fillRT.pivot = new Vector2(0, 0.5f);
            fillRT.sizeDelta = new Vector2(0, 0);
            fillGO.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.80f, 1f);

            // Handle area
            var handleAreaGO = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGO.transform.SetParent(go.transform, false);
            var handleAreaRT = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRT.anchorMin = Vector2.zero;
            handleAreaRT.anchorMax = Vector2.one;
            handleAreaRT.offsetMin = new Vector2(2, 2);
            handleAreaRT.offsetMax = new Vector2(-2, -2);

            var handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            var handleRT = handleGO.GetComponent<RectTransform>();
            handleRT.anchorMin = new Vector2(0, 0.5f);
            handleRT.anchorMax = new Vector2(0, 0.5f);
            handleRT.pivot = new Vector2(0.5f, 0.5f);
            handleRT.sizeDelta = new Vector2(10, 10);
            handleGO.GetComponent<Image>().color = Color.white;

            slider.targetGraphic = handleGO.GetComponent<Image>();
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;

            return slider;
        }

        private InputField CreateInputField(string name, Transform parent, string defaultText, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            go.GetComponent<Image>().color = new Color(0.15f, 0.16f, 0.20f, 1f);

            var input = go.GetComponent<InputField>();

            // Text
            var textGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(go.transform, false);
            var textRT = textGO.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(6, 2);
            textRT.offsetMax = new Vector2(-6, -2);
            var text = textGO.GetComponent<Text>();
            text.text = defaultText;
            text.fontSize = 11;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = TextColor;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            input.textComponent = text;
            input.text = defaultText;

            return input;
        }
    }
}
