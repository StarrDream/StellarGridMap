using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Module.Config
{
    /// <summary>
    /// 地形参数配置。继承 TerrainDataSO，添加平滑度和分布倾向控制。
    /// 可直接赋值给 TerrainGenerator.terrainData 字段。
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainConfig", menuName = "GridMap/地形配置")]
    public class TerrainConfigSO : TerrainDataSO
    {
        // 所有字段继承自 TerrainDataSO，不重复定义
        // 新增字段可在此添加
    }
}
