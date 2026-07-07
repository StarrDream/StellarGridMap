using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Module.Config
{
    [CreateAssetMenu(fileName = "PresetConfig", menuName = "GridMap/预设配置")]
    public class PresetConfigSO : ScriptableObject
    {
        public string presetName = "新预设";
        public TerrainPreset presetType = TerrainPreset.Custom;
        public TerrainConfigSO terrainConfig;

        /// <summary>将此预设的参数应用到目标 TerrainConfigSO</summary>
        public void ApplyTo(TerrainConfigSO target)
        {
            if (terrainConfig == null || target == null) return;
            // Copy all fields via JsonUtility
            string json = JsonUtility.ToJson(terrainConfig);
            JsonUtility.FromJsonOverwrite(json, target);
        }
    }
}
