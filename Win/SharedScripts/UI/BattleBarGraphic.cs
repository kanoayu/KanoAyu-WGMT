using UnityEngine;
using UnityEngine.UI;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class BattleBarGraphic : MaskableGraphic
    {
        public float GapMeters = 0f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 mid = new Vector2(r.center.x, r.center.y);

            // Outer translucent frame
            AddRect(vh, r.xMin, r.yMin, r.xMax, r.yMax, new Color32(10, 14, 26, 200));
            AddRect(vh, r.xMin, r.yMin, r.xMax, r.yMin + 2f, new Color32(68, 206, 255, 190));

            float norm = Mathf.Clamp(GapMeters / 160f, -1f, 1f);
            float halfW = r.width * 0.48f;

            if (norm >= 0f)
            {
                AddRect(vh, mid.x, r.yMin + 5f, mid.x + halfW * norm, r.yMax - 5f, new Color32(42, 212, 255, 240));
            }
            else
            {
                AddRect(vh, mid.x + halfW * norm, r.yMin + 5f, mid.x, r.yMax - 5f, new Color32(255, 72, 92, 240));
            }

            // Center marker tick
            AddRect(vh, mid.x - 2f, r.yMin, mid.x + 2f, r.yMax, new Color32(255, 255, 255, 255));
        }

        private static void AddRect(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector2(x0, y0), col, Vector2.zero);
            vh.AddVert(new Vector2(x0, y1), col, Vector2.zero);
            vh.AddVert(new Vector2(x1, y1), col, Vector2.zero);
            vh.AddVert(new Vector2(x1, y0), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
