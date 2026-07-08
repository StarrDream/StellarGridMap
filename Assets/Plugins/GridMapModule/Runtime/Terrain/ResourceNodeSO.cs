using UnityEngine;

namespace GridMap.Terrain
{
    [CreateAssetMenu(fileName = "ResourceNode", menuName = "GridMap/Resource Node")]
    public class ResourceNodeSO : ScriptableObject
    {
        [Header("信息")]
        [Tooltip("资源类型 ID，对应 TypeDefRegistrySO 中的 id")]
        public int typeId;
        public string displayName = "资源";

        [Header("分布")]
        [Tooltip("可分布的地貌 ID 列表 (对应 BiomeRegistrySO 中的 id)")]
        public int[] validBiomes = { 3, 4 };
        [Range(0f, 1f)] public float density = 0.3f;
        public int minClusterSize = 1;
        public int maxClusterSize = 5;

        [Header("视觉")]
        public GameObject prefab;
        [Tooltip("无预制体时使用的程序化模型类型: 0=树木, 1=石头")]
        public int proceduralMeshType = 0;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public float minHeight = 0.8f;
        public float maxHeight = 2.0f;
    }
}
