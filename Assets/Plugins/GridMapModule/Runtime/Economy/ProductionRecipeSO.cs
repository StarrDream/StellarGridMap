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

        [Header("输出资源")]
        [Tooltip("输出资源类型 ID 列表")]
        public int[] outputTypeIds = { 1 };
        public int[] outputAmounts = { 1 };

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
                    sb.Append($"{inputAmounts[i]}×{GetResourceName(inputTypeIds[i])}");
                sb.Append(" → ");
            }
            if (outputTypeIds != null && outputTypeIds.Length > 0)
            {
                for (int i = 0; i < outputTypeIds.Length; i++)
                    sb.Append($"{outputAmounts[i]}×{GetResourceName(outputTypeIds[i])}");
            }
            sb.Append($"] {productionTime:F0}s/{workersRequired}人");
            return sb.ToString();
        }

        private static string GetResourceName(int typeId) => typeId switch
        {
            1 => "木",
            2 => "石",
            3 => "铁",
            4 => "食",
            _ => typeId.ToString()
        };
    }
}
