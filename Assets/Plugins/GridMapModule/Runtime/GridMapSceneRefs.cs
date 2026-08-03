using UnityEngine;
using GridMap.Terrain;
using GridMap.Building;
using GridMap.Economy;
using GridMap.Citizens;
using GridMap.Survival;
using GridMap.WorldTime;
using GridMap.UI;
using GridMap.Generation;
using GridMap.Selection;
using GridMap.CameraController;
using GridMap.Core;

namespace GridMap.Module
{
    /// <summary>
    /// Central cache for all scene-level component references.
    /// Created by the EditorWindow during AutoInitScene and populated with SerializedObject.
    /// Both editor tools and runtime code use this to avoid FindObjectOfType / GameObject.Find.
    /// </summary>
    public class GridMapSceneRefs : MonoBehaviour
    {
        [Header("Core")]
        public GameManager gameManager;
        public GridMapRuntime gridMapRuntime;

        [Header("Terrain")]
        public TerrainGenerator terrainGenerator;
        public TerrainMeshGenerator terrainMesh;
        public TerrainEditor terrainEditor;

        [Header("Resources")]
        public ResourceScatterer resourceScatterer;
        public ResourceHarvestSystem harvestSystem;
        public ResourceInventory inventory;

        [Header("Building")]
        public GridBuildingSystem buildingSystem;
        public BuildingEconomySystem economySystem;

        [Header("Citizens")]
        public CitizenSystem citizenSystem;

        [Header("Time & Survival")]
        public DayNightCycle dayNightCycle;
        public SurvivalSystem survivalSystem;

        [Header("Camera")]
        public TopDownCameraController cameraController;

        [Header("UI & Selection")]
        public GameUI gameUI;
        public GridSelectionSystem selectionSystem;

        [Header("Debug")]
        public DebugOverlayView debugOverlay;

        /// <summary>Find the GridMapSceneRefs component in the active scene.</summary>
        public static GridMapSceneRefs Find()
        {
            var go = GameObject.Find("GridMapRoot");
            if (go != null) return go.GetComponent<GridMapSceneRefs>();
            return null;
        }
    }
}
