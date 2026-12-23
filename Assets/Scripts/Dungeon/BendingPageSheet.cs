using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// A paper sheet hinged on the book spine that curls while it turns: the free edge lifts first and lands last.
    /// Lies along local +Z on the right page; rotating around local X carries it over to the left page.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BendingPageSheet : MonoBehaviour
    {
        private const int Segments = 24;
        // Above 1 / (2 * PI) parts of the sheet would briefly move backwards.
        private const float MaxCurl = 0.155f;

        [Tooltip("X = page width across the spine axis, Y = length from spine to free edge.")]
        [SerializeField] private Vector2 _size = new Vector2(29.15f, 25.2f);
        [SerializeField] private float _rightAngle = -4f;
        [SerializeField] private float _leftAngle = -180f;
        [SerializeField, Range(0f, MaxCurl)] private float _curl = 0.145f;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector3[] _normals;

        private void Awake()
        {
            EnsureMesh();
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        /// <summary>Poses the sheet: 0 = lying on the right page, 1 = lying on the left page.</summary>
        public void SetProgress(float progress)
        {
            EnsureMesh();

            float p = Mathf.Clamp01(progress);
            float curl = _curl * Mathf.Sin(p * Mathf.PI * 2f);
            float segmentLength = _size.y / Segments;
            float halfWidth = _size.x * 0.5f;
            int back = (Segments + 1) * 2;
            Vector3 point = Vector3.zero;

            for (int i = 0; i <= Segments; i++)
            {
                float along = (float)i / Segments;
                float angle = Mathf.Lerp(_rightAngle, _leftAngle, p + curl * (2f * along - 1f)) * Mathf.Deg2Rad;
                var direction = new Vector3(0f, -Mathf.Sin(angle), Mathf.Cos(angle));
                var normal = new Vector3(0f, direction.z, -direction.y);
                if (i > 0)
                {
                    point += direction * segmentLength;
                }

                int v = i * 2;
                _vertices[v] = _vertices[back + v] = point + Vector3.left * halfWidth;
                _vertices[v + 1] = _vertices[back + v + 1] = point + Vector3.right * halfWidth;
                _normals[v] = _normals[v + 1] = normal;
                _normals[back + v] = _normals[back + v + 1] = -normal;
            }

            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }

        private void EnsureMesh()
        {
            if (_mesh != null)
            {
                return;
            }

            int perSide = (Segments + 1) * 2;
            _vertices = new Vector3[perSide * 2];
            _normals = new Vector3[perSide * 2];
            var uvs = new Vector2[perSide * 2];
            var triangles = new int[Segments * 12];

            for (int i = 0; i <= Segments; i++)
            {
                float along = (float)i / Segments;
                int v = i * 2;
                uvs[v] = uvs[perSide + v] = new Vector2(0f, along);
                uvs[v + 1] = uvs[perSide + v + 1] = new Vector2(1f, along);
            }

            for (int i = 0; i < Segments; i++)
            {
                int v = i * 2;
                int b = perSide + v;
                int t = i * 12;
                int[] quad = { v, v + 2, v + 1, v + 1, v + 2, v + 3, b, b + 1, b + 2, b + 1, b + 3, b + 2 };
                quad.CopyTo(triangles, t);
            }

            _mesh = new Mesh { name = "Bending Page Sheet" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
