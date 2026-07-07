using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.UI;

namespace GridMap.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("地形")]
        [SerializeField] private TerrainDataSO terrainData;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainMeshGenerator terrainMesh;

        [Header("地形编辑")]
        [SerializeField] private TerrainEditor terrainEditor;

        [Header("资源")]
        [SerializeField] private ResourceScatterer resourceScatterer;

        [Header("建筑")]
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private GameUI gameUI;

        [Header("相机")]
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
                Debug.LogError("[GameManager] TerrainGenerator 或 TerrainData 未配置！");
                return;
            }

            terrainGenerator.Generate();

            if (terrainMesh != null)
                terrainMesh.GenerateMesh(terrainGenerator.Grid, terrainGenerator.Width, terrainGenerator.Height, terrainData.seed);
        }

        private void ScatterResources()
        {
            if (resourceScatterer == null) return;
            resourceScatterer.startingAreaCenter = new Vector2Int(terrainGenerator.Width / 2, terrainGenerator.Height / 2);
            resourceScatterer.startingAreaRadius = terrainData.startingAreaRadius;
            resourceScatterer.SetSeed(terrainData.seed);
            resourceScatterer.globalDensity = terrainData.resourceDensity;
            resourceScatterer.Scatter();
        }

        private void InitializeSystems()
        {
            if (gameUI != null)
                gameUI.Initialize(buildingSystem, terrainEditor, terrainGenerator, terrainMesh, resourceScatterer);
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
