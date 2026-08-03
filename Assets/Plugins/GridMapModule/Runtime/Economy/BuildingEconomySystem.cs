using System.Collections.Generic;
using UnityEngine;
using GridMap.Building;
using GridMap.Terrain;

namespace GridMap.Economy
{
    /// <summary>
    /// 驱动已放置建筑的生产/消耗循环。
    /// 每帧推进生产进度，到达周期时检查输入资源、消耗、产出。
    /// </summary>
    public class BuildingEconomySystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ResourceInventory inventory;
        [SerializeField] private GridBuildingSystem buildingSystem;
        [SerializeField] private TypeDefRegistrySO categoryRegistry;

        [Header("Settings")]
        [Tooltip("生产更新间隔（秒），避免每帧大量计算")]
        [SerializeField] private float updateInterval = 0.5f;

        private readonly List<BuildingEconomyData> activeBuildings = new();
        private float timer;

        public int BuildingCount => activeBuildings.Count;
        public IReadOnlyList<BuildingEconomyData> Buildings => activeBuildings;

        public event System.Action<BuildingEconomyData> OnBuildingProduced;

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < updateInterval) return;
            float dt = timer;
            timer = 0f;

            for (int i = activeBuildings.Count - 1; i >= 0; i--)
            {
                var b = activeBuildings[i];
                if (b == null || !b.isActive)
                {
                    if (b == null) activeBuildings.RemoveAt(i);
                    continue;
                }
                ProcessBuildingProduction(b, dt);
            }
        }

        private void ProcessBuildingProduction(BuildingEconomyData building, float dt)
        {
            if (building.activeRecipe == null) return;
            if (building.assignedWorkers < building.activeRecipe.workersRequired) return;

            building.productionProgress += dt;

            if (building.productionProgress >= building.activeRecipe.productionTime)
            {
                building.productionProgress = 0f;
                TryProduce(building);
            }
        }

        private void TryProduce(BuildingEconomyData building)
        {
            var recipe = building.activeRecipe;
            if (recipe == null || inventory == null) return;

            // Check inputs
            if (recipe.HasInputs && !inventory.CanAffordAll(recipe.inputTypeIds, recipe.inputAmounts))
                return; // Not enough input resources, skip this cycle

            // Consume inputs
            if (recipe.HasInputs)
                inventory.TryConsumeAll(recipe.inputTypeIds, recipe.inputAmounts);

            // Produce outputs
            for (int i = 0; i < recipe.outputTypeIds.Length; i++)
                inventory.Add(recipe.outputTypeIds[i], recipe.outputAmounts[i]);

            OnBuildingProduced?.Invoke(building);
        }

        // ─── Registration API ───

        /// <summary>注册一个已放置建筑到经济系统</summary>
        public void RegisterBuilding(BuildingEconomyData building)
        {
            if (building == null || activeBuildings.Contains(building)) return;
            activeBuildings.Add(building);

            // Auto-select first recipe if building has one
            if (building.activeRecipe == null && building.buildingDef != null &&
                building.buildingDef.availableRecipes != null &&
                building.buildingDef.availableRecipes.Length > 0)
            {
                building.activeRecipe = building.buildingDef.availableRecipes[0];
            }

            // Auto-assign workers up to required
            if (building.activeRecipe != null)
                building.assignedWorkers = building.activeRecipe.workersRequired;

            // Add warehouse bonus
            if (building.buildingDef != null && building.buildingDef.categoryName == "仓库")
                inventory?.AddWarehouseBonus();
        }

        /// <summary>注销一个被拆除的建筑</summary>
        public void UnregisterBuilding(BuildingEconomyData building)
        {
            if (building == null) return;
            activeBuildings.Remove(building);

            if (building.buildingDef != null && building.buildingDef.categoryName == "仓库")
                inventory?.RemoveWarehouseBonus();
        }

        /// <summary>设置建筑配方</summary>
        public void SetRecipe(BuildingEconomyData building, ProductionRecipeSO recipe)
        {
            if (building == null) return;
            building.activeRecipe = recipe;
            building.ResetProgress();
        }

        /// <summary>分配工人</summary>
        public void SetWorkers(BuildingEconomyData building, int count)
        {
            if (building == null) return;
            building.assignedWorkers = Mathf.Max(0, count);
        }

        /// <summary>获取所有生产中建筑的生产摘要</summary>
        public string GetProductionSummary()
        {
            if (activeBuildings.Count == 0) return "无生产建筑";
            var sb = new System.Text.StringBuilder();
            foreach (var b in activeBuildings)
            {
                if (b == null) continue;
                string name = b.buildingDef != null ? b.buildingDef.buildingName : "?";
                string recipe = b.activeRecipe != null ? b.activeRecipe.recipeName : "无配方";
                float progress = b.Progress01 * 100f;
                sb.AppendLine($"{name} [{recipe}] {progress:F0}% 工人:{b.assignedWorkers}");
            }
            return sb.ToString();
        }
    }
}
