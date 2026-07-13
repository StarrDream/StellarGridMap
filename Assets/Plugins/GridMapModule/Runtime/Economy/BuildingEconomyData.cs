using UnityEngine;

namespace GridMap.Economy
{
    /// <summary>
    /// 单个已放置建筑的经济运行时状态。
    /// 挂在建筑 GameObject 上，由 BuildingEconomySystem 管理。
    /// </summary>
    public class BuildingEconomyData : MonoBehaviour
    {
        [Header("建筑信息")]
        public Building.BuildingDataSO buildingDef;
        public Vector2Int gridPosition;
        public Vector2Int gridSize;
        public bool isRotated;

        [Header("生产状态")]
        public ProductionRecipeSO activeRecipe;
        public float productionProgress;
        public int assignedWorkers;

        [Header("运行时")]
        [System.NonSerialized] public bool isActive = true;

        /// <summary>是否有配方</summary>
        public bool HasRecipe => activeRecipe != null;

        /// <summary>生产进度 0-1</summary>
        public float Progress01 =>
            activeRecipe != null && activeRecipe.productionTime > 0
                ? Mathf.Clamp01(productionProgress / activeRecipe.productionTime)
                : 0f;

        /// <summary>是否满足工人需求</summary>
        public bool HasEnoughWorkers =>
            activeRecipe == null || assignedWorkers >= activeRecipe.workersRequired;

        /// <summary>重置生产进度</summary>
        public void ResetProgress() => productionProgress = 0f;
    }
}
