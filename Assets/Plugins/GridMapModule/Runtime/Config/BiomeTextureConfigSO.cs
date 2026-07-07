using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Module.Config
{
    /// <summary>
    /// 地貌贴图配置。贴图参数直接在 BiomeRegistrySO.BiomeDef 中定义。
    /// 此 SO 只保留全局贴图渲染参数。
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeTextureConfig", menuName = "GridMap/地貌贴图配置")]
    public class BiomeTextureConfigSO : ScriptableObject
    {
        [Header("贴图渲染参数")]
        public int textureTileSize = 256;
        [Range(2, 16)] public int pixelsPerCell = 8;
    }
}
