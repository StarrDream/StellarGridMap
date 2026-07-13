using UnityEngine;

namespace GridMap.Citizens
{
    /// <summary>
    /// Housing capacity component. Attach to buildings that can house citizens.
    /// CitizenSystem scans these to determine population cap.
    /// </summary>
    public class CitizenHousing : MonoBehaviour
    {
        [Tooltip("How many citizens this building can house")]
        [Range(1, 20)]
        public int housingCapacity = 4;
    }
}