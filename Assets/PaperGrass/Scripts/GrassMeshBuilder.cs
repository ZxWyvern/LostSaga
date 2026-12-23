using UnityEngine;
using UnityEngine.Rendering;

namespace PaperGrass
{
    /// <summary>
    /// Packs every blade into one mesh so the whole field is a single draw call that also works on WebGL.
    /// Each vertex carries the point its blade stands on; the shader turns the quad towards the camera.
    /// </summary>
    public static class GrassMeshBuilder
    {
        private const float GoldenRatio = 0.61803399f;

        /// <param name="origins">Blade positions in local space.</param>
        /// <param name="accents">0 = grass, 1 and 2 = accent plants, per blade.</param>
        /// <param name="bladeSize">Quad width and height, centred on the origin like in the original.</param>
        public static Mesh Build(Vector3[] origins, byte[] accents, Vector2 bladeSize)
        {
            int count = origins.Length;
            var vertices = new Vector3[count * 4];
            var corners = new Vector2[count * 4];
            var uvIds = new Vector3[count * 4];
            var indices = new int[count * 6];
            Vector2 half = bladeSize * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                float bladeId = accents[i] + Mathf.Repeat(i * GoldenRatio, 1f) * 0.99f;
                for (int c = 0; c < 4; c++)
                {
                    int x = c & 1;
                    int y = c >> 1;
                    vertices[v + c] = origins[i];
                    corners[v + c] = new Vector2(x == 0 ? -half.x : half.x, y == 0 ? -half.y : half.y);
                    uvIds[v + c] = new Vector3(x, 1 - y, bladeId);
                }

                int t = i * 6;
                indices[t] = v;
                indices[t + 1] = v + 2;
                indices[t + 2] = v + 1;
                indices[t + 3] = v + 1;
                indices[t + 4] = v + 2;
                indices[t + 5] = v + 3;
            }

            var mesh = new Mesh
            {
                name = "Grass Field",
                hideFlags = HideFlags.HideAndDontSave,
                indexFormat = count * 4 > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.vertices = vertices;
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, uvIds);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);

            Bounds bounds = GeometryUtility.CalculateBounds(origins, Matrix4x4.identity);
            bounds.Expand(bladeSize.magnitude * 4f);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
