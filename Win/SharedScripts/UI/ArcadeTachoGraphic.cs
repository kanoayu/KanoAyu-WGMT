using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class ArcadeTachoGraphic : MaskableGraphic
    {
        public float RpmNormalized = 0.25f;
        public float BoostBar = 0.5f;

        public const float StartDeg = 225f;
        public const float SweepDeg = 270f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.46f;

            // Brushed metallic outer silver bezel ring (authentic WMMT analog dial!)
            AddDisc(vh, center, radius * 1.07f, new Color32(18, 22, 30, 240), 40);
            AddArc(vh, center, radius * 0.96f, radius * 1.06f, 0f, 360f, new Color32(198, 206, 218, 245), 40);
            AddArc(vh, center, radius * 0.93f, radius * 0.97f, 0f, 360f, new Color32(72, 82, 98, 255), 36);

            // Deep charcoal analog dial face
            AddDisc(vh, center, radius * 0.93f, new Color32(14, 17, 24, 242), 36);

            // Subtle inner white/silver gauge track & redline zone (7..9)
            float redStart = StartDeg - SweepDeg * (7f / 9f);
            float redEnd = StartDeg - SweepDeg;
            AddArc(vh, center, radius * 0.85f, radius * 0.90f, StartDeg, redStart, new Color32(210, 220, 232, 165), 24);
            AddArc(vh, center, radius * 0.84f, radius * 0.91f, redStart, redEnd, new Color32(242, 38, 48, 245), 14);

            // Companion boost pressure bar arc at lower center
            float boostNorm = Mathf.Clamp01((BoostBar + 0.8f) / 2.8f);
            AddArc(vh, center, radius * 0.44f, radius * 0.50f, 225f, 315f, new Color32(42, 52, 68, 220), 16);
            AddArc(vh, center, radius * 0.44f, radius * 0.50f, 225f, Mathf.Lerp(225f, 315f, boostNorm), new Color32(52, 204, 255, 245), 16);

            // Major (0..9) & minor half ticks
            for (int i = 0; i <= 18; i++)
            {
                bool major = (i % 2 == 0);
                float aDeg = StartDeg - SweepDeg * (i / 18f);
                float a = aDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool isRed = i >= 14;
                Color32 tc = isRed ? new Color32(255, 62, 68, 255) : new Color32(236, 242, 248, 250);
                float rIn = major ? radius * 0.72f : radius * 0.79f;
                AddLine(vh, center + dir * rIn, center + dir * (radius * 0.90f), major ? 3.2f : 1.6f, tc);
            }

            // Shift-up lamp near bottom-right when near redline
            float clampedRpm = Mathf.Clamp01(RpmNormalized);
            bool shiftFlash = clampedRpm > 0.87f && (Mathf.Sin(Time.unscaledTime * 22f) > -0.1f);
            AddDisc(vh, center + new Vector2(radius * 0.24f, -radius * 0.32f), radius * 0.08f, shiftFlash ? new Color32(255, 58, 42, 255) : new Color32(58, 26, 26, 220), 12);

            // Physical tapered analog pointer needle (white-hot core + red glow tip)
            float activeDeg = StartDeg - SweepDeg * clampedRpm;
            float nRad = activeDeg * Mathf.Deg2Rad;
            Vector2 nDir = new Vector2(Mathf.Cos(nRad), Mathf.Sin(nRad));
            AddLine(vh, center - nDir * (radius * 0.16f), center + nDir * (radius * 0.86f), 5.6f, new Color32(255, 56, 48, 210));
            AddLine(vh, center - nDir * (radius * 0.10f), center + nDir * (radius * 0.83f), 2.6f, new Color32(255, 248, 244, 255));

            // Metallic center hub cap
            AddDisc(vh, center, radius * 0.14f, new Color32(180, 190, 206, 255), 16);
            AddDisc(vh, center, radius * 0.09f, new Color32(28, 32, 42, 255), 14);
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
