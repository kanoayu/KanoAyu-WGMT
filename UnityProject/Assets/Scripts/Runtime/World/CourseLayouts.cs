using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.World
{
    public struct CourseDescriptor
    {
        public CourseId Id;
        public string DisplayName;
        public string Subtitle;
        public string SignCode;
        public float RaceLengthMeters;
        public int LaneCount;
        public string BgmTrack;
        public Color ThemeColor;
    }

    public static class CourseLayouts
    {
        public static CourseDescriptor GetInfo(CourseId id)
        {
            switch (id)
            {
                case CourseId.C1Inner:
                    return new CourseDescriptor
                    {
                        Id = CourseId.C1Inner,
                        DisplayName = "C1 都心環状線 内回り",
                        Subtitle = "TECHNICAL INNER LOOP / 銀座・霞が関・渋谷",
                        SignCode = "C1",
                        RaceLengthMeters = 3600.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(0.16f, 0.78f, 1.0f)
                    };
                case CourseId.C1Outer:
                    return new CourseDescriptor
                    {
                        Id = CourseId.C1Outer,
                        DisplayName = "C1 都心環状線 外回り",
                        Subtitle = "MIDNIGHT OUTER LOOP / 芝公園・汐留・江戸橋",
                        SignCode = "C1",
                        RaceLengthMeters = 3800.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(1.0f, 0.58f, 0.14f)
                    };
                default:
                    return new CourseDescriptor
                    {
                        Id = CourseId.WanganBayshore,
                        DisplayName = "湾岸線 ベイショアライン",
                        Subtitle = "320+ KM/H BAYSHORE / 大井・お台場・羽田",
                        SignCode = "B",
                        RaceLengthMeters = 4800.0f,
                        LaneCount = 3,
                        BgmTrack = "BGM_Wangan_320kmh",
                        ThemeColor = new Color(0.95f, 0.24f, 0.36f)
                    };
            }
        }

        public static HighwaySpline BuildSpline(CourseId id)
        {
            if (id == CourseId.WanganBayshore)
            {
                return new HighwaySpline(BuildWanganPoints(), 20);
            }

            List<SplinePointData> inner = BuildC1Points();

            if (id == CourseId.C1Outer)
            {
                inner.Reverse();

                for (int i = 0; i < inner.Count; i++)
                {
                    SplinePointData p = inner[i];
                    p.BankAngleDeg = -p.BankAngleDeg;
                    inner[i] = p;
                }
            }

            return new HighwaySpline(inner, 18);
        }

        private static List<SplinePointData> BuildC1Points()
        {
            // Authentic elevated urban expressway loop with Ginza straight, Kasumigaseki tunnel, and Shiba Park bends
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 12f, 0f), 0f, 13.5f),
                new SplinePointData(new Vector3(0f, 12f, 360f), 0f, 13.5f),
                new SplinePointData(new Vector3(45f, 14f, 640f), 4.5f, 13.5f),
                new SplinePointData(new Vector3(220f, 16f, 820f), 5.5f, 13.5f),
                new SplinePointData(new Vector3(500f, 12f, 860f), 2.5f, 13.5f),
                new SplinePointData(new Vector3(760f, 9f, 760f), 0f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(920f, 8f, 520f), 3.0f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(960f, 11f, 220f), 4.0f, 13.5f),
                new SplinePointData(new Vector3(880f, 16f, -120f), 3.5f, 13.5f, bridge: true),
                new SplinePointData(new Vector3(700f, 16f, -380f), 4.5f, 13.5f, bridge: true),
                new SplinePointData(new Vector3(420f, 13f, -490f), 3.0f, 13.5f),
                new SplinePointData(new Vector3(140f, 12f, -390f), 3.5f, 13.5f),
                new SplinePointData(new Vector3(20f, 12f, -180f), 2.0f, 13.5f)
            };
        }

        private static List<SplinePointData> BuildWanganPoints()
        {
            // Wide 3-lane ultra-high-speed Tokyo Bay expressway with long straight, suspension bridge & bay tunnel
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 12f, 0f), 0f, 17.5f),
                new SplinePointData(new Vector3(0f, 12f, 650f), 0f, 17.5f),
                new SplinePointData(new Vector3(10f, 15f, 1280f), 0f, 17.5f, bridge: true),
                new SplinePointData(new Vector3(40f, 18f, 1850f), 1.5f, 17.5f, bridge: true),
                new SplinePointData(new Vector3(240f, 16f, 2280f), 4.5f, 17.5f),
                new SplinePointData(new Vector3(680f, 11f, 2360f), 2.5f, 17.5f),
                new SplinePointData(new Vector3(980f, 7f, 2060f), 0f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(1020f, 6f, 1400f), 0f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(1020f, 9f, 720f), 0f, 17.5f),
                new SplinePointData(new Vector3(940f, 12f, 140f), 3.0f, 17.5f),
                new SplinePointData(new Vector3(680f, 13f, -240f), 4.0f, 17.5f),
                new SplinePointData(new Vector3(280f, 12f, -260f), 3.5f, 17.5f)
            };
        }
    }
}
