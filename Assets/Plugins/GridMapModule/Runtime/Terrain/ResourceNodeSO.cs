using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "ResourceNode", menuName = "GridMap/Resource Node")]
    public class ResourceNodeSO : ScriptableObject
    {
        [Header("Info")]
        public ResourceType resourceType;
        public string displayName = "Resource";

        [Header("Placement")]
        public TerrainType[] validTerrain;
        [Range(0f, 1f)]
        public float density = 0.3f; // Probability per valid cell
        public int minClusterSize = 1;
        public int maxClusterSize = 5;

        [Header("Visuals")]
        [Tooltip("拖入预制体后将使用此预制体替代程序化模型")]
        public GameObject prefab;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public float minHeight = 0.8f;
        public float maxHeight = 2.0f;
    }
}
