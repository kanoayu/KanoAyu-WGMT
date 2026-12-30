using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KanoAyuWGMT.Vehicle;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class MinimapGraphic : MaskableGraphic
    {
        private HighwaySpline _spline;
        private float _playerDist;
        private float _playerLateral;
        private float _playerYawDeg;
        private float _rivalDist;
        private float _rivalLateral;
        private bool _hasRival;

        public void SetCourse(HighwaySpline spline)
        {
            _spline = spline;
            SetVerticesDirty();
        }

        public void UpdateMarkers(
            float playerDist,
            float playerLateral,
            float playerYawDeg,
            float rivalDist,
            float rivalLateral,
            bool hasRival)
        {
            _playerDist = playerDist;
            _playerLateral = playerLateral;
            _playerYawDeg = playerYawDeg;
            _rivalDist = rivalDist;
            _rivalLateral = rivalLateral;
            _hasRival = hasRival;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;

            AddBox(vh, r.center, r.size, new Color32(10, 14, 24, 190));

            if (_spline == null || _spline.TotalLength < 10f)
            {
                AddFrame(vh, r, 2.2f, new Color32(198, 210, 224, 215));
                return;
            }

            // Anchor radar to road tangent at player distance so steering/drifting never spins the map
            SplineSample sp0 = _spline.SampleAtDistance(_playerDist);
            Vector2 origin = new Vector2(r.center.x, r.yMin + r.height * 0.16f);
            float scale = r.height / 790f;
            Vector2 fwd2 = new Vector2(sp0.Forward.x, sp0.Forward.z);
            if (fwd2.sqrMagnitude < 0.001f) fwd2 = Vector2.up;
            fwd2.Normalize();
            Vector2 right2 = new Vector2(fwd2.y, -fwd2.x);

            // Sample -110m .. +680m road ribbon (clipped cleanly by RectMask2D on GameObject)
            const int segs = 40;
            Vector2[] pts = new Vector2[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float dOff = Mathf.Lerp(-110f, 680f, i / (float)segs);
                SplineSample s = _spline.SampleAtDistance(_playerDist + dOff);
                pts[i] = ToRadar(s.Position, sp0.Position, right2, fwd2, origin, scale);
            }

            // Two-layer highway ribbon: bright barrier edge + slate asphalt interior
            Color32 edgeCol = new Color32(236, 242, 250, 238);
            Color32 roadCol = new Color32(48, 56, 72, 232);
            for (int i = 0; i < segs; i++)
            {
                AddLine(vh, pts[i], pts[i + 1], 8.6f, edgeCol);
            }
            for (int i = 0; i < segs; i++)
            {
                AddLine(vh, pts[i], pts[i + 1], 4.8f, roadCol);
            }

            // Nearby traffic vehicles plotted accurately on their lanes
            IReadOnlyList<TrafficCarState> traffic = TrafficSpawner.Instance?.Cars;
            if (traffic != null)
            {
                float totalLen = _spline.TotalLength;
                for (int i = 0; i < traffic.Count; i++)
                {
                    TrafficCarState c = traffic[i];
                    if (!c.IsActive) continue;

                    float rel = WrapRelative(c.Distance - _playerDist, totalLen);
                    if (rel < -95f || rel > 660f) continue;

                    SplineSample ts = _spline.SampleAtDistance(c.Distance);
                    Vector3 worldPos = ts.Position + ts.Right * c.LateralOffset;
                    Vector2 tp = ToRadar(worldPos, sp0.Position, right2, fwd2, origin, scale);
                    Color32 tc = c.IsTruck ? new Color32(255, 198, 42, 235) : new Color32(92, 210, 255, 220);
                    AddBox(vh, tp, new Vector2(4.4f, 4.4f), tc);
                }
            }

            // Rival marker (bright pink/crimson triangle clamped inside radar border)
            if (_hasRival)
            {
                SplineSample rs = _spline.SampleAtDistance(_rivalDist);
                Vector3 rivalWorld = rs.Position + rs.Right * _rivalLateral;
                Vector2 rp = ToRadar(rivalWorld, sp0.Position, right2, fwd2, origin, scale);
                rp.x = Mathf.Clamp(rp.x, r.xMin + 9f, r.xMax - 9f);
                rp.y = Mathf.Clamp(rp.y, r.yMin + 9f, r.yMax - 9f);
                AddTriangleMarker(vh, rp, 7.6f, 0f, new Color32(255, 62, 118, 255));
            }

            // Player yellow arrow offset across lane width and rotated by yaw drift angle
            Vector2 playerPt = origin + new Vector2(_playerLateral * scale * 2.2f, 0f);
            AddTriangleMarker(vh, playerPt, 8.2f, -_playerYawDeg, new Color32(255, 228, 42, 255));

            // Frame drawn last so crisp metallic border overlays clipped road ends
            AddFrame(vh, r, 2.4f, new Color32(198, 210, 224, 235));
        }

        private static float WrapRelative(float delta, float totalLen)
        {
            if (totalLen <= 1f) return delta;
            if (delta > totalLen * 0.5f) delta -= totalLen;
            if (delta < -totalLen * 0.5f) delta += totalLen;
            return delta;
        }

        private static Vector2 ToRadar(Vector3 world, Vector3 center, Vector2 right2, Vector2 fwd2, Vector2 origin, float scale)
        {
            Vector2 delta = new Vector2(world.x - center.x, world.z - center.z);
            return origin + new Vector2(Vector2.Dot(delta, right2), Vector2.Dot(delta, fwd2)) * scale;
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
            AddLine(vh, new Vector2(r.xMin, r.yMin + t * 0.5f), new Vector2(r.xMax, r.yMin + t * 0.5f), t, col);
            AddLine(vh, new Vector2(r.xMax - t * 0.5f, r.yMin), new Vector2(r.xMax - t * 0.5f, r.yMax), t, col);
            AddLine(vh, new Vector2(r.xMax, r.yMax - t * 0.5f), new Vector2(r.xMin, r.yMax - t * 0.5f), t, col);
            AddLine(vh, new Vector2(r.xMin + t * 0.5f, r.yMax), new Vector2(r.xMin + t * 0.5f, r.yMin), t, col);
        }

        private static void AddTriangleMarker(VertexHelper vh, Vector2 c, float s, float deg, Color32 col)
        {
            float rad = deg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            Vector2 v0 = c + Rotate(new Vector2(0f, s * 1.15f), cs, sn);
            Vector2 v1 = c + Rotate(new Vector2(-s * 0.78f, -s * 0.85f), cs, sn);
            Vector2 v2 = c + Rotate(new Vector2(s * 0.78f, -s * 0.85f), cs, sn);
            int idx = vh.currentVertCount;
            vh.AddVert(v0, col, Vector2.zero);
            vh.AddVert(v1, col, Vector2.zero);
            vh.AddVert(v2, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private static Vector2 Rotate(Vector2 v, float cs, float sn)
        {
            return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
        }

        private static void AddLine(VertexHelper vh, Vector2 p0, Vector2 p1, float thick, Color32 col)
        {
            Vector2 d = p1 - p0;
            if (d.sqrMagnitude < 0.0001f) return;
            d.Normalize();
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
