using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>A plain arrow head pointing down, drawn as a mesh so it needs no texture.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PointerArrowGraphic : MaskableGraphic
    {
        private const float OutlineWidth = 6f;
        private Color _outline = Color.black;

        public void SetColors(Color fill, Color outline)
        {
            color = fill;
            _outline = outline;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            AddArrow(vh, rect, _outline);
            var inner = new Rect(rect.x + OutlineWidth * 1.7f, rect.y + OutlineWidth * 1.9f,
                rect.width - OutlineWidth * 3.4f, rect.height - OutlineWidth * 2.9f);
            AddArrow(vh, inner, color);
        }

        private static void AddArrow(VertexHelper vh, Rect rect, Color32 fill)
        {
            int first = vh.currentVertCount;
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), fill, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), fill, Vector4.zero);
            vh.AddVert(new Vector3(rect.center.x, rect.yMin), fill, Vector4.zero);
            vh.AddTriangle(first, first + 1, first + 2);
        }
    }
}
