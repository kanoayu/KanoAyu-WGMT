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
                        Subtitle = "TECHNICAL INNER LOOP / 銀座・霞が関トンネル・芝公園・江戸橋JCT",
                        SignCode = "C1",
                        RaceLengthMeters = 4100.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(0.16f, 0.78f, 1.0f)
                    };
                case CourseId.C1Outer:
                    return new CourseDescriptor
                    {
                        Id = CourseId.C1Outer,
                        DisplayName = "C1 都心環状線 外回り",
                        Subtitle = "HIGH-FLYOVER OUTER LOOP / 江戸橋・千代田トンネル・浜崎橋",
                        SignCode = "C1",
                        RaceLengthMeters = 4300.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(1.0f, 0.58f, 0.14f)
                    };
                default:
                    return new CourseDescriptor
                    {
                        Id = CourseId.WanganBayshore,
                        DisplayName = "湾岸線 ベイショアライン",
                        Subtitle = "320+ KM/H BAYSHORE / 大井料金所・東京港海底トンネル・お台場大橋",
                        SignCode = "B",
                        RaceLengthMeters = 5200.0f,
                        LaneCount = 3,
                        BgmTrack = "BGM_Wangan_320kmh",
                        ThemeColor = new Color(0.95f, 0.24f, 0.36f)
                    };
            }
        }

        public static HighwaySpline BuildSpline(CourseId id)
        {
            switch (id)
            {
                case CourseId.C1Outer:
                    return new HighwaySpline(BuildC1OuterPoints(), 18);
                case CourseId.WanganBayshore:
                    return new HighwaySpline(BuildWanganPoints(), 20);
                default:
                    return new HighwaySpline(BuildC1InnerPoints(), 18);
            }
        }

        private static List<SplinePointData> BuildC1InnerPoints()
        {
            // 多段高低差(2m〜21m)・S字シケイン・カーブ付き霞が関トンネル・バンク付き芝公園・江戸橋高架橋
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 12f, 0f), 0f, 14.0f),
                new SplinePointData(new Vector3(0f, 12f, 260f), 0f, 14.0f),
                new SplinePointData(new Vector3(38f, 14f, 470f), 3.5f, 13.5f),
                new SplinePointData(new Vector3(-18f, 15f, 670f), -4.0f, 13.5f),
                new SplinePointData(new Vector3(68f, 14f, 890f), 5.0f, 13.5f),
                new SplinePointData(new Vector3(260f, 10f, 1040f), 4.5f, 13.5f),
                new SplinePointData(new Vector3(480f, 5f, 1060f), 2.5f, 13.5f),
                new SplinePointData(new Vector3(690f, 2f, 980f), 1.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(880f, 2f, 830f), 3.0f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(1010f, 3f, 610f), 3.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(1050f, 7f, 390f), 2.0f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(1030f, 14f, 160f), 0f, 13.5f),
                new SplinePointData(new Vector3(1090f, 18f, -60f), 6.5f, 13.5f),
                new SplinePointData(new Vector3(980f, 18f, -310f), 6.0f, 13.5f),
                new SplinePointData(new Vector3(790f, 21f, -470f), 3.5f, 14.5f, bridge: true),
                new SplinePointData(new Vector3(540f, 21f, -530f), 2.5f, 14.5f, bridge: true),
                new SplinePointData(new Vector3(310f, 16f, -480f), -3.5f, 13.5f),
                new SplinePointData(new Vector3(180f, 13f, -610f), 5.0f, 13.5f),
                new SplinePointData(new Vector3(10f, 12f, -540f), 4.5f, 13.5f),
                new SplinePointData(new Vector3(-65f, 12f, -340f), 2.5f, 14.0f),
                new SplinePointData(new Vector3(-25f, 12f, -150f), 0f, 14.0f),
            };
        }

        private static List<SplinePointData> BuildC1OuterPoints()
        {
            // 独自設計の外回り: 24m高架フライオーバー(7°バンク)・高速Sシケイン・千代田トンネル・15.5m湾岸側ストレート
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 12f, 0f), 0f, 15.5f),
                new SplinePointData(new Vector3(0f, 12f, 320f), 0f, 15.5f),
                new SplinePointData(new Vector3(-40f, 17f, 590f), -4.5f, 14.0f),
                new SplinePointData(new Vector3(-210f, 22f, 780f), -6.5f, 14.0f, bridge: true),
                new SplinePointData(new Vector3(-480f, 24f, 840f), -7.0f, 14.0f, bridge: true),
                new SplinePointData(new Vector3(-760f, 22f, 760f), -5.0f, 14.0f, bridge: true),
                new SplinePointData(new Vector3(-960f, 16f, 550f), -3.0f, 13.5f),
                new SplinePointData(new Vector3(-1020f, 11f, 290f), 4.0f, 13.5f),
                new SplinePointData(new Vector3(-930f, 7f, 40f), -4.0f, 13.5f),
                new SplinePointData(new Vector3(-1060f, 4f, -210f), -3.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(-960f, 3f, -490f), -4.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(-720f, 4f, -640f), -3.0f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(-430f, 8f, -660f), 0f, 14.0f, tunnel: true),
                new SplinePointData(new Vector3(-190f, 12f, -560f), -3.5f, 14.5f),
                new SplinePointData(new Vector3(-45f, 12f, -340f), -2.5f, 15.5f),
                new SplinePointData(new Vector3(-5f, 12f, -160f), 0f, 15.5f),
            };
        }

        private static List<SplinePointData> BuildWanganPoints()
        {
            // 1.4km 3車線ストレート(大井料金所・辰巳PA) -> 東京港海底トンネル(-7m) -> お台場吊橋(+25m) -> 5.5°バンク有明スイーパー
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 12f, 0f), 0f, 18.5f),
                new SplinePointData(new Vector3(0f, 12f, 460f), 0f, 18.5f),
                new SplinePointData(new Vector3(0f, 12f, 920f), 0f, 18.5f),
                new SplinePointData(new Vector3(0f, 11f, 1380f), 0f, 18.5f),
                new SplinePointData(new Vector3(30f, 4f, 1760f), 1.5f, 17.5f),
                new SplinePointData(new Vector3(135f, -5f, 2120f), 2.5f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(350f, -7f, 2380f), 3.0f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(650f, -7f, 2450f), 2.5f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(950f, -5f, 2340f), 3.0f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(1140f, 0f, 2060f), 2.0f, 17.5f, tunnel: true),
                new SplinePointData(new Vector3(1210f, 14f, 1720f), 0f, 18.0f),
                new SplinePointData(new Vector3(1220f, 23f, 1360f), 0f, 18.5f, bridge: true),
                new SplinePointData(new Vector3(1220f, 25f, 1000f), 0f, 18.5f, bridge: true),
                new SplinePointData(new Vector3(1220f, 23f, 640f), 0f, 18.5f, bridge: true),
                new SplinePointData(new Vector3(1190f, 16f, 280f), 2.0f, 18.0f, bridge: true),
                new SplinePointData(new Vector3(1060f, 13f, -80f), 5.5f, 17.5f),
                new SplinePointData(new Vector3(810f, 14f, -330f), 5.5f, 17.5f),
                new SplinePointData(new Vector3(480f, 13f, -410f), 4.0f, 17.5f),
                new SplinePointData(new Vector3(190f, 12f, -330f), 3.5f, 18.0f),
                new SplinePointData(new Vector3(30f, 12f, -160f), 1.5f, 18.5f),
            };
        }
    }
}
