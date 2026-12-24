using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Draws a flat white paper cut-out behind the character: every body part is flattened onto one upright plane
    /// at the character's position and repeated around a small circle to form the paper margin.
    /// It follows the current pose automatically and needs no extra camera or texture.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class PaperBackingView : MonoBehaviour
    {
        private const int Directions = 12;

        [SerializeField] private Camera _viewCamera;
        [SerializeField] private Material _paperMaterial;
        [SerializeField] private Material _edgeMaterial;
        [Tooltip("White margin around the body, in world units.")]
        [SerializeField, Range(0f, 0.4f)] private float _margin = 0.1f;
        [Tooltip("Thin darker line around the paper so it reads on a white page.")]
        [SerializeField, Range(0f, 0.1f)] private float _edgeWidth = 0.02f;

        private readonly Matrix4x4[] _matrices = new Matrix4x4[Directions];
        private MeshFilter[] _parts;

        private void Awake()
        {
            _parts = GetComponentsInChildren<MeshFilter>(true);
            if (_viewCamera == null || _paperMaterial == null || _edgeMaterial == null)
            {
                Debug.LogError("PaperBackingView is missing references.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            Transform cameraTransform = _viewCamera.transform;
            Vector3 planeNormal = cameraTransform.forward;
            planeNormal.y = 0f;
            if (planeNormal.sqrMagnitude < 0.0001f)
            {
                return;
            }

            planeNormal.Normalize();
            var plane = new Plane(planeNormal, transform.position);
            Vector3 right = Vector3.Cross(Vector3.up, planeNormal);

            foreach (MeshFilter part in _parts)
            {
                // Things Kimi is not holding yet are inactive.
                if (part.sharedMesh == null || !part.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 viewDirection = part.transform.position - cameraTransform.position;
                Matrix4x4 flattened = FlattenAlong(viewDirection, plane) * part.transform.localToWorldMatrix;
                Draw(part.sharedMesh, flattened, right, _margin, _paperMaterial);
                Draw(part.sharedMesh, flattened, right, _margin + _edgeWidth, _edgeMaterial);
            }
        }

        /// <summary>Projects points onto the plane along a direction, so the silhouette on screen does not change.</summary>
        private static Matrix4x4 FlattenAlong(Vector3 direction, Plane plane)
        {
            Vector3 n = plane.normal;
            Vector3 d = direction / Vector3.Dot(n, direction);
            Matrix4x4 m = Matrix4x4.identity;
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    m[row, column] -= d[row] * n[column];
                }

                m[row, 3] = -d[row] * plane.distance;
            }

            return m;
        }

        private void Draw(Mesh mesh, Matrix4x4 flattened, Vector3 right, float radius, Material material)
        {
            for (int i = 0; i < Directions; i++)
            {
                float angle = i * Mathf.PI * 2f / Directions;
                Vector3 offset = (right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * radius;
                _matrices[i] = Matrix4x4.Translate(offset) * flattened;
            }

            var renderParams = new RenderParams(material)
            {
                layer = gameObject.layer,
                worldBounds = new Bounds(transform.position + Vector3.up, Vector3.one * 5f)
            };
            Graphics.RenderMeshInstanced(renderParams, mesh, 0, _matrices);
        }
    }
}
