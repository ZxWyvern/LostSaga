using System;
using UnityEngine;

namespace PaperGrass
{
    /// <summary>
    /// Grows a field of grass blades: either the exact layout of the Godot demo, or an even random scatter
    /// over a rectangle on the local XZ plane.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GrassField : MonoBehaviour
    {
        [Tooltip("Optional baked layout (x, y, z in Godot space and accent kind, as floats). Leave empty to scatter blades.")]
        [SerializeField] private TextAsset _layout;
        [SerializeField] private Vector2 _bladeSize = new Vector2(0.2f, 0.3f);

        [Header("Scatter (only without a layout)")]
        [SerializeField] private Vector2 _area = new Vector2(10f, 10f);
        [Tooltip("Blades per square metre. The original uses 48.")]
        [SerializeField, Range(1f, 120f)] private float _density = 48f;
        [SerializeField, Range(0f, 0.05f)] private float _brightAccents = 0.004f;
        [SerializeField, Range(0f, 0.05f)] private float _darkAccents = 0.004f;
        [SerializeField] private int _seed = 1;
        [Tooltip("Local direction towards the camera. Far blades are drawn first, so paper shadows and soft borders layer correctly. Zero = unsorted.")]
        [SerializeField] private Vector3 _towardsCamera = Vector3.zero;

        [Header("Soft Border")]
        [Tooltip("Width in metres over which grass turns into paper, at the -x, +x, -z and +z side. 0 = hard edge.")]
        [SerializeField] private Vector4 _edgeFade = Vector4.zero;
        [Tooltip("Optional Unity plane under the grass. It is sized to the area and fades the same way.")]
        [SerializeField] private Renderer _ground;

        private static readonly int FieldHalfSizeId = Shader.PropertyToID("_FieldHalfSize");
        private static readonly int EdgeFadeId = Shader.PropertyToID("_EdgeFade");

        private Mesh _mesh;

        public int BladeCount => _mesh != null ? _mesh.vertexCount / 4 : 0;

        private void OnEnable()
        {
            Rebuild();
        }

        private void OnDisable()
        {
            Release();
        }

        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            Release();
            Vector3[] origins;
            byte[] accents;
            if (_layout != null)
            {
                ReadLayout(_layout.bytes, out origins, out accents);
            }
            else
            {
                Scatter(out origins, out accents);
            }

            if (_towardsCamera != Vector3.zero)
            {
                var distances = new float[origins.Length];
                for (int i = 0; i < origins.Length; i++)
                {
                    distances[i] = Vector3.Dot(origins[i], _towardsCamera);
                }

                Array.Sort((float[])distances.Clone(), accents);
                Array.Sort(distances, origins);
            }

            _mesh = GrassMeshBuilder.Build(origins, accents, _bladeSize);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            ApplyBorder();
        }

        private void OnValidate()
        {
            ApplyBorder();
        }

        private void ApplyBorder()
        {
            ApplyBorder(GetComponent<Renderer>());
            if (_ground != null)
            {
                _ground.transform.localScale = new Vector3(_area.x * 0.1f, 1f, _area.y * 0.1f);
                ApplyBorder(_ground);
            }
        }

        private void ApplyBorder(Renderer target)
        {
            // Read first: GrassPageFold keeps its own value in the same block.
            var properties = new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
            properties.SetVector(FieldHalfSizeId, _area * 0.5f);
            properties.SetVector(EdgeFadeId, _edgeFade);
            target.SetPropertyBlock(properties);
        }

        private void Release()
        {
            if (_mesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_mesh);
            }

            _mesh = null;
        }

        private static void ReadLayout(byte[] bytes, out Vector3[] origins, out byte[] accents)
        {
            const int Stride = 16;
            origins = new Vector3[bytes.Length / Stride];
            accents = new byte[origins.Length];
            for (int i = 0; i < origins.Length; i++)
            {
                int b = i * Stride;
                // Godot is right-handed, so z flips.
                origins[i] = new Vector3(
                    BitConverter.ToSingle(bytes, b), BitConverter.ToSingle(bytes, b + 4), -BitConverter.ToSingle(bytes, b + 8));
                accents[i] = (byte)BitConverter.ToSingle(bytes, b + 12);
            }
        }

        private void Scatter(out Vector3[] origins, out byte[] accents)
        {
            var random = new System.Random(_seed);
            origins = new Vector3[Mathf.Max(1, Mathf.RoundToInt(_area.x * _area.y * _density))];
            accents = new byte[origins.Length];
            for (int i = 0; i < origins.Length; i++)
            {
                origins[i] = new Vector3(
                    ((float)random.NextDouble() - 0.5f) * _area.x, 0f, ((float)random.NextDouble() - 0.5f) * _area.y);
                double pick = random.NextDouble();
                accents[i] = (byte)(pick < _brightAccents ? 1 : pick < _brightAccents + _darkAccents ? 2 : 0);
            }
        }
    }
}
