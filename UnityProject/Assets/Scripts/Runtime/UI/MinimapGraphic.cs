using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class MinimapGraphic : MaskableGraphic
    {
        private HighwaySpline _spline;
        private Vector3 _playerPos;
        private Vector3 _rivalPos;
        private bool _hasRival;

        public void SetCourse(HighwaySpline spline)
        {
            _spline = spline;
            SetVerticesDirty();
        }

        public void UpdateMarkers(Vector3 playerPos, Vector3 rivalPos, bool hasRival)
        {
            _playerPos = playerPos;
            _rivalPos = rivalPos;
            _hasRival = hasRival;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_spline == null || _spline.Samples.Count < 4)
            {
                return;
            }

            Rect r = rectTransform.rect;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            IReadOnlyList<SplineSample> samples = _spline.Samples;

            for (int i = 0; i < samples.Count; i += 2)
            {
                Vector3 p = samples[i].Position;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }

            float span = Mathf.Max(100f, Mathf.Max(maxX - minX, maxZ - minZ));
            float scale = Mathf.Min(r.width, r.height) * 0.80f / span;
            Vector2 mid = r.center;
            Vector2 worldMid = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);

            int step = Mathf.Max(1, samples.Count / 64);

            for (int i = 0; i < samples.Count; i += step)
            {
                Vector3 a = samples[i].Position;
                Vector3 b = samples[(i + step) % samples.Count].Position;
                Vector2 pa = mid + (new Vector2(a.x, a.z) - worldMid) * scale;
                Vector2 pb = mid + (new Vector2(b.x, b.z) - worldMid) * scale;
                AddLine(vh, pa, pb, 4.0f, new Color32(72, 198, 255, 200));
            }

            if (_hasRival)
            {
                Vector2 rp = mid + (new Vector2(_rivalPos.x, _rivalPos.z) - worldMid) * scale;
                AddDot(vh, rp, 6.5f, new Color32(255, 76, 98, 255));
            }

            Vector2 pp = mid + (new Vector2(_playerPos.x, _playerPos.z) - worldMid) * scale;
            AddDot(vh, pp, 7.5f, new Color32(255, 232, 64, 255));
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

        private static void AddDot(VertexHelper vh, Vector2 c, float rad, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector2(c.x - rad, c.y - rad), col, Vector2.zero);
            vh.AddVert(new Vector2(c.x - rad, c.y + rad), col, Vector2.zero);
            vh.AddVert(new Vector2(c.x + rad, c.y + rad), col, Vector2.zero);
            vh.AddVert(new Vector2(c.x + rad, c.y - rad), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
