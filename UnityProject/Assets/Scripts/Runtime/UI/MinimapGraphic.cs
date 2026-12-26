using UnityEngine;
using UnityEngine.UI;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class MinimapGraphic : MaskableGraphic
    {
        private HighwaySpline _spline;
        private float _playerDist;
        private Vector3 _playerPos;
        private Vector3 _playerFwd = Vector3.forward;
        private Vector3 _rivalPos;
        private bool _hasRival;

        public void SetCourse(HighwaySpline spline)
        {
            _spline = spline;
            SetVerticesDirty();
        }

        public void UpdateMarkers(float playerDist, Vector3 playerPos, Vector3 playerFwd, Vector3 rivalPos, bool hasRival)
        {
            _playerDist = playerDist;
            _playerPos = playerPos;
            _playerFwd = playerFwd;
            _rivalPos = rivalPos;
            _hasRival = hasRival;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;

            // Translucent dark square radar frame (authentic WMMT forward-up road ribbon!)
            AddBox(vh, r.center, r.size, new Color32(10, 14, 24, 178));
            AddFrame(vh, r, 2.2f, new Color32(198, 210, 224, 215));

            if (_spline == null || _spline.TotalLength < 10f)
            {
                return;
            }

            Vector2 origin = new Vector2(r.center.x, r.yMin + r.height * 0.22f);
            float scale = r.height / 430f;
            Vector2 fwd2 = new Vector2(_playerFwd.x, _playerFwd.z);
            if (fwd2.sqrMagnitude < 0.001f) fwd2 = Vector2.up;
            fwd2.Normalize();
            Vector2 right2 = new Vector2(fwd2.y, -fwd2.x);

            // Sample local -70m .. +360m road ribbon rotated into player-forward-up space
            const int segs = 28;
            Vector2 prev = Vector2.zero;
            bool hasPrev = false;

            for (int i = 0; i <= segs; i++)
            {
                float dOff = Mathf.Lerp(-70f, 360f, i / (float)segs);
                SplineSample s = _spline.SampleAtDistance(_playerDist + dOff);
                Vector2 pt = ToRadar(s.Position, _playerPos, right2, fwd2, origin, scale);

                if (hasPrev && IsInside(pt, r) && IsInside(prev, r))
                {
                    AddLine(vh, prev, pt, 5.5f, new Color32(236, 242, 250, 232));
                }

                prev = pt;
                hasPrev = true;
            }

            // Rival marker (bright red/magenta diamond)
            if (_hasRival)
            {
                Vector2 rp = ToRadar(_rivalPos, _playerPos, right2, fwd2, origin, scale);
                rp.x = Mathf.Clamp(rp.x, r.xMin + 8f, r.xMax - 8f);
                rp.y = Mathf.Clamp(rp.y, r.yMin + 8f, r.yMax - 8f);
                AddTriangleMarker(vh, rp, 7.5f, new Color32(255, 62, 118, 255));
            }

            // Player yellow arrow ▲ anchored near bottom-center
            AddTriangleMarker(vh, origin, 8.5f, new Color32(255, 228, 42, 255));
        }

        private static Vector2 ToRadar(Vector3 world, Vector3 player, Vector2 right2, Vector2 fwd2, Vector2 origin, float scale)
        {
            Vector2 delta = new Vector2(world.x - player.x, world.z - player.z);
            return origin + new Vector2(Vector2.Dot(delta, right2), Vector2.Dot(delta, fwd2)) * scale;
        }

        private static bool IsInside(Vector2 p, Rect r)
        {
            return p.x >= r.xMin + 2f && p.x <= r.xMax - 2f && p.y >= r.yMin + 2f && p.y <= r.yMax - 2f;
        }

        private static void AddBox(VertexHelper vh, Vector2 c, Vector2 size, Color32 col)
        {
            Vector2 hs = size * 0.5f;
            int idx = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-hs.x, -hs.y), col, Vector2.zero);
            vh.AddVert(c + new Vector2(-hs.x, hs.y), col, Vector2.zero);
            vh.AddVert(c + new Vector2(hs.x, hs.y), col, Vector2.zero);
            vh.AddVert(c + new Vector2(hs.x, -hs.y), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddFrame(VertexHelper vh, Rect r, float t, Color32 col)
        {
            AddLine(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), t, col);
            AddLine(vh, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), t, col);
            AddLine(vh, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), t, col);
            AddLine(vh, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), t, col);
        }

        private static void AddTriangleMarker(VertexHelper vh, Vector2 c, float s, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(c + new Vector2(0f, s * 1.1f), col, Vector2.zero);
            vh.AddVert(c + new Vector2(-s * 0.78f, -s * 0.85f), col, Vector2.zero);
            vh.AddVert(c + new Vector2(s * 0.78f, -s * 0.85f), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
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
