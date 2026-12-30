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
                        Subtitle = "REAL 14.8KM INNER LOOP / 芝公園・谷町・霞が関トンネル・江戸橋・銀座S字",
                        SignCode = "C1",
                        RaceLengthMeters = 14800.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(0.16f, 0.78f, 1.0f)
                    };
                case CourseId.C1Outer:
                    return new CourseDescriptor
                    {
                        Id = CourseId.C1Outer,
                        DisplayName = "C1 都心環状線 外回り",
                        Subtitle = "REAL 14.8KM OUTER LOOP / 江戸橋JCT・竹橋・千代田トンネル・浜崎橋",
                        SignCode = "C1",
                        RaceLengthMeters = 14800.0f,
                        LaneCount = 2,
                        BgmTrack = "BGM_C1_MaximumPulse",
                        ThemeColor = new Color(1.0f, 0.58f, 0.14f)
                    };
                default:
                    return new CourseDescriptor
                    {
                        Id = CourseId.WanganBayshore,
                        DisplayName = "湾岸線 台場ベイショア",
                        Subtitle = "REAL 18.4KM BAYSHORE / 辰巳PA・お台場・東京港トンネル・大井・羽田沖・虹橋",
                        SignCode = "B",
                        RaceLengthMeters = 18400.0f,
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
                    return new HighwaySpline(BuildC1OuterPoints(), 24);
                case CourseId.WanganBayshore:
                    return new HighwaySpline(BuildWanganPoints(), 26);
                default:
                    return new HighwaySpline(BuildC1InnerPoints(), 24);
            }
        }

        private static List<SplinePointData> BuildC1InnerPoints()
        {
            // Real-world C1 Inner Loop (clockwise around Imperial Palace at 0,0, ~14.8 km)
            // Start: 芝公園 / 東京タワー直下 -> 一ノ橋 -> 谷町 -> 霞が関/千代田トンネル -> 代官町 -> 竹橋 -> 神田橋 -> 江戸橋 -> 銀座S字 -> 汐留トンネル -> 浜崎橋
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 14f, -2520f), 0f, 14.0f),
                new SplinePointData(new Vector3(-420f, 14f, -2500f), 0.5f, 14.0f),
                new SplinePointData(new Vector3(-860f, 15f, -2340f), 3.0f, 13.8f),
                new SplinePointData(new Vector3(-1260f, 16f, -2060f), 4.0f, 13.5f),
                new SplinePointData(new Vector3(-1560f, 18f, -1660f), 4.5f, 13.5f),   // 一ノ橋JCT
                new SplinePointData(new Vector3(-1780f, 20f, -1200f), 5.0f, 13.5f),
                new SplinePointData(new Vector3(-1920f, 21f, -680f), 5.5f, 13.5f),    // 谷町JCT
                new SplinePointData(new Vector3(-1980f, 18f, -120f), 3.5f, 13.5f),
                new SplinePointData(new Vector3(-1960f, 11f, 440f), 2.5f, 13.5f),     // 溜池
                new SplinePointData(new Vector3(-1860f, 4f, 980f), 2.0f, 13.5f, tunnel: true),    // 霞が関トンネル入口
                new SplinePointData(new Vector3(-1640f, 3f, 1520f), 3.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(-1300f, 3f, 1980f), 4.0f, 13.5f, tunnel: true),   // 三宅坂JCT付近
                new SplinePointData(new Vector3(-860f, 4f, 2320f), 3.0f, 13.5f, tunnel: true),    // 千代田トンネル
                new SplinePointData(new Vector3(-340f, 6f, 2490f), 1.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(220f, 13f, 2500f), 0.5f, 13.8f),                  // 代官町
                new SplinePointData(new Vector3(760f, 19f, 2360f), 2.5f, 14.5f, bridge: true),    // 竹橋JCT
                new SplinePointData(new Vector3(1240f, 22f, 2060f), 4.0f, 14.5f, bridge: true),   // 神田橋JCT
                new SplinePointData(new Vector3(1620f, 22f, 1620f), 4.5f, 14.5f, bridge: true),   // 江戸橋JCT高架
                new SplinePointData(new Vector3(1860f, 16f, 1080f), 2.5f, 13.8f),                 // 呉服橋・宝町
                new SplinePointData(new Vector3(1960f, 10f, 540f), 1.5f, 13.5f),                  // 京橋
                new SplinePointData(new Vector3(1850f, 7f, 60f), -4.5f, 13.5f),                   // 銀座S字右切り
                new SplinePointData(new Vector3(1980f, 7f, -380f), 4.5f, 13.5f),                  // 銀座S字左切り
                new SplinePointData(new Vector3(1880f, 4f, -860f), 2.0f, 13.5f, tunnel: true),    // 汐留トンネル
                new SplinePointData(new Vector3(1720f, 4f, -1380f), 2.5f, 13.5f, tunnel: true),
                new SplinePointData(new Vector3(1460f, 11f, -1860f), 3.5f, 13.8f),                // 汐留出口
                new SplinePointData(new Vector3(1060f, 16f, -2260f), 4.5f, 14.0f),                // 浜崎橋JCT
                new SplinePointData(new Vector3(560f, 15f, -2480f), 1.5f, 14.0f),
            };
        }

        private static List<SplinePointData> BuildC1OuterPoints()
        {
            // Real-world C1 Outer Loop (counter-clockwise reverse carriageway starting at 江戸橋JCT, ~14.8 km)
            List<SplinePointData> inner = BuildC1InnerPoints();
            int startIdx = 17; // 江戸橋JCT
            List<SplinePointData> outer = new List<SplinePointData>(inner.Count);

            for (int i = 0; i < inner.Count; i++)
            {
                int srcIdx = (startIdx - i + inner.Count) % inner.Count;
                SplinePointData src = inner[srcIdx];
                Vector3 pos = src.Position;
                Vector3 radial = new Vector3(pos.x, 0f, pos.z).normalized;
                pos += radial * 24f;
                pos.y += src.IsTunnel ? 0f : 1.6f;

                outer.Add(new SplinePointData(pos, -src.BankAngleDeg, src.RoadWidth + 0.5f, src.IsTunnel, src.IsBridge));
            }

            return outer;
        }

        private static List<SplinePointData> BuildWanganPoints()
        {
            // Real-world Tokyo Bay Wangan & Rainbow Bridge loop (~18.4 km, 3 lanes wide)
            // Start: 辰巳JCT/PA -> 有明・お台場 -> 東京港海底トンネル(-16m) -> 大井JCT/ETC料金所 -> 昭和島〜羽田沖5km超高速直線 -> 大師/浮島バンク -> 芝浦JCT・レインボーブリッジ(+36m) -> 台場 -> 辰巳
            return new List<SplinePointData>
            {
                new SplinePointData(new Vector3(0f, 14f, 0f), 0f, 18.8f),                       // 辰巳JCT / PA
                new SplinePointData(new Vector3(0f, 14f, 680f), 0f, 18.8f),                     // 有明直線
                new SplinePointData(new Vector3(0f, 13f, 1380f), 0f, 18.8f),                    // お台場海浜ストレート
                new SplinePointData(new Vector3(40f, 6f, 2040f), 1.0f, 18.2f),                  // 海底トンネル降下アプローチ
                new SplinePointData(new Vector3(160f, -10f, 2660f), 2.5f, 18.0f, tunnel: true), // 東京港トンネル
                new SplinePointData(new Vector3(420f, -16f, 3220f), 3.0f, 18.0f, tunnel: true),
                new SplinePointData(new Vector3(840f, -16f, 3560f), 2.5f, 18.0f, tunnel: true),
                new SplinePointData(new Vector3(1340f, -11f, 3560f), 2.0f, 18.0f, tunnel: true),
                new SplinePointData(new Vector3(1740f, 4f, 3280f), 0.5f, 18.8f),                // 大井JCT浮上
                new SplinePointData(new Vector3(1960f, 12f, 2720f), 0f, 19.2f),                 // 大井本線料金所・コンテナ埠頭
                new SplinePointData(new Vector3(2040f, 12f, 1980f), 0f, 19.0f),                 // 昭和島〜羽田沖 5km直線開始
                new SplinePointData(new Vector3(2040f, 12f, 1080f), 0f, 19.0f),
                new SplinePointData(new Vector3(2040f, 12f, 180f), 0f, 19.0f),
                new SplinePointData(new Vector3(2040f, 12f, -720f), 0f, 19.0f),
                new SplinePointData(new Vector3(2040f, 12f, -1620f), 0f, 19.0f),
                new SplinePointData(new Vector3(2040f, 12f, -2520f), 0f, 19.0f),                // 羽田沖ストレート終端
                new SplinePointData(new Vector3(1960f, 13f, -3280f), 3.0f, 18.4f),              // 多摩川・大師アプローチ
                new SplinePointData(new Vector3(1660f, 15f, -3880f), 5.5f, 18.2f),              // 浮島バンクスイーパー
                new SplinePointData(new Vector3(1140f, 16f, -4180f), 5.8f, 18.2f),
                new SplinePointData(new Vector3(580f, 15f, -4060f), 5.0f, 18.4f),
                new SplinePointData(new Vector3(160f, 14f, -3620f), 3.5f, 18.6f),
                new SplinePointData(new Vector3(-60f, 18f, -2980f), 1.5f, 18.8f),               // 芝浦JCTアプローチ
                new SplinePointData(new Vector3(-140f, 30f, -2220f), 0f, 19.2f, bridge: true),  // レインボーブリッジ登坂
                new SplinePointData(new Vector3(-140f, 36f, -1480f), 0f, 19.2f, bridge: true),  // レインボーブリッジ主塔間
                new SplinePointData(new Vector3(-140f, 31f, -780f), 0f, 19.2f, bridge: true),   // 台場側降坂
                new SplinePointData(new Vector3(-90f, 18f, -320f), 1.5f, 18.8f),
            };
        }
    }
}
