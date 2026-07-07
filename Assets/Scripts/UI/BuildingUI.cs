using UnityEngine;
using GridMap.Building;

namespace GridMap.UI
{
    /// <summary>
    /// IMGUI-based build menu for selecting and placing buildings.
    /// </summary>
    public class BuildingUI : MonoBehaviour
    {
        private GridBuildingSystem buildingSystem;
        private bool showMenu = true;
        private bool placementActive;

        // Cached texture for panel background
        private Texture2D panelBg;

        public void Initialize(GridBuildingSystem system)
        {
            buildingSystem = system;
            if (buildingSystem != null)
                buildingSystem.OnPlacementModeChanged += active => placementActive = active;
        }

        private void OnGUI()
        {
            if (buildingSystem == null) return;

            // Toggle menu with Tab
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Tab)
            {
                showMenu = !showMenu;
                Event.current.Use();
            }

            if (showMenu)
                DrawBuildMenu();

            DrawStatusBar();
        }

        private void DrawBuildMenu()
        {
            EnsurePanelTexture();
            GUI.DrawTexture(new Rect(5, 5, 210, 410), panelBg);

            GUILayout.BeginArea(new Rect(10, 10, 200, 400));
            GUILayout.Label("<b>Build Menu</b>", CreateLabelStyle(16));

            var buildings = buildingSystem.AvailableBuildings;
            if (buildings == null || buildings.Length == 0)
            {
                GUILayout.Label("No buildings available.");
                GUILayout.EndArea();
                return;
            }

            // Group by category
            string currentCategory = "";
            foreach (var b in buildings)
            {
                string cat = b.category.ToString();
                if (cat != currentCategory)
                {
                    currentCategory = cat;
                    GUILayout.Space(6);
                    GUILayout.Label($"<b>{cat}</b>", CreateLabelStyle(12));
                }

                string label = $"{b.buildingName}  [{b.size.x}x{b.size.y}]";
                bool active = placementActive && buildingSystem.IsPlacing &&
                              GUI.GetNameOfFocusedControl() == label;

                if (GUILayout.Button(label, GUILayout.Height(28)))
                {
                    buildingSystem.StartPlacement(b);
                }
            }

            GUILayout.Space(8);

            if (placementActive)
            {
                if (GUILayout.Button("Cancel (Esc)", GUILayout.Height(28)))
                    buildingSystem.CancelPlacement();
            }

            GUILayout.Label("Tab: Toggle Menu", CreateLabelStyle(10));
            GUILayout.EndArea();
        }

        private void DrawStatusBar()
        {
            if (placementActive)
            {
                string hint = "Left Click: Place  |  Right Click/Esc: Cancel  |  R: Rotate";
                Rect r = new Rect(Screen.width / 2 - 200, Screen.height - 30, 400, 25);
                GUI.DrawTexture(r, panelBg);
                GUI.Label(r, $"<b>{hint}</b>", CreateCenteredLabel(12));
            }
        }

        private GUIStyle CreateLabelStyle(int fontSize)
        {
            var s = new GUIStyle(GUI.skin.label);
            s.richText = true;
            s.fontSize = fontSize;
            return s;
        }

        private GUIStyle CreateCenteredLabel(int fontSize)
        {
            var s = new GUIStyle(GUI.skin.label);
            s.richText = true;
            s.fontSize = fontSize;
            s.alignment = TextAnchor.MiddleCenter;
            return s;
        }

        private void EnsurePanelTexture()
        {
            if (panelBg != null) return;
            panelBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            panelBg.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.12f, 0.85f));
            panelBg.Apply();
        }
    }
}
