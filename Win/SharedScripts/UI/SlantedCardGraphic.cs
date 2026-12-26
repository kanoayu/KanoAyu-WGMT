using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class SlantedCardGraphic : MaskableGraphic
    {
        public float SkewPixels = 22f;
        public Color BorderColor = new Color(0.18f, 0.78f, 1.0f, 0.85f);
        public float BorderThickness = 2.5f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 1f || r.height < 1f)
            {
                return;
            }

            float sk = Mathf.Clamp(SkewPixels, -r.width * 0.18f, r.width * 0.18f);

            Vector2 bl = new Vector2(r.xMin, r.yMin);
            Vector2 br = new Vector2(r.xMax - sk, r.yMin);
            Vector2 tr = new Vector2(r.xMax, r.yMax);
            Vector2 tl = new Vector2(r.xMin + sk, r.yMax);

            // Counter-clockwise winding for Unity UI forward facing
            AddQuad(vh, bl, br, tr, tl, color);

            if (BorderThickness > 0.1f && BorderColor.a > 0.01f)
            {
                AddEdge(vh, bl, tl, BorderThickness, BorderColor);
                AddEdge(vh, tl, tr, BorderThickness, BorderColor);
                AddEdge(vh, tr, br, BorderThickness, BorderColor);
                AddEdge(vh, br, bl, BorderThickness, BorderColor);
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.up);
            vh.AddVert(c, col, Vector2.one);
            vh.AddVert(d, col, Vector2.right);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddEdge(VertexHelper vh, Vector2 p0, Vector2 p1, float thick, Color32 col)
        {
            Vector2 dir = (p1 - p0).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x) * (thick * 0.5f);
            AddQuad(vh, p0 - n, p0 + n, p1 + n, p1 - n, col);
        }
    }
}
