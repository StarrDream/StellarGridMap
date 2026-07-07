using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GridMap.Terrain
{
    public enum GridDisplayMode
    {
        Off,        // 不显示
        Full,       // 全图显示
        Local,      // 仅鼠标附近显示（建造/编辑时）
    }

    /// <summary>
    /// 地形网格线渲染器。支持全局/局部/关闭三态，颜色和粗细可调。
    /// 局部模式：在鼠标位置周围 radius 格内显示网格线，用于建造/编辑时对齐。
    /// </summary>
    public class GridLineOverlay : MonoBehaviour
    {
        [Header("网格设置")]
        public Color lineColor = new Color(0.85f, 0.15f, 0.15f, 0.6f);
        public float lineHalfWidth = 0.02f;
        public float yOffset = 0.12f;
        public GridDisplayMode displayMode = GridDisplayMode.Off;

        [Header("局部模式")]
        public int localRadius = 5;

        // Full mesh data
        private Vector3[] cachedTerrainVerts;
        private int cachedVertCountX;
        private int cachedWidth;
        private int cachedHeight;
        private Transform cachedTerrainTransform;

        // Full overlay
        private GameObject fullOverlayGO;
        // Local overlay (rebuilt on mouse move)
        private GameObject localOverlayGO;
        private Vector2Int lastLocalCenter = new Vector2Int(-9999, -9999);

        private Material lineMat;

        public bool IsVisible => displayMode != GridDisplayMode.Off;

        /// <summary>缓存地形顶点数据</summary>
        public void Build(int width, int height, Transform terrainTransform, Vector3[] terrainVerts, int vertCountX)
        {
            cachedWidth = width;
            cachedHeight = height;
            cachedTerrainTransform = terrainTransform;
            cachedTerrainVerts = terrainVerts;
            cachedVertCountX = vertCountX;

            EnsureMaterial();
            RebuildFullOverlay();
            RebuildLocal(new Vector2Int(-9999, -9999)); // Clear local
            ApplyDisplayMode();
        }

        /// <summary>切换显示模式</summary>
        public void SetDisplayMode(GridDisplayMode mode)
        {
            displayMode = mode;
            ApplyDisplayMode();
        }

        /// <summary>建造/编辑时调用：更新局部网格中心位置</summary>
        public void UpdateLocal(Vector2Int center)
        {
            if (displayMode != GridDisplayMode.Local) return;
            if (center == lastLocalCenter) return;
            lastLocalCenter = center;
            RebuildLocal(center);
        }

        private void ApplyDisplayMode()
        {
            if (fullOverlayGO != null) fullOverlayGO.SetActive(displayMode == GridDisplayMode.Full);
            if (localOverlayGO != null) localOverlayGO.SetActive(displayMode == GridDisplayMode.Local);
        }

        private void EnsureMaterial()
        {
            if (lineMat != null) return;
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            lineMat = new Material(shader) { name = "GridLineMat", hideFlags = HideFlags.HideAndDontSave };
            lineMat.SetInt("_Cull", (int)CullMode.Off);
            lineMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            lineMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            lineMat.SetInt("_ZWrite", 0);
            lineMat.SetInt("_ZTest", (int)CompareFunction.Always);
            lineMat.SetColor("_Color", lineColor);
        }

        private void RebuildFullOverlay()
        {
            if (fullOverlayGO != null) DestroyImmediate(fullOverlayGO);
            fullOverlayGO = CreateOverlayMesh("GridLines_Full", BuildLineSegments(0, cachedWidth, 0, cachedHeight));
        }

        private void RebuildLocal(Vector2Int center)
        {
            if (localOverlayGO != null) DestroyImmediate(localOverlayGO);
            if (center.x < -9000 || cachedTerrainVerts == null) return;

            int x0 = Mathf.Max(0, center.x - localRadius);
            int x1 = Mathf.Min(cachedWidth, center.x + localRadius + 1);
            int y0 = Mathf.Max(0, center.y - localRadius);
            int y1 = Mathf.Min(cachedHeight, center.y + localRadius + 1);

            var segments = BuildLineSegments(x0, x1, y0, y1);
            localOverlayGO = CreateOverlayMesh("GridLines_Local", segments);
        }

        private List<Vector3> BuildLineSegments(int x0, int x1, int y0, int y1)
        {
            var verts = new List<Vector3>();

            // Horizontal lines
            for (int z = y0; z <= y1; z++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int idx0 = z * cachedVertCountX + x;
                    int idx1 = z * cachedVertCountX + x + 1;
                    if (idx0 >= cachedTerrainVerts.Length || idx1 >= cachedTerrainVerts.Length) continue;
                    verts.Add(cachedTerrainVerts[idx0] + new Vector3(0, yOffset, 0));
                    verts.Add(cachedTerrainVerts[idx1] + new Vector3(0, yOffset, 0));
                }
            }
            // Vertical lines
            for (int x = x0; x <= x1; x++)
            {
                for (int z = y0; z < y1; z++)
                {
                    int idx0 = z * cachedVertCountX + x;
                    int idx1 = (z + 1) * cachedVertCountX + x;
                    if (idx0 >= cachedTerrainVerts.Length || idx1 >= cachedTerrainVerts.Length) continue;
                    verts.Add(cachedTerrainVerts[idx0] + new Vector3(0, yOffset, 0));
                    verts.Add(cachedTerrainVerts[idx1] + new Vector3(0, yOffset, 0));
                }
            }
            return verts;
        }

        private GameObject CreateOverlayMesh(string name, List<Vector3> linePoints)
        {
            if (linePoints == null || linePoints.Count == 0) return null;
            EnsureMaterial();

            var go = new GameObject(name);
            go.transform.SetParent(cachedTerrainTransform, false);
            go.transform.localPosition = Vector3.zero;

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < linePoints.Count; i += 2)
            {
                AddLineQuad(verts, tris, linePoints[i], linePoints[i + 1]);
            }

            Mesh mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            mr.sharedMaterial = lineMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private void AddLineQuad(List<Vector3> verts, List<int> tris, Vector3 p0, Vector3 p1)
        {
            Vector3 dir = (p1 - p0).normalized;
            Vector3 perp = Vector3.Cross(dir, Vector3.up).normalized * lineHalfWidth;
            float yHalf = 0.02f;

            int b = verts.Count;
            verts.Add(p0 - perp + new Vector3(0, yHalf, 0));
            verts.Add(p0 + perp + new Vector3(0, yHalf, 0));
            verts.Add(p1 + perp + new Vector3(0, yHalf, 0));
            verts.Add(p1 - perp + new Vector3(0, yHalf, 0));
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
        }

        public void SetVisible(bool v) => SetDisplayMode(v ? GridDisplayMode.Full : GridDisplayMode.Off);
        public void Toggle() => SetDisplayMode(displayMode == GridDisplayMode.Off ? GridDisplayMode.Full : GridDisplayMode.Off);

        public void Cleanup()
        {
            if (fullOverlayGO != null) DestroyImmediate(fullOverlayGO);
            if (localOverlayGO != null) DestroyImmediate(localOverlayGO);
        }
    }
}
