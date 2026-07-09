using System.Collections.Generic;
using UnityEngine;
using GridMap.Terrain;

namespace GridMap.Selection
{
    /// <summary>
    /// 格子框选系统 — 运行时拖拽框选地形格子。
    /// 可复用于：调试指认、区域选择、批量操作、建造范围预览。
    /// 通过事件回调通知外部系统选中了哪些格子。
    /// </summary>
    public class GridSelectionSystem : MonoBehaviour
    {
        public enum SelectionMode
        {
            关闭,
            框选,
            点选,
        }

        [Header("设置")]
        public SelectionMode mode = SelectionMode.关闭;
        public Color selectionColor = new Color(0.3f, 0.8f, 1.0f, 0.25f);
        public Color borderColor = new Color(0.3f, 0.8f, 1.0f, 0.8f);
        public float borderWidth = 2f;

        [Header("引用")]
        [SerializeField] private TerrainMeshGenerator terrainMesh;
        [SerializeField] private Camera mainCamera;

        // ─── 选中状态 ───
        private bool isDragging;
        private Vector2Int dragStart;
        private Vector2Int dragEnd;
        private readonly HashSet<Vector2Int> selectedCells = new();

        // ─── 事件 ───
        /// <summary>选中格子变化时触发，参数为选中格子列表</summary>
        public event System.Action<IReadOnlyList<Vector2Int>> OnSelectionChanged;

        /// <summary>当前选中的格子（只读）</summary>
        public IReadOnlyList<Vector2Int> SelectedCells
        {
            get
            {
                var list = new List<Vector2Int>(selectedCells);
                list.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
                return list;
            }
        }

        /// <summary>选中格子数量</summary>
        public int SelectedCount => selectedCells.Count;

        /// <summary>是否正在拖拽</summary>
        public bool IsDragging => isDragging;

        void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
        }

        void Update()
        {
            if (mode == SelectionMode.关闭) return;
            if (terrainMesh == null || mainCamera == null) return;

            if (mode == SelectionMode.框选)
                HandleBoxSelection();
            else if (mode == SelectionMode.点选)
                HandlePointSelection();
        }

        // ─── 框选模式 ───

        private void HandleBoxSelection()
        {
            // 检测鼠标是否在 UI 上
            if (IsPointerOverUI()) return;

            if (Input.GetMouseButtonDown(0))
            {
                var gridPos = RaycastGrid();
                if (gridPos.HasValue)
                {
                    isDragging = true;
                    dragStart = gridPos.Value;
                    dragEnd = gridPos.Value;
                    selectedCells.Clear();
                }
            }

            if (isDragging && Input.GetMouseButton(0))
            {
                var gridPos = RaycastGrid();
                if (gridPos.HasValue)
                    dragEnd = gridPos.Value;
            }

            if (isDragging && Input.GetMouseButtonUp(0))
            {
                isDragging = false;
                UpdateSelectedCells();
            }
        }

        // ─── 点选模式 ───

        private void HandlePointSelection()
        {
            if (IsPointerOverUI()) return;

            if (Input.GetMouseButtonDown(0))
            {
                var gridPos = RaycastGrid();
                if (gridPos.HasValue)
                {
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl))
                    {
                        // 追加/取消选择
                        if (selectedCells.Contains(gridPos.Value))
                            selectedCells.Remove(gridPos.Value);
                        else
                            selectedCells.Add(gridPos.Value);
                    }
                    else
                    {
                        selectedCells.Clear();
                        selectedCells.Add(gridPos.Value);
                    }
                    OnSelectionChanged?.Invoke(SelectedCells);
                }
            }
        }

        // ─── 选区更新 ───

        private void UpdateSelectedCells()
        {
            selectedCells.Clear();

            int minX = Mathf.Min(dragStart.x, dragEnd.x);
            int maxX = Mathf.Max(dragStart.x, dragEnd.x);
            int minY = Mathf.Min(dragStart.y, dragEnd.y);
            int maxY = Mathf.Max(dragStart.y, dragEnd.y);

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    selectedCells.Add(new Vector2Int(x, y));

            OnSelectionChanged?.Invoke(SelectedCells);
        }

        /// <summary>清除选择</summary>
        public void ClearSelection()
        {
            selectedCells.Clear();
            isDragging = false;
            OnSelectionChanged?.Invoke(SelectedCells);
        }

        /// <summary>程序化设置选中区域</summary>
        public void SetSelection(Vector2Int min, Vector2Int max)
        {
            selectedCells.Clear();
            int minX = Mathf.Min(min.x, max.x), maxX = Mathf.Max(min.x, max.x);
            int minY = Mathf.Min(min.y, max.y), maxY = Mathf.Max(min.y, max.y);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    selectedCells.Add(new Vector2Int(x, y));
            OnSelectionChanged?.Invoke(SelectedCells);
        }

        /// <summary>选中区域是否包含指定格子</summary>
        public bool IsSelected(Vector2Int cell) => selectedCells.Contains(cell);

        /// <summary>获取选中区域的边界</summary>
        public bool TryGetBounds(out Vector2Int min, out Vector2Int max)
        {
            if (selectedCells.Count == 0)
            {
                min = max = Vector2Int.zero;
                return false;
            }
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var c in selectedCells)
            {
                if (c.x < minX) minX = c.x;
                if (c.x > maxX) maxX = c.x;
                if (c.y < minY) minY = c.y;
                if (c.y > maxY) maxY = c.y;
            }
            min = new Vector2Int(minX, minY);
            max = new Vector2Int(maxX, maxY);
            return true;
        }

        // ─── 渲染 ───

        private void OnGUI()
        {
            if (mode == SelectionMode.关闭) return;
            if (mainCamera == null) return;

            // 绘制选中格子高亮
            if (selectedCells.Count > 0 && !isDragging)
            {
                foreach (var cell in selectedCells)
                {
                    DrawCellHighlight(cell, selectionColor, borderColor);
                }
            }

            // 绘制拖拽中预览
            if (isDragging)
            {
                int minX = Mathf.Min(dragStart.x, dragEnd.x);
                int maxX = Mathf.Max(dragStart.x, dragEnd.x);
                int minY = Mathf.Min(dragStart.y, dragEnd.y);
                int maxY = Mathf.Max(dragStart.y, dragEnd.y);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                        DrawCellHighlight(new Vector2Int(x, y), selectionColor, borderColor);
            }

            // 显示选中信息
            if (selectedCells.Count > 0 || isDragging)
            {
                int count = isDragging ?
                    (Mathf.Abs(dragEnd.x - dragStart.x) + 1) * (Mathf.Abs(dragEnd.y - dragStart.y) + 1) :
                    selectedCells.Count;
                var rect = new Rect(Screen.width - 200, 10, 190, 30);
                GUI.color = new Color(0, 0, 0, 0.7f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(rect, "  选中: " + count + " 格", new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    normal = { textColor = Color.white },
                    alignment = TextAnchor.MiddleLeft
                });
            }
        }

        private void DrawCellHighlight(Vector2Int cell, Color fill, Color border)
        {
            if (terrainMesh == null) return;
            Vector3 worldPos = terrainMesh.GridToWorldCenter(cell.x, cell.y);
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0) return;

            // 屏幕坐标转 GUI 坐标
            float guiY = Screen.height - screenPos.y;
            float cellScreenSize = GetCellScreenSize();

            var rect = new Rect(screenPos.x - cellScreenSize / 2f, guiY - cellScreenSize / 2f, cellScreenSize, cellScreenSize);

            // 填充
            var oldColor = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            // 边框
            GUI.color = border;
            DrawRectBorder(rect, borderWidth);
            GUI.color = oldColor;
        }

        private void DrawRectBorder(Rect rect, float width)
        {
            // 上
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, width), Texture2D.whiteTexture);
            // 下
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - width, rect.width, width), Texture2D.whiteTexture);
            // 左
            GUI.DrawTexture(new Rect(rect.x, rect.y, width, rect.height), Texture2D.whiteTexture);
            // 右
            GUI.DrawTexture(new Rect(rect.xMax - width, rect.y, width, rect.height), Texture2D.whiteTexture);
        }

        private float GetCellScreenSize()
        {
            if (terrainMesh == null || mainCamera == null) return 20f;
            Vector3 p1 = terrainMesh.GridToWorldCenter(0, 0);
            Vector3 p2 = terrainMesh.GridToWorldCenter(1, 0);
            Vector3 s1 = mainCamera.WorldToScreenPoint(p1);
            Vector3 s2 = mainCamera.WorldToScreenPoint(p2);
            return Mathf.Abs(s2.x - s1.x);
        }

        // ─── 工具 ───

        private Vector2Int? RaycastGrid()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            var collider = terrainMesh.GetComponent<MeshCollider>();
            if (collider != null && collider.Raycast(ray, out RaycastHit hit, 500f))
                return terrainMesh.WorldToGrid(hit.point);
            return null;
        }

        private bool IsPointerOverUI()
        {
            return Input.mousePosition.x < 270 && Input.mousePosition.y > Screen.height - 540;
        }

        /// <summary>切换模式</summary>
        public void SetMode(SelectionMode newMode)
        {
            mode = newMode;
            if (mode == SelectionMode.关闭)
                ClearSelection();
        }

        /// <summary>循环切换模式</summary>
        public void CycleMode()
        {
            int next = ((int)mode + 1) % 3;
            SetMode((SelectionMode)next);
        }
    }
}
