using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class TurnSignGraphic : MaskableGraphic
    {
        public float Curvature;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            if (Mathf.Abs(Curvature) < 0.0012f)
            {
                return;
            }

            Rect r = rectTransform.rect;
            bool isTight = Mathf.Abs(Curvature) > 0.0055f;
            float blink = isTight ? (Mathf.Sin(Time.unscaledTime * 11f) > 0f ? 1f : 0.72f) : 1f;
            Color32 bg = isTight
                ? new Color32((byte)(214 * blink), (byte)(34 * blink), (byte)(52 * blink), 245)
                : new Color32(14, 108, 224, 245);
            Color32 rim = new Color32(236, 242, 248, 250);
            Color32 arrowCol = new Color32(252, 253, 255, 255);

            // Outer metallic white sign border & colored inner face
            AddBox(vh, r.center, r.size, rim);
            AddBox(vh, r.center, new Vector2(r.width * 0.88f, r.height * 0.88f), bg);

            float dir = Curvature >= 0f ? 1f : -1f;
            Vector2 c = r.center;
            float w = r.width;
            float h = r.height;

            // Curved highway direction arrow shaft (smooth 8-segment arc sweeping left or right!)
            Vector2 p0 = c + new Vector2(-dir * w * 0.02f, -h * 0.31f);
            Vector2 pCtrl = c + new Vector2(-dir * w * 0.02f, h * 0.02f);
            Vector2 pEnd = c + new Vector2(dir * w * 0.19f, h * 0.19f);
            float shaftThick = Mathf.Min(w, h) * 0.155f;

            const int segs = 8;
            Vector2 prev = p0;
            Vector2 lastFwd = Vector2.up;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                float mt = 1f - t;
                Vector2 cur = mt * mt * p0 + 2f * mt * t * pCtrl + t * t * pEnd;
                AddLine(vh, prev, cur, shaftThick, arrowCol);
                lastFwd = (cur - prev).normalized;
                prev = cur;
            }

            // Bold arrowhead pointing into the curve
            Vector2 side = new Vector2(-lastFwd.y, lastFwd.x);
            float headLen = Mathf.Min(w, h) * 0.22f;
            float headHalfW = Mathf.Min(w, h) * 0.21f;
            Vector2 tip = pEnd + lastFwd * (headLen * 0.68f);
            Vector2 baseL = pEnd - lastFwd * (headLen * 0.24f) + side * headHalfW;
            Vector2 baseR = pEnd - lastFwd * (headLen * 0.24f) - side * headHalfW;
            int idx = vh.currentVertCount;
            vh.AddVert(tip, arrowCol, Vector2.zero);
            vh.AddVert(baseL, arrowCol, Vector2.zero);
            vh.AddVert(baseR, arrowCol, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private static void AddBox(VertexHelper vh, Vector2 center, Vector2 size, Color32 col)
        {
            Vector2 hs = size * 0.5f;
            int idx = vh.currentVertCount;
            vh.AddVert(center + new Vector2(-hs.x, -hs.y), col, Vector2.zero);
            vh.AddVert(center + new Vector2(-hs.x, hs.y), col, Vector2.zero);
            vh.AddVert(center + new Vector2(hs.x, hs.y), col, Vector2.zero);
            vh.AddVert(center + new Vector2(hs.x, -hs.y), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddLine(VertexHelper vh, Vector2 p0, Vector2 p1, float thick, Color32 col)
        {
            Vector2 d = (p1 - p0).normalized;
            Vector2 n = new Vector2(-d.y, d.x) * (thick * 0.5f);
            int idx = vh.currentVertCount;
            vh.AddVert(p0 - n, col, Vector2.zero);
            vh.AddVert(p0 + n, col, Vector2.zero);
            vh.AddVert(p1 + n, col, Vector2.zero);
            vh.AddVert(p1 - n, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
