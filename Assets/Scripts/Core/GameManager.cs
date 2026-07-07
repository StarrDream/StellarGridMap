using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.UI;

namespace GridMap.Core
{
    /// <summary>
    /// Orchestrates terrain generation, 3D mesh, terrain editing, resource scatter,
    /// building system, and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Terrain")]
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;

        [Header("Terrain Editor")]
        [SerializeField] private TerrainEditor terrainEditor;

        [Header("Resources")]
        [SerializeField] private ResourceScatterer resourceScatterer;

        [Header("Building")]
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private UGUIManager uiManager;

        [Header("Camera")]
        [SerializeField] private CameraController.TopDownCameraController cameraController;

        private void Start()
        {
            GenerateTerrain();
            ScatterResources();
            InitializeSystems();
            CenterCamera();
        }

        private void GenerateTerrain()
        {
            if (terrainGenerator == null || terrainData == null)
            {
                Debug.LogError("[GameManager] TerrainGenerator or TerrainData not assigned!");
                return;
            }

            var dataField = terrainGenerator.GetType().GetField("terrainData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (dataField != null && dataField.GetValue(terrainGenerator) == null)
                dataField.SetValue(terrainGenerator, terrainData);

            terrainGenerator.Generate();

            if (terrainMesh != null)
            {
                terrainMesh.SetHeightMap(terrainGenerator.HeightMap);
                terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, terrainData.seed);
            }
        }

        private void ScatterResources()
        {
            if (resourceScatterer == null) return;

            // Set starting area center and radius from terrain data
            resourceScatterer.startingAreaCenter = new Vector2Int(
                terrainGenerator.Width / 2, terrainGenerator.Height / 2);
            resourceScatterer.startingAreaRadius = terrainData.startingAreaRadius;
            resourceScatterer.SetSeed(terrainData.seed);
            resourceScatterer.globalDensity = terrainData.resourceDensity;
            resourceScatterer.Scatter();
        }

        private void InitializeSystems()
        {
            if (uiManager != null)
            {
                uiManager.Initialize(buildingSystem, terrainEditor, terrainGenerator, terrainMesh, resourceScatterer);
            }
        }

        private void CenterCamera()
        {
            if (cameraController == null) return;
            float cx = terrainGenerator.Width / 2f;
            float cz = terrainGenerator.Height / 2f;
            cameraController.SetBounds(terrainGenerator.Width, terrainGenerator.Height);
            cameraController.FocusOn(new Vector3(cx, 0, cz));
        }
    }
}
