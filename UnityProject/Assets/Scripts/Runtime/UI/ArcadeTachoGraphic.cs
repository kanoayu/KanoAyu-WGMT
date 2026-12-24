using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class ArcadeTachoGraphic : MaskableGraphic
    {
        public float RpmNormalized = 0.25f;
        public float BoostBar = 0.5f;

        private const float StartDeg = 215f;
        private const float SweepDeg = 250f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.45f;

            // Dark metallic dial backdrop circle
            AddDisc(vh, center, radius * 1.04f, new Color32(10, 14, 24, 225), 36);
            AddArc(vh, center, radius * 0.96f, radius * 1.02f, StartDeg, StartDeg - SweepDeg, new Color32(45, 70, 115, 190), 36);

            // Redline zone (last 20%)
            float redStart = StartDeg - SweepDeg * 0.80f;
            float redEnd = StartDeg - SweepDeg;
            AddArc(vh, center, radius * 0.82f, radius * 0.93f, redStart, redEnd, new Color32(255, 42, 62, 235), 14);

            // Active glowing RPM sweep arc
            float clampedRpm = Mathf.Clamp01(RpmNormalized);
            float activeEnd = StartDeg - SweepDeg * clampedRpm;
            Color32 arcCol = clampedRpm > 0.82f ? new Color32(255, 58, 72, 245) : new Color32(46, 208, 255, 240);
            AddArc(vh, center, radius * 0.83f, radius * 0.92f, StartDeg, activeEnd, arcCol, 28);

            // Turbo boost arc nested along inner ring
            float boostNorm = Mathf.Clamp01((BoostBar + 0.8f) / 2.8f);
            float bEnd = StartDeg - 135f * boostNorm;
            AddArc(vh, center, radius * 0.68f, radius * 0.74f, StartDeg, bEnd, new Color32(255, 176, 40, 235), 20);

            // Tick marks every 10%
            for (int i = 0; i <= 10; i++)
            {
                float aDeg = StartDeg - SweepDeg * (i / 10f);
                float a = aDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Color32 tc = i >= 8 ? new Color32(255, 68, 82, 255) : new Color32(215, 235, 255, 235);
                AddLine(vh, center + dir * (radius * 0.76f), center + dir * (radius * 0.95f), i % 2 == 0 ? 3.5f : 2.0f, tc);
            }

            // Glowing needle
            float nRad = activeEnd * Mathf.Deg2Rad;
            Vector2 nDir = new Vector2(Mathf.Cos(nRad), Mathf.Sin(nRad));
            AddLine(vh, center - nDir * (radius * 0.14f), center + nDir * (radius * 0.90f), 4.5f, new Color32(255, 80, 62, 255));
            AddDisc(vh, center, radius * 0.11f, new Color32(28, 36, 52, 255), 14);
        }

        private static void AddDisc(VertexHelper vh, Vector2 c, float rad, Color32 col, int segs)
        {
            int ci = vh.currentVertCount;
            vh.AddVert(c, col, Vector2.zero);

            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, col, Vector2.zero);

                if (i > 0)
                {
                    vh.AddTriangle(ci, ci + i, ci + i + 1);
                }
            }
        }

        private static void AddArc(VertexHelper vh, Vector2 c, float rIn, float rOut, float startDeg, float endDeg, Color32 col, int segs)
        {
            int start = vh.currentVertCount;

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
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
