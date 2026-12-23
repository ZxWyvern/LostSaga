using UnityEngine;

namespace PaperGrass
{
    /// <summary>
    /// Sits between a pop-up page and its grass. The page folds by squashing its y scale; this cancels the squash so the
    /// grass stays on the (possibly tilted) paper, and shrinks or grows the grass patch by patch instead.
    /// </summary>
    [ExecuteAlways]
    public sealed class GrassPageFold : MonoBehaviour
    {
        private const float MinPageHeight = 0.001f;
        private static readonly int GrowId = Shader.PropertyToID("_Grow");

        private MaterialPropertyBlock _properties;
        private Renderer[] _renderers;
        private float _appliedHeight = -1f;

        private void OnEnable()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _appliedHeight = -1f;
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            float height = transform.parent != null ? Mathf.Max(MinPageHeight, transform.parent.localScale.y) : 1f;
            if (Mathf.Approximately(height, _appliedHeight))
            {
                return;
            }

            _appliedHeight = height;
            transform.localScale = new Vector3(1f, 1f / height, 1f);
            _properties ??= new MaterialPropertyBlock();
            foreach (Renderer target in _renderers)
            {
                target.GetPropertyBlock(_properties);
                _properties.SetFloat(GrowId, height <= MinPageHeight ? 0f : height);
                target.SetPropertyBlock(_properties);
            }
        }
    }
}
