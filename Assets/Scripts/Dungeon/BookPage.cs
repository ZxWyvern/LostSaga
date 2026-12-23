using System.Collections.Generic;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Content of one page spread. Everything placed below this object, such as terrain models and props, folds flat
    /// into the paper and pops up again with the page. While the page is turned away its content is squashed by the sheet.
    /// </summary>
    public sealed class BookPage : MonoBehaviour
    {
        private const float FlatScale = 0.001f;
        private static readonly int SideId = Shader.PropertyToID("_Side");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        [Tooltip("Optional grass. It shrinks by itself instead of being squashed.")]
        [SerializeField] private Transform _grassRoot;

        private readonly List<Transform> _stands = new List<Transform>();
        private readonly List<Collider> _colliders = new List<Collider>();
        private readonly List<Leaver> _leavers = new List<Leaver>();
        private bool _isPrepared;

        private void OnDestroy()
        {
            foreach (Leaver leaver in _leavers)
            {
                foreach (Material material in leaver.Leaving)
                {
                    Destroy(material);
                }
            }
        }

        /// <summary>Swaps props to a see-through material that follows the turning sheet, or back to their own.</summary>
        /// <param name="template">Material using the PaperPageFade shader.</param>
        /// <param name="spineZ">World position of the fold between the two pages.</param>
        public void SetLeaving(bool isLeaving, Material template, float spineZ)
        {
            Prepare();
            if (isLeaving && _leavers.Count == 0)
            {
                CreateLeavers(template, spineZ);
            }

            foreach (Leaver leaver in _leavers)
            {
                leaver.Renderer.sharedMaterials = isLeaving ? leaver.Leaving : leaver.Own;
            }
        }

        private void CreateLeavers(Material template, float spineZ)
        {
            // Sticking out over the fold by less than this still counts as lying on one page.
            const float Tolerance = 1f;
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                // The grass follows the sheet with its own shaders.
                if (_grassRoot != null && part.transform.IsChildOf(_grassRoot))
                {
                    continue;
                }

                float right = part.bounds.max.z - spineZ;
                float left = spineZ - part.bounds.min.z;
                float side = right > Tolerance && left > Tolerance ? 0f : right > left ? 1f : -1f;
                Material[] own = part.sharedMaterials;
                var leaving = new Material[own.Length];
                for (int i = 0; i < own.Length; i++)
                {
                    leaving[i] = CreateLeaving(template, own[i], side);
                }

                _leavers.Add(new Leaver { Renderer = part, Own = own, Leaving = leaving });
            }
        }

        private static Material CreateLeaving(Material template, Material own, float side)
        {
            var material = new Material(template);
            material.SetFloat(SideId, side);
            if (own == null)
            {
                return material;
            }

            int color = own.HasProperty(BaseColorId) ? BaseColorId : own.HasProperty(ColorId) ? ColorId : 0;
            if (color != 0)
            {
                material.SetColor(BaseColorId, own.GetColor(color));
            }

            int map = own.HasProperty(BaseMapId) ? BaseMapId : own.HasProperty(MainTexId) ? MainTexId : 0;
            if (map != 0)
            {
                material.SetTexture(BaseMapId, own.GetTexture(map));
                material.SetTextureScale(BaseMapId, own.GetTextureScale(map));
                material.SetTextureOffset(BaseMapId, own.GetTextureOffset(map));
            }

            return material;
        }

        /// <summary>0 = folded flat into the paper, 1 = standing up.</summary>
        public void SetHeight(float height)
        {
            Prepare();
            var scale = new Vector3(1f, Mathf.Max(FlatScale, height), 1f);
            foreach (Transform stand in _stands)
            {
                stand.localScale = scale;
            }

            // Nobody walks here while it moves, and squashing terrain colliders every frame is expensive.
            bool isStanding = Mathf.Approximately(height, 1f);
            foreach (Collider part in _colliders)
            {
                part.enabled = isStanding;
            }
        }

        private void Prepare()
        {
            if (_isPrepared)
            {
                return;
            }

            _isPrepared = true;
            foreach (Collider part in GetComponentsInChildren<Collider>(true))
            {
                if (part.enabled)
                {
                    _colliders.Add(part);
                }
            }

            var children = new List<Transform>();
            foreach (Transform child in transform)
            {
                children.Add(child);
            }

            foreach (Transform child in children)
            {
                // Squashed towards its lowest point, a part ends up inside the book.
                Vector3 foot = child == _grassRoot ? transform.position : GetFoot(child);
                Transform stand = new GameObject(child.name + "_Stand").transform;
                stand.SetParent(transform, false);
                stand.position = foot;
                child.SetParent(stand, true);
                _stands.Add(stand);
            }
        }

        /// <summary>Measured from the meshes, because renderers of inactive pages have no bounds yet.</summary>
        private static Vector3 GetFoot(Transform root)
        {
            Vector3 foot = root.position;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var side = new Vector3((corner & 1) * 2 - 1, (corner >> 1 & 1) * 2 - 1, (corner >> 2) * 2 - 1);
                    Vector3 point = filter.transform.TransformPoint(mesh.center + Vector3.Scale(mesh.extents, side));
                    foot.y = Mathf.Min(foot.y, point.y);
                }
            }

            return foot;
        }

        private sealed class Leaver
        {
            public Renderer Renderer;
            public Material[] Own;
            public Material[] Leaving;
        }
    }
}
