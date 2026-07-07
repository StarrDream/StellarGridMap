using UnityEngine;

namespace GridMap.Terrain
{
    /// <summary>
    /// Renders thin grid lines as a separate transparent mesh that follows
    /// the terrain surface height. Clean red lines, toggleable.
    /// </summary>
    public class GridLineOverlay : MonoBehaviour
    {
        public Color lineColor = new Color(0.9f, 0.2f, 0.2f, 0.45f);
        public float lineThickness = 0.02f;
        public float yOffset = 0.15f;

        private GameObject overlayGO;

        /// <summary>Build grid lines that follow terrain vertex heights.</summary>
        public void Build(int width, int height, Transform terrainTransform, Vector3[] terrainVerts, int vertCountX)
        {
            if (overlayGO != null) DestroyImmediate(overlayGO);

            overlayGO = new GameObject("GridLines");
            overlayGO.transform.SetParent(terrainTransform, false);
            overlayGO.transform.localPosition = Vector3.zero;

            var mf = overlayGO.AddComponent<MeshFilter>();
            var mr = overlayGO.AddComponent<MeshRenderer>();

            // Build line segments along each grid row/column using terrain heights
            // Each segment is a thin quad between two adjacent vertices
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            // Horizontal lines: for each Z row, connect all X vertices
            for (int z = 0; z <= height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx0 = z * vertCountX + x;
                    int idx1 = z * vertCountX + x + 1;
                    if (idx0 >= terrainVerts.Length || idx1 >= terrainVerts.Length) continue;

                    Vector3 p0 = terrainVerts[idx0] + new Vector3(0, yOffset, 0);
                    Vector3 p1 = terrainVerts[idx1] + new Vector3(0, yOffset, 0);
                    AddLineSegment(verts, tris, p0, p1);
                }
            }

            // Vertical lines: for each X column, connect all Z vertices
            for (int x = 0; x <= width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    int idx0 = z * vertCountX + x;
                    int idx1 = (z + 1) * vertCountX + x;
                    if (idx0 >= terrainVerts.Length || idx1 >= terrainVerts.Length) continue;

                    Vector3 p0 = terrainVerts[idx0] + new Vector3(0, yOffset, 0);
                    Vector3 p1 = terrainVerts[idx1] + new Vector3(0, yOffset, 0);
                    AddLineSegment(verts, tris, p0, p1);
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            // URP-compatible transparent unlit material
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            Material mat = new Material(shader);
            mat.name = "GridLineRed";
            mat.color = lineColor;
            // Set transparent surface for URP/Unlit
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1); // Transparent
                mat.SetFloat("_Blend", 0);   // Alpha blend
            }
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void AddLineSegment(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<int> tris, Vector3 p0, Vector3 p1)
        {
            Vector3 dir = (p1 - p0).normalized;
            Vector3 normal = Vector3.up; // Lines face up
            Vector3 side = Vector3.Cross(dir, normal).normalized * lineThickness;

            int baseIdx = verts.Count;
            verts.Add(p0 - side);
            verts.Add(p0 + side);
            verts.Add(p1 + side);
            verts.Add(p1 - side);

            tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 3);
        }

        public void SetVisible(bool visible)
        {
            if (overlayGO != null) overlayGO.SetActive(visible);
        }

        public void Toggle()
        {
            if (overlayGO != null) overlayGO.SetActive(!overlayGO.activeSelf);
        }

        public bool IsVisible => overlayGO != null && overlayGO.activeSelf;

        public void Cleanup()
        {
            if (overlayGO != null) DestroyImmediate(overlayGO);
        }
    }
}
