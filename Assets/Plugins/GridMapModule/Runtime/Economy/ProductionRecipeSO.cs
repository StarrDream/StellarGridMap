using UnityEngine;

namespace GridMap.Economy
{
    /// <summary>
    /// 生产配方 — 定义建筑的输入/输出/耗时/工人需求。
    /// 文档 §11 资源系统接入边界。
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe", menuName = "GridMap/Production Recipe")]
    public class ProductionRecipeSO : ScriptableObject
    {
        [Header("配方信息")]
        public string recipeName = "新配方";

        [Header("输入资源")]
        [Tooltip("输入资源类型 ID 列表 (对应 ResourceNodeSO.typeId)")]
        public int[] inputTypeIds = { };
        public int[] inputAmounts = { };
        [Tooltip("输入资源类型名称（由编辑器自动填充）")]
        public string[] inputTypeNames = { };

        [Header("输出资源")]
        [Tooltip("输出资源类型 ID 列表")]
        public int[] outputTypeIds = { 1 };
        public int[] outputAmounts = { 1 };
        [Tooltip("输出资源类型名称（由编辑器自动填充，运行时用于替代 ID 比较）")]
        public string[] outputTypeNames = { };

        [Header("生产参数")]
        [Tooltip("生产一次所需秒数")]
        public float productionTime = 5f;
        [Tooltip("所需工人数")]
        public int workersRequired = 1;

        [Header("显示")]
        [Tooltip("简短描述")]
        [TextArea] public string description = "";

        /// <summary>检查是否有输入</summary>
        public bool HasInputs => inputTypeIds != null && inputTypeIds.Length > 0;

        /// <summary>获取配方摘要</summary>
        public string GetSummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(recipeName);
            sb.Append(" [");
            if (inputTypeIds != null && inputTypeIds.Length > 0)
            {
                for (int i = 0; i < inputTypeIds.Length; i++)
                    sb.Append($"{inputAmounts[i]}×{(inputTypeNames != null && i < inputTypeNames.Length ? inputTypeNames[i] : inputTypeIds[i].ToString())}");
                sb.Append(" → ");
            }
            if (outputTypeIds != null && outputTypeIds.Length > 0)
            {
                for (int i = 0; i < outputTypeIds.Length; i++)
                    sb.Append($"{outputAmounts[i]}×{(outputTypeNames != null && i < outputTypeNames.Length ? outputTypeNames[i] : outputTypeIds[i].ToString())}");
            }
            sb.Append($"] {productionTime:F0}s/{workersRequired}人");
            return sb.ToString();
        }
    }
}
