using System.Collections.Generic;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// A paper sheet hinged on the book spine that bends while it turns, shaped by <see cref="PageCurl"/>.
    /// Rests exactly on the paper of the book, down into the fold at the spine.
    /// Lies along local +Z on the right page; rotating around local X carries it over to the left page.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BendingPageSheet : MonoBehaviour
    {
        private const int AlongSegments = PageTurnShaderState.PointCount - 1;
        private const int AcrossSegments = 10;
        private const int Row = AcrossSegments + 1;
        private const int PerSide = (AlongSegments + 1) * Row;
        // Above 1 / (2 * PI) parts of the sheet would move backwards.
        private const float MaxCurl = 0.155f;
        /// <summary>Just enough to stay above the paper without flickering.</summary>
        private const float Clearance = 0.03f;

        [Tooltip("X = page width across the spine axis, Y = length from spine to free edge.")]
        [SerializeField] private Vector2 _size = new Vector2(29.15f, 25.2f);
        [SerializeField, Range(0f, MaxCurl)] private float _curl = 0.145f;
        [Tooltip("How far the corner near the camera goes ahead of the far one.")]
        [SerializeField, Range(0f, 0.2f)] private float _twist = 0.09f;
        [Tooltip("Flutter of the paper in the air.")]
        [SerializeField, Range(0f, 0.05f)] private float _ripple = 0.014f;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector3[] _normals;
        private readonly float[] _rightAngles = new float[AlongSegments];
        private readonly float[] _leftAngles = new float[AlongSegments];
        private readonly Vector4[] _farPoints = new Vector4[AlongSegments + 1];
        private readonly Vector4[] _nearPoints = new Vector4[AlongSegments + 1];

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

        /// <summary>Binds the sheet into the fold of the book and learns the shape of both pages.</summary>
        public void BindTo(Collider paper)
        {
            Vector3 hinge = transform.position;
            hinge.y = GetHeight(paper, hinge, hinge.y) + Clearance;
            transform.position = hinge;
            Measure(paper, hinge, 1f, _rightAngles);
            Measure(paper, hinge, -1f, _leftAngles);
        }

        private void Measure(Collider paper, Vector3 hinge, float side, float[] angles)
        {
            float segmentLength = _size.y / AlongSegments;
            Vector3 point = hinge;
            for (int i = 0; i < AlongSegments; i++)
            {
                Vector3 next = point + Vector3.forward * (side * segmentLength);
                next.y = GetHeight(paper, next, point.y - Clearance) + Clearance;
                Vector3 step = (next - point).normalized * segmentLength;
                float rise = Mathf.Atan2(step.y, Mathf.Abs(step.z)) * Mathf.Rad2Deg;
                angles[i] = side > 0f ? -rise : rise - 180f;
                point += step;
            }
        }

        private static float GetHeight(Collider paper, Vector3 position, float fallback)
        {
            const float Above = 20f;
            var ray = new Ray(position + Vector3.up * Above, Vector3.down);
            return paper.Raycast(ray, out RaycastHit hit, Above * 2f) ? hit.point.y : fallback;
        }

        /// <summary>Lets the content of both pages follow the sheet's current shape.</summary>
        /// <param name="direction">+1 when the right page lifts, -1 when the left page lifts.</param>
        public void ShareShape(int direction)
        {
            Vector3 origin = transform.position;
            for (int i = 0; i <= AlongSegments; i++)
            {
                _farPoints[i] = GetPoint(origin, i * Row, direction);
                _nearPoints[i] = GetPoint(origin, i * Row + AcrossSegments, direction);
            }

            PageTurnShaderState.SetSheet(direction, origin, _size, _farPoints, _nearPoints);
        }

        private Vector4 GetPoint(Vector3 origin, int vertex, int direction)
        {
            Vector3 point = origin + _vertices[vertex];
            Vector3 up = _normals[vertex] * direction;
            return new Vector4(point.z, point.y, up.z, up.y);
        }

        /// <summary>Poses the sheet: 0 = lying on the right page, 1 = lying on the left page.</summary>
        public void SetProgress(float progress)
        {
            EnsureMesh();

            var curl = new PageCurl(_curl, _twist, _ripple);
            float segmentLength = _size.y / AlongSegments;
            for (int x = 0; x < Row; x++)
            {
                float across = (float)x / AcrossSegments;
                var point = new Vector3((across - 0.5f) * _size.x, 0f, 0f);
                for (int i = 0; i <= AlongSegments; i++)
                {
                    int v = i * Row + x;
                    if (i > 0)
                    {
                        // Measured at the middle of the piece, so the length of the paper stays true.
                        float share = curl.GetShare(progress, (i - 0.5f) / AlongSegments, across);
                        float angle = Mathf.Lerp(_rightAngles[i - 1], _leftAngles[i - 1], share) * Mathf.Deg2Rad;
                        point += new Vector3(0f, -Mathf.Sin(angle), Mathf.Cos(angle)) * segmentLength;
                    }

                    _vertices[v] = _vertices[PerSide + v] = point;
                }
            }

            UpdateNormals();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }

        private void UpdateNormals()
        {
            for (int i = 0; i <= AlongSegments; i++)
            {
                int before = Mathf.Max(0, i - 1) * Row;
                int after = Mathf.Min(AlongSegments, i + 1) * Row;
                for (int x = 0; x < Row; x++)
                {
                    int v = i * Row + x;
                    Vector3 along = _vertices[after + x] - _vertices[before + x];
                    Vector3 across = _vertices[i * Row + Mathf.Min(AcrossSegments, x + 1)] - _vertices[i * Row + Mathf.Max(0, x - 1)];
                    Vector3 normal = Vector3.Cross(along, across).normalized;
                    _normals[v] = normal;
                    _normals[PerSide + v] = -normal;
                }
            }
        }

        private void EnsureMesh()
        {
            if (_mesh != null)
            {
                return;
            }

            _vertices = new Vector3[PerSide * 2];
            _normals = new Vector3[PerSide * 2];
            var uvs = new Vector2[PerSide * 2];
            var triangles = new List<int>(AlongSegments * AcrossSegments * 12);
            for (int i = 0; i <= AlongSegments; i++)
            {
                for (int x = 0; x < Row; x++)
                {
                    int v = i * Row + x;
                    uvs[v] = uvs[PerSide + v] = new Vector2((float)x / AcrossSegments, (float)i / AlongSegments);
                    if (i == AlongSegments || x == AcrossSegments)
                    {
                        continue;
                    }

                    int b = PerSide + v;
                    triangles.AddRange(new[] { v, v + Row, v + 1, v + 1, v + Row, v + Row + 1 });
                    triangles.AddRange(new[] { b, b + 1, b + Row, b + 1, b + Row + 1, b + Row });
                }
            }

            _mesh = new Mesh { name = "Bending Page Sheet" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.SetTriangles(triangles, 0);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
