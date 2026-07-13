using UnityEngine;

namespace GridMap.Economy
{
    /// <summary>
    /// Result of a single harvest action.
    /// </summary>
    public struct ResourceHarvestResult
    {
        public int ResourceId;
        public string DisplayName;
        public int Amount;
        public bool Depleted;
        public Vector3 WorldPosition;
    }
}
