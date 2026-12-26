using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class WmmtShiftGateGraphic : MaskableGraphic
    {
        public int ActiveGear = 1;
        public bool IsReverse;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width;
            float h = r.height;
            Vector2 origin = new Vector2(r.xMin, r.yMin);

            // Metallic brushed H-pattern gate slots (1-3-5 top, 2-4-6-R bottom)
            Color32 chromeOuter = new Color32(196, 206, 222, 235);
            Color32 slotDark = new Color32(18, 24, 34, 245);

            float x1 = origin.x + w * 0.22f;
            float x2 = origin.x + w * 0.50f;
            float x3 = origin.x + w * 0.78f;
            float yTop = origin.y + h * 0.76f;
            float yMid = origin.y + h * 0.50f;
            float yBot = origin.y + h * 0.24f;

            // Horizontal neutral crossbar
            AddLine(vh, new Vector2(x1, yMid), new Vector2(x3, yMid), 11f, chromeOuter);
            AddLine(vh, new Vector2(x1, yMid), new Vector2(x3, yMid), 6f, slotDark);

            // Three vertical H-gate stalks (1-2, 3-4, 5-6)
            foreach (float gx in new[] { x1, x2, x3 })
            {
                AddLine(vh, new Vector2(gx, yTop), new Vector2(gx, yBot), 11f, chromeOuter);
                AddLine(vh, new Vector2(gx, yTop), new Vector2(gx, yBot), 6f, slotDark);
            }

            // 6 Gear well discs + active glowing cyan WMMT selector ring
            float nodeR = Mathf.Min(w, h) * 0.14f;
            (int gear, Vector2 pos)[] nodes =
            {
                (1, new Vector2(x1, yTop)),
                (3, new Vector2(x2, yTop)),
                (5, new Vector2(x3, yTop)),
                (2, new Vector2(x1, yBot)),
                (4, new Vector2(x2, yBot)),
                (6, new Vector2(x3, yBot)),
            };

            foreach ((int gear, Vector2 pos) in nodes)
            {
                bool active = !IsReverse && ActiveGear == gear;
                AddDisc(vh, pos, nodeR * 1.12f, active ? new Color32(118, 226, 255, 255) : chromeOuter, 18);
                AddDisc(vh, pos, nodeR * 0.88f, active ? new Color32(28, 152, 245, 255) : new Color32(22, 28, 40, 245), 18);

                if (active)
                {
                    AddRing(vh, pos, nodeR * 1.25f, nodeR * 1.48f, new Color32(80, 212, 255, 190), 20);
                }
            }
        }

        private static void AddDisc(VertexHelper vh, Vector2 c, float rad, Color32 col, int segs)
        {
            int ci = vh.currentVertCount;
            vh.AddVert(c, col, Vector2.zero);

            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, col, Vector2.zero);
                if (i > 0) vh.AddTriangle(ci, ci + i, ci + i + 1);
            }
        }

        private static void AddRing(VertexHelper vh, Vector2 c, float rIn, float rOut, Color32 col, int segs)
        {
            int start = vh.currentVertCount;

            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(c + dir * rIn, col, Vector2.zero);
                vh.AddVert(c + dir * rOut, col, Vector2.zero);

                if (i > 0)
                {
                    int b = start + (i - 1) * 2;
                    vh.AddTriangle(b, b + 1, b + 3);
                    vh.AddTriangle(b, b + 3, b + 2);
                }
            }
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
