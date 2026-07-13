using System.Collections.Generic;
using UnityEngine;
using GridMap.Economy;

namespace GridMap.Citizens
{
    /// <summary>
    /// Manages population, worker assignment, and food consumption.
    /// Integrates with BuildingEconomySystem for worker dispatch and ResourceInventory for food tracking.
    /// Document §11 运行时层设计。
    /// </summary>
    public class CitizenSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ResourceInventory inventory;
        [SerializeField] private BuildingEconomySystem economySystem;

        [Header("Population")]
        [Tooltip("Starting population")]
        [SerializeField] private int initialPopulation = 4;
        [Tooltip("Food consumed per citizen per day")]
        [SerializeField] private int foodPerCitizenPerDay = 2;

        [Header("Growth")]
        [Tooltip("Food surplus needed per new citizen")]
        [SerializeField] private int foodSurplusPerCitizen = 20;
        [Tooltip("Growth check interval (seconds)")]
        [SerializeField] private float growthInterval = 30f;
        [Tooltip("Max population without housing")]
        [SerializeField] private int homelessLimit = 6;

        public int TotalPopulation { get; private set; }
        public int TotalHousing { get; private set; }
        public int AvailableWorkers { get; private set; }
        public int AssignedWorkers { get; private set; }
        public int IdleCitizens => TotalPopulation - AssignedWorkers;
        public int HousingCapacity => TotalHousing > 0 ? TotalHousing : homelessLimit;

        public event System.Action OnPopulationChanged;
        public event System.Action OnWorkerAssigned;

        private readonly List<BuildingEconomyData> workBuildings = new();
        private float growthTimer;
        private float foodTimer;

        void Start()
        {
            TotalPopulation = initialPopulation;
            AvailableWorkers = Mathf.Min(initialPopulation, 4);
            OnPopulationChanged?.Invoke();
        }

        void Update()
        {
            // Growth check
            growthTimer += Time.deltaTime;
            if (growthTimer >= growthInterval)
            {
                growthTimer = 0f;
                ProcessGrowth();
            }

            // Food consumption check
            foodTimer += Time.deltaTime;
            if (foodTimer >= growthInterval) // Same interval as growth
            {
                foodTimer = 0f;
                ConsumeFood();
            }
        }

        // ─── Growth ───

        private void ProcessGrowth()
        {
            if (inventory == null) return;

            int food = inventory.Get(4); // typeId 4 = food
            int housingLimit = CalculateHousingCapacity();
            int growthCap = housingLimit;

            // Determine growth direction
            if (TotalPopulation < growthCap && food >= foodSurplusPerCitizen)
            {
                // Grow: 1 new citizen per cycle
                TotalPopulation++;
                AvailableWorkers = Mathf.Min(AvailableWorkers + 1, TotalPopulation);
                inventory.TryConsume(4, foodSurplusPerCitizen);
                Debug.Log($"[CitizenSystem] Population grew to {TotalPopulation} (housing: {housingLimit})");
            }
            else if (food <= 0 && TotalPopulation > 0)
            {
                // Starvation
                TotalPopulation--;
                AvailableWorkers = Mathf.Max(0, AvailableWorkers - 1);
                Debug.Log($"[CitizenSystem] Starvation! Population: {TotalPopulation}");
                if (TotalPopulation <= 0)
                    Debug.LogWarning("[CitizenSystem] All citizens have perished!");
            }

            OnPopulationChanged?.Invoke();
        }

        private int CalculateHousingCapacity()
        {
            var housings = FindObjectsOfType<CitizenHousing>();
            TotalHousing = 0;
            foreach (var h in housings)
                TotalHousing += h.housingCapacity;
            return TotalHousing > 0 ? TotalHousing : homelessLimit;
        }

        // ─── Food ───

        private void ConsumeFood()
        {
            if (inventory == null) return;
            int needed = TotalPopulation * foodPerCitizenPerDay;
            int available = inventory.Get(4);
            int consumed = Mathf.Min(needed, available);
            if (consumed > 0)
                inventory.TryConsume(4, consumed);

            if (consumed < needed)
                Debug.Log($"[CitizenSystem] Food shortage! {consumed}/{needed} consumed.");
        }

        // ─── Worker Assignment ───

        /// <summary>Assign a worker from available pool to a building.</summary>
        public bool AssignWorker(BuildingEconomyData building)
        {
            if (building == null || AvailableWorkers <= 0) return false;

            int maxNeeded = building.activeRecipe != null ? building.activeRecipe.workersRequired : 0;
            if (maxNeeded <= 0) return false;
            if (building.assignedWorkers >= maxNeeded) return false;

            building.assignedWorkers++;
            AvailableWorkers--;
            AssignedWorkers++;

            if (!workBuildings.Contains(building))
                workBuildings.Add(building);

            OnWorkerAssigned?.Invoke();
            return true;
        }

        /// <summary>Unassign a worker from a building, returning them to the pool.</summary>
        public bool UnassignWorker(BuildingEconomyData building)
        {
            if (building == null || building.assignedWorkers <= 0) return false;

            building.assignedWorkers--;
            AvailableWorkers++;
            AssignedWorkers--;

            if (building.assignedWorkers <= 0)
                workBuildings.Remove(building);

            OnWorkerAssigned?.Invoke();
            return true;
        }

        /// <summary>Get all buildings with assigned workers.</summary>
        public IReadOnlyList<BuildingEconomyData> GetWorkBuildings() => workBuildings;

        /// <summary>Auto-assign workers to all buildings that need them.</summary>
        public void AutoAssignWorkers()
        {
            if (economySystem == null) return;
            foreach (var b in economySystem.Buildings)
            {
                if (b == null || b.activeRecipe == null) continue;
                int needed = b.activeRecipe.workersRequired - b.assignedWorkers;
                for (int i = 0; i < needed && AvailableWorkers > 0; i++)
                    AssignWorker(b);
            }
        }
    }
}