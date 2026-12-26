using System;
using System.Collections.Generic;
using UnityEngine;

namespace KanoAyuWGMT.World
{
    public struct SplinePointData
    {
        public Vector3 Position;
        public float BankAngleDeg;
        public float RoadWidth;
        public bool IsTunnel;
        public bool IsBridge;

        public SplinePointData(Vector3 pos, float bankDeg, float width, bool tunnel = false, bool bridge = false)
        {
            Position = pos;
            BankAngleDeg = bankDeg;
            RoadWidth = width;
            IsTunnel = tunnel;
            IsBridge = bridge;
        }
    }

    public struct SplineSample
    {
        public Vector3 Position;
        public Vector3 Forward;
        public Vector3 Right;
        public Vector3 Up;
        public float RoadWidth;
        public float BankAngleDeg;
        public float Distance;
        public float Curvature;
        public float SignedCurvature;
        public bool IsTunnel;
        public bool IsBridge;
    }

    public class HighwaySpline
    {
        private readonly List<SplineSample> _samples = new List<SplineSample>();

        public float TotalLength { get; private set; }
        public IReadOnlyList<SplineSample> Samples => _samples;

        public HighwaySpline(IList<SplinePointData> controlPoints, int subdivisionsPerSeg = 18)
        {
            int count = controlPoints.Count;

            if (count < 4)
            {
                throw new ArgumentException("HighwaySpline requires at least 4 control points.");
            }

            List<Vector3> rawPos = new List<Vector3>(count * subdivisionsPerSeg);
            List<float> rawBank = new List<float>(count * subdivisionsPerSeg);
            List<float> rawWidth = new List<float>(count * subdivisionsPerSeg);
            List<bool> rawTunnel = new List<bool>(count * subdivisionsPerSeg);
            List<bool> rawBridge = new List<bool>(count * subdivisionsPerSeg);

            for (int i = 0; i < count; i++)
            {
                SplinePointData p0 = controlPoints[(i - 1 + count) % count];
                SplinePointData p1 = controlPoints[i];
                SplinePointData p2 = controlPoints[(i + 1) % count];
                SplinePointData p3 = controlPoints[(i + 2) % count];

                for (int s = 0; s < subdivisionsPerSeg; s++)
                {
                    float t = s / (float)subdivisionsPerSeg;
                    rawPos.Add(CatmullRom(p0.Position, p1.Position, p2.Position, p3.Position, t));
                    rawBank.Add(Mathf.Lerp(p1.BankAngleDeg, p2.BankAngleDeg, t));
                    rawWidth.Add(Mathf.Lerp(p1.RoadWidth, p2.RoadWidth, t));
                    rawTunnel.Add(t < 0.5f ? p1.IsTunnel : p2.IsTunnel);
                    rawBridge.Add(t < 0.5f ? p1.IsBridge : p2.IsBridge);
                }
            }

            float dist = 0.0f;
            int n = rawPos.Count;

            for (int i = 0; i < n; i++)
            {
                Vector3 curr = rawPos[i];
                Vector3 next = rawPos[(i + 1) % n];
                Vector3 prev = rawPos[(i - 1 + n) % n];

                if (i > 0)
                {
                    dist += Vector3.Distance(prev, curr);
                }

                Vector3 fwd = (next - prev).normalized;
                Vector3 flatRight = Vector3.Cross(Vector3.up, fwd).normalized;
                Quaternion bankRot = Quaternion.AngleAxis(rawBank[i], fwd);
                Vector3 right = (bankRot * flatRight).normalized;
                Vector3 up = Vector3.Cross(fwd, right).normalized;

                Vector3 fPrev = (curr - prev).normalized;
                Vector3 fNext = (next - curr).normalized;
                float stepDist = Mathf.Max(0.5f, Vector3.Distance(prev, next));
                float curv = Vector3.Angle(fPrev, fNext) / stepDist;
                float signedCurv = Vector3.SignedAngle(fPrev, fNext, Vector3.up) / stepDist;

                _samples.Add(new SplineSample
                {
                    Position = curr,
                    Forward = fwd,
                    Right = right,
                    Up = up,
                    RoadWidth = rawWidth[i],
                    BankAngleDeg = rawBank[i],
                    Distance = dist,
                    Curvature = curv,
                    SignedCurvature = signedCurv,
                    IsTunnel = rawTunnel[i],
                    IsBridge = rawBridge[i]
                });
            }

            TotalLength = dist + Vector3.Distance(rawPos[n - 1], rawPos[0]);
        }

        public SplineSample SampleAtDistance(float distance)
        {
            float wrapped = WrapDistance(distance);
            int low = 0;
            int high = _samples.Count - 1;

            while (low < high)
            {
                int mid = (low + high + 1) >> 1;

                if (_samples[mid].Distance <= wrapped)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }

            SplineSample a = _samples[low];
            SplineSample b = _samples[(low + 1) % _samples.Count];
            float segLen = b.Distance > a.Distance ? (b.Distance - a.Distance) : (TotalLength - a.Distance);
            float t = segLen > 0.001f ? Mathf.Clamp01((wrapped - a.Distance) / segLen) : 0.0f;

            Vector3 pos = HermitePos(a.Position, a.Forward * segLen, b.Position, b.Forward * segLen, t);
            Vector3 fwd = Vector3.Slerp(a.Forward, b.Forward, t).normalized;
            Vector3 up = Vector3.Slerp(a.Up, b.Up, t).normalized;
            Vector3 right = Vector3.Cross(up, fwd).normalized;

            return new SplineSample
            {
                Position = pos,
                Forward = fwd,
                Right = right,
                Up = up,
                RoadWidth = Mathf.Lerp(a.RoadWidth, b.RoadWidth, t),
                BankAngleDeg = Mathf.Lerp(a.BankAngleDeg, b.BankAngleDeg, t),
                Distance = wrapped,
                Curvature = Mathf.Lerp(a.Curvature, b.Curvature, t),
                SignedCurvature = Mathf.Lerp(a.SignedCurvature, b.SignedCurvature, t),
                IsTunnel = a.IsTunnel,
                IsBridge = a.IsBridge
            };
        }

        public float ProjectWorldPos(Vector3 worldPos, float hintDistance, out float lateralOffset)
        {
            return ProjectWorldPos(worldPos, hintDistance, out lateralOffset, out _);
        }

        public float ProjectWorldPos(Vector3 worldPos, float hintDistance, out float lateralOffset, out float alongOffset)
        {
            int count = _samples.Count;
            int bestIdx = 0;
            float bestSq = float.MaxValue;
            int stride = 2;

            if (hintDistance >= 0.0f)
            {
                SplineSample hintSample = SampleAtDistance(hintDistance);
                int centerIdx = FindApproxIndex(hintSample.Distance);
                int window = 28;

                for (int k = -window; k <= window; k++)
                {
                    int idx = (centerIdx + k + count) % count;
                    float sq = (worldPos - _samples[idx].Position).sqrMagnitude;

                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestIdx = idx;
                    }
                }
            }
            else
            {
                for (int i = 0; i < count; i += stride)
                {
                    float sq = (worldPos - _samples[i].Position).sqrMagnitude;

                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestIdx = i;
                    }
                }
            }

            SplineSample best = _samples[bestIdx];
            Vector3 delta = worldPos - best.Position;
            alongOffset = Vector3.Dot(delta, best.Forward);
            lateralOffset = Vector3.Dot(delta, best.Right);
            return WrapDistance(best.Distance + alongOffset);
        }

        public float WrapDistance(float dist)
        {
            if (TotalLength <= 0.01f)
            {
                return 0.0f;
            }

            float r = dist % TotalLength;
            return r < 0.0f ? r + TotalLength : r;
        }

        private int FindApproxIndex(float distance)
        {
            float ratio = Mathf.Clamp01(distance / Mathf.Max(1.0f, TotalLength));
            return Mathf.Clamp(Mathf.RoundToInt(ratio * (_samples.Count - 1)), 0, _samples.Count - 1);
        }

        private static Vector3 HermitePos(Vector3 p0, Vector3 m0, Vector3 p1, Vector3 m1, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = t3 - 2f * t2 + t;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = t3 - t2;
            return h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2.0f * p1) +
                (-p0 + p2) * t +
                (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * t2 +
                (-p0 + 3.0f * p1 - 3.0f * p2 + p3) * t3
            );
        }
    }
}
