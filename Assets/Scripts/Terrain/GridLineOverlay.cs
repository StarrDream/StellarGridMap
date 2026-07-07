using UnityEngine;
using UnityEngine.Rendering;

namespace GridMap.Terrain
{
    /// <summary>
    /// Thin red grid lines rendered as a separate mesh on top of terrain.
    /// Uses Hidden/Internal-Colored shader with ZTest Always so lines always
    /// appear above terrain regardless of depth. Lines follow terrain vertex heights.
    /// </summary>
    public class GridLineOverlay : MonoBehaviour
    {
        public Color lineColor = new Color(0.85f, 0.15f, 0.15f, 0.7f);
        public float lineHalfWidth = 0.025f;
        public float yOffset = 0.12f;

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

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            // Horizontal lines (along X for each Z row)
            for (int z = 0; z <= height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx0 = z * vertCountX + x;
                    int idx1 = z * vertCountX + x + 1;
                    if (idx0 >= terrainVerts.Length || idx1 >= terrainVerts.Length) continue;
                    Vector3 p0 = terrainVerts[idx0] + new Vector3(0, yOffset, 0);
                    Vector3 p1 = terrainVerts[idx1] + new Vector3(0, yOffset, 0);
                    AddLineQuad(verts, tris, p0, p1);
                }
            }

            // Vertical lines (along Z for each X column)
            for (int x = 0; x <= width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    int idx0 = z * vertCountX + x;
                    int idx1 = (z + 1) * vertCountX + x;
                    if (idx0 >= terrainVerts.Length || idx1 >= terrainVerts.Length) continue;
                    Vector3 p0 = terrainVerts[idx0] + new Vector3(0, yOffset, 0);
                    Vector3 p1 = terrainVerts[idx1] + new Vector3(0, yOffset, 0);
                    AddLineQuad(verts, tris, p0, p1);
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            // Hidden/Internal-Colored: supports vertex colors, ZTest, Cull control
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.name = "GridLineRed";
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.SetInt("_Cull", (int)CullMode.Off);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_ZTest", (int)CompareFunction.Always);
            mat.SetColor("_Color", lineColor);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>
        /// Add a thin quad (line segment) between p0 and p1.
        /// The quad is oriented to face upward so it's visible from the angled camera.
        /// </summary>
        private void AddLineQuad(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<int> tris, Vector3 p0, Vector3 p1)
        {
            Vector3 dir = (p1 - p0).normalized;
            // Perpendicular in the XZ plane for width
            Vector3 perp = Vector3.Cross(dir, Vector3.up).normalized * lineHalfWidth;
            // Also add slight vertical thickness so the line is visible from steep angles
            float yHalf = 0.02f;

            int baseIdx = verts.Count;
            // Build a thin box (6 quads, but we only need top-facing + two side-facing)
            // For simplicity: a thin flat quad + a small vertical strip
            // Flat quad (faces up)
            verts.Add(p0 - perp + new Vector3(0, yHalf, 0));
            verts.Add(p0 + perp + new Vector3(0, yHalf, 0));
            verts.Add(p1 + perp + new Vector3(0, yHalf, 0));
            verts.Add(p1 - perp + new Vector3(0, yHalf, 0));
            tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 3);
        }

        public void SetVisible(bool v)
        {
            if (overlayGO != null) overlayGO.SetActive(v);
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
