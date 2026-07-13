using System.Collections.Generic;
using UnityEngine;

namespace GridMap.Economy
{
    /// <summary>
    /// Tracks collected resources by type ID. Singleton-style access via Instance.
    /// Integrates with harvesting, building costs, and production output.
    /// </summary>
    public class ResourceInventory : MonoBehaviour
    {
        public static ResourceInventory Instance { get; private set; }

        [Header("Capacity")]
        [SerializeField] private int baseCapacity = 500;
        [SerializeField] private int capacityPerWarehouse = 300;

        public int TotalCapacity => baseCapacity + _warehouseBonus;
        public int UsedCapacity => _totalStored;

        public event System.Action<int, int> OnResourceChanged; // typeId, newAmount
        public event System.Action OnCapacityChanged;

        private readonly Dictionary<int, int> _resources = new();
        private int _warehouseBonus;
        private int _totalStored;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public int Get(int typeId) =>
            _resources.TryGetValue(typeId, out var amt) ? amt : 0;

        public void Add(int typeId, int amount)
        {
            if (amount <= 0) return;
            int space = TotalCapacity - _totalStored;
            if (amount > space) amount = space;
            if (amount <= 0) return;

            _resources.TryGetValue(typeId, out var current);
            _resources[typeId] = current + amount;
            _totalStored += amount;
            OnResourceChanged?.Invoke(typeId, _resources[typeId]);
        }

        public bool TryConsume(int typeId, int amount)
        {
            if (!_resources.TryGetValue(typeId, out var current) || current < amount)
                return false;
            _resources[typeId] = current - amount;
            _totalStored -= amount;
            OnResourceChanged?.Invoke(typeId, _resources[typeId]);
            return true;
        }

        public bool CanAfford(int typeId, int amount) => Get(typeId) >= amount;

        public bool CanAffordAll(int[] typeIds, int[] amounts)
        {
            for (int i = 0; i < typeIds.Length; i++)
                if (Get(typeIds[i]) < amounts[i]) return false;
            return true;
        }

        public bool TryConsumeAll(int[] typeIds, int[] amounts)
        {
            if (!CanAffordAll(typeIds, amounts)) return false;
            for (int i = 0; i < typeIds.Length; i++)
                TryConsume(typeIds[i], amounts[i]);
            return true;
        }

        public void AddWarehouseBonus()
        {
            _warehouseBonus += capacityPerWarehouse;
            OnCapacityChanged?.Invoke();
        }

        public void RemoveWarehouseBonus()
        {
            _warehouseBonus = Mathf.Max(0, _warehouseBonus - capacityPerWarehouse);
            OnCapacityChanged?.Invoke();
        }

        public IReadOnlyDictionary<int, int> GetAll() => _resources;
    }
}
