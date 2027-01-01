using System;
using UnityEngine;

namespace KanoAyuWGMT.Core
{
    public struct RaceEvaluationContext
    {
        public GameModeType Mode;
        public PlayStyleMode Style;
        public ResultOutcome Outcome;
        public CourseId Course;
        public CarSpecEntry Car;
        public DifficultyLevel Difficulty;
        public float PeakSpeedKmh;
        public float GapMeters;
        public float RemainingTimeSec;
        public int WallScrapeCount;
        public int TrafficHitCount;
        public int StoryEpisode;
        public int WinStreak;
    }

    public class RaceRewardSummary
    {
        public int EarnedPoints;
        public string AwardedTitle;
        public bool IsNegativeTitle;
        public int PrevPs;
        public int NewPs;
        public int AddedPowerSteps;
        public int AddedHandlingSteps;
        public string SummaryMessage;
    }

    public static class WmmtProgressionSystem
    {
        public const int TuneStepCostWp = 150;

        public static readonly string[] AeroLabels =
        {
            "純正バンパー",
            "STREET SPEC-A",
            "WANGAN SPEC-B",
            "TIME ATTACK GT-C"
        };

        public static readonly int[] AeroCosts = { 0, 180, 320, 480 };

        public static readonly string[] WingLabels =
        {
            "純正ウイング",
            "ウイングレス",
            "カーボンダックテール",
            "ローマウントGTウイング",
            "スワンネック大型GT",
            "湾岸ツインブレード"
        };

        public static readonly int[] WingCosts = { 0, 60, 140, 260, 420, 380 };

        public static readonly string[] HoodLabels =
        {
            "ボディ同色",
            "綾織カーボン",
            "ダクト付カーボン"
        };

        public static readonly int[] HoodCosts = { 0, 220, 360 };

        public static readonly string[] WheelColorLabels =
        {
            "純正カラー",
            "レーシングゴールド",
            "ワークスブロンズ",
            "ガンメタリック",
            "ピュアホワイト",
            "マットブラック",
            "ネオンシアン",
            "サクラピンク"
        };

        public static readonly int[] WheelColorCosts = { 0, 120, 120, 100, 100, 100, 180, 180 };

        public static readonly string[] UnderglowLabels =
        {
            "ネオンOFF",
            "シアンブルー",
            "ネオンパープル",
            "エメラルドグリーン",
            "クリムゾンレッド",
            "アンバーゴールド",
            "サクラピンク"
        };

        public static readonly int[] UnderglowCosts = { 0, 160, 180, 160, 180, 160, 200 };

        private static readonly string[] PositiveFallbackTitles =
        {
            "夜のサーキットスター",
            "光速のパレードランナー",
            "湾岸の青い疾風",
            "都心環状の星"
        };

        private static readonly string[] NegativeNormalTitles =
        {
            "リベンジ準備中…",
            "明日から本気出す予定",
            "ちょっと寝不足レーサー"
        };

        public static int GetSlotCount(DressUpSlot slot)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: return AeroLabels.Length;
                case DressUpSlot.Wing: return WingLabels.Length;
                case DressUpSlot.Hood: return HoodLabels.Length;
                case DressUpSlot.WheelColor: return WheelColorLabels.Length;
                case DressUpSlot.Underglow: return UnderglowLabels.Length;
                default: return 1;
            }
        }

        public static string GetSlotLabel(DressUpSlot slot, int index)
        {
            string[] arr = GetLabelArray(slot);
            return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
        }

        public static int GetSlotCost(DressUpSlot slot, int index)
        {
            int[] arr = GetCostArray(slot);
            return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
        }

        public static Color GetWheelColor(WheelColorPreset preset)
        {
            switch (preset)
            {
                case WheelColorPreset.RacingGold: return new Color(0.88f, 0.72f, 0.24f);
                case WheelColorPreset.WorksBronze: return new Color(0.56f, 0.41f, 0.26f);
                case WheelColorPreset.Gunmetal: return new Color(0.24f, 0.27f, 0.32f);
                case WheelColorPreset.PureWhite: return new Color(0.92f, 0.94f, 0.96f);
                case WheelColorPreset.MatteBlack: return new Color(0.09f, 0.10f, 0.12f);
                case WheelColorPreset.NeonCyan: return new Color(0.18f, 0.86f, 1.0f);
                case WheelColorPreset.SakuraPink: return new Color(1.0f, 0.56f, 0.78f);
                default: return new Color(0.78f, 0.82f, 0.88f);
            }
        }

        public static Color GetUnderglowColor(UnderglowType glow)
        {
            switch (glow)
            {
                case UnderglowType.CyanBlue: return new Color(0.14f, 0.82f, 1.0f);
                case UnderglowType.NeonPurple: return new Color(0.74f, 0.28f, 1.0f);
                case UnderglowType.EmeraldGreen: return new Color(0.22f, 1.0f, 0.58f);
                case UnderglowType.CrimsonRed: return new Color(1.0f, 0.16f, 0.26f);
                case UnderglowType.AmberGold: return new Color(1.0f, 0.70f, 0.16f);
                case UnderglowType.SakuraPink: return new Color(1.0f, 0.44f, 0.78f);
                default: return Color.clear;
            }
        }

        public static int GetProRivalPs(int episodeNumber)
        {
            float t = Mathf.Clamp01((episodeNumber - 1) / 11f);
            return Mathf.Clamp(300 + Mathf.RoundToInt(t * 540f), 300, 840);
        }

        public static RaceRewardSummary EvaluateRaceRewards(RaceEvaluationContext ctx)
        {
            RaceRewardSummary reward = new RaceRewardSummary();

            if (ctx.Style == PlayStyleMode.Beginner)
            {
                reward.SummaryMessage = "ビギナーモード：自由にチューニング＆ドレスアップを楽しもう！";
                return reward;
            }

            if (ctx.Mode == GameModeType.TimeAttack)
            {
                int taWp = ctx.Outcome == ResultOutcome.NewRecord ? 160 : 80;
                SaveDataManager.AddWanganPoints(taWp);
                reward.EarnedPoints = taWp;

                if (ctx.Outcome == ResultOutcome.NewRecord)
                {
                    reward.AwardedTitle = ctx.Course == CourseId.WanganBayshore
                        ? "湾岸タイムアタック王"
                        : "最速レコードホルダー";
                    SaveDataManager.UnlockAndEquipTitle(reward.AwardedTitle);
                }

                reward.SummaryMessage = $"タイムアタック完了！ +{taWp} WP";
                return reward;
            }

            SavePayload save = SaveDataManager.Data;
            CarGarageCard card = SaveDataManager.GetOrCreateCarCard(ctx.Car != null ? ctx.Car.id : save.selectedCarId);
            reward.PrevPs = card.GetProHorsepower();
            reward.NewPs = reward.PrevPs;

            if (ctx.Outcome == ResultOutcome.Victory)
            {
                ApplyVictoryRewards(ctx, save, card, reward);
                return reward;
            }

            ApplyDefeatRewards(ctx, save, reward);
            return reward;
        }

        private static void ApplyVictoryRewards(
            RaceEvaluationContext ctx,
            SavePayload save,
            CarGarageCard card,
            RaceRewardSummary reward)
        {
            save.totalWins++;
            save.winStreak++;

            int diffBonus = ctx.Difficulty == DifficultyLevel.Legend
                ? 110
                : (ctx.Difficulty == DifficultyLevel.Street ? 50 : 0);
            int cleanBonus = ctx.WallScrapeCount <= 2 ? 40 : 0;
            int speedBonus = ctx.PeakSpeedKmh >= 300f ? 30 : 0;

            if (ctx.Mode == GameModeType.Story && ctx.StoryEpisode >= 1)
            {
                int epBit = 1 << Mathf.Clamp(ctx.StoryEpisode - 1, 0, 29);
                bool firstClear = (card.clearedStoryMask & epBit) == 0;
                reward.EarnedPoints = 200 + (firstClear ? 80 : 0) + cleanBonus;

                Vector2Int stepGain = SaveDataManager.AdvanceStoryTune(card.carId, ctx.StoryEpisode);
                reward.AddedPowerSteps = stepGain.x;
                reward.AddedHandlingSteps = stepGain.y;
                reward.NewPs = card.GetProHorsepower();
            }
            else
            {
                reward.EarnedPoints = 220 + diffBonus + cleanBonus + speedBonus;
            }

            SaveDataManager.AddWanganPoints(reward.EarnedPoints);
            reward.AwardedTitle = PickVictoryTitle(ctx);
            reward.IsNegativeTitle = false;
            SaveDataManager.UnlockAndEquipTitle(reward.AwardedTitle);

            string tuneTxt = reward.NewPs > reward.PrevPs
                ? $"  |  TUNE UP! {reward.PrevPs}PS ▸ {reward.NewPs}PS"
                : "";
            reward.SummaryMessage = $"勝利報酬 +{reward.EarnedPoints} WP{tuneTxt}";
        }

        private static void ApplyDefeatRewards(
            RaceEvaluationContext ctx,
            SavePayload save,
            RaceRewardSummary reward)
        {
            save.totalLosses++;
            save.winStreak = 0;

            reward.EarnedPoints = ctx.Mode == GameModeType.Arcade ? 90 : 70;
            SaveDataManager.AddWanganPoints(reward.EarnedPoints);

            reward.AwardedTitle = PickDefeatTitle(ctx);
            reward.IsNegativeTitle = true;
            SaveDataManager.UnlockAndEquipTitle(reward.AwardedTitle);
            reward.SummaryMessage = $"参加報酬 +{reward.EarnedPoints} WP（次は勝ってカッコいい称号を取り戻そう！）";
        }

        private static string PickVictoryTitle(RaceEvaluationContext ctx)
        {
            if (ctx.Mode == GameModeType.Story && ctx.StoryEpisode == 12) return "零時の最高速王女";
            if (ctx.Mode == GameModeType.Story && ctx.StoryEpisode == 13) return "夜明けのスターライン";
            if (ctx.WinStreak >= 5) return "無敗の首都高プリンセス";
            if (ctx.WinStreak >= 3) return "疾風の3連勝スター";

            if (ctx.Car != null && (ctx.Car.id == "subaru_360_k111" || ctx.Car.id == "subaru_rex_k21"))
            {
                return "300馬力の小さな巨人";
            }

            if (ctx.WallScrapeCount == 0) return "無傷のシルキーライン";
            if (ctx.PeakSpeedKmh >= 330f) return "330km/hの向こう側";
            if (ctx.GapMeters <= 8f) return "0.01秒の逆転劇";
            if (ctx.GapMeters >= 85f) return "バックミラーの支配者";
            if (ctx.PeakSpeedKmh >= 300f && ctx.Course == CourseId.WanganBayshore) return "湾岸の蒼き閃光";

            if (ctx.Car != null)
            {
                if (ctx.Car.engineProfile == "Rotary13B") return "ロータリーの継承者";
                if (ctx.Car.engineProfile == "Boxer4") return "六連星の疾風";
                if (ctx.Car.id.StartsWith("ferrari_", StringComparison.Ordinal)) return "深紅の跳ね馬マイスター";
                if (ctx.Car.id.StartsWith("bmw_", StringComparison.Ordinal)) return "ババリアの銀翼騎士";
                if (ctx.Car.id.StartsWith("nissan_skyline", StringComparison.Ordinal)) return "Rの血統を継ぐ者";
                if (ctx.Car.id.StartsWith("toyota_levin_ae86", StringComparison.Ordinal)) return "C1の白黒パンダ使い";
            }

            if (ctx.Course == CourseId.C1Inner) return "C1インサイドの魔術師";
            if (ctx.Course == CourseId.C1Outer) return "都心環状の覇者";
            if (ctx.Course == CourseId.WanganBayshore) return "ベイショア最高速ランナー";

            int idx = Mathf.Abs(ctx.StoryEpisode + ctx.WinStreak + SaveDataManager.Data.totalWins) % PositiveFallbackTitles.Length;
            return PositiveFallbackTitles[idx];
        }

        private static string PickDefeatTitle(RaceEvaluationContext ctx)
        {
            int seed = Mathf.Abs(Mathf.RoundToInt(ctx.PeakSpeedKmh) + ctx.WallScrapeCount + SaveDataManager.Data.totalLosses);

            if (ctx.RemainingTimeSec <= 0f)
            {
                return seed % 2 == 0 ? "深夜の迷子ドライバー" : "首都高のんびり観光バス";
            }

            if (ctx.WallScrapeCount >= 12)
            {
                return seed % 2 == 0 ? "ガードレールとお友達" : "壁際スリスリ見習い";
            }

            if (ctx.TrafficHitCount >= 3)
            {
                return seed % 2 == 0 ? "黄色トラック恐怖症" : "車線変更お見合い中";
            }

            if (ctx.GapMeters > -15f)
            {
                return seed % 2 == 0 ? "あと数メートルの涙" : "バンパー1本分の悔しさ";
            }

            if (ctx.PeakSpeedKmh < 210f)
            {
                return seed % 2 == 0 ? "安全運転推奨週間" : "ブレーキ踏みすぎ注意報";
            }

            if (ctx.GapMeters < -90f)
            {
                return seed % 2 == 0 ? "テールランプ見送り係" : "お布団恋しい深夜勢";
            }

            return NegativeNormalTitles[seed % NegativeNormalTitles.Length];
        }

        private static string[] GetLabelArray(DressUpSlot slot)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: return AeroLabels;
                case DressUpSlot.Wing: return WingLabels;
                case DressUpSlot.Hood: return HoodLabels;
                case DressUpSlot.WheelColor: return WheelColorLabels;
                case DressUpSlot.Underglow: return UnderglowLabels;
                default: return AeroLabels;
            }
        }

        private static int[] GetCostArray(DressUpSlot slot)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: return AeroCosts;
                case DressUpSlot.Wing: return WingCosts;
                case DressUpSlot.Hood: return HoodCosts;
                case DressUpSlot.WheelColor: return WheelColorCosts;
                case DressUpSlot.Underglow: return UnderglowCosts;
                default: return AeroCosts;
            }
        }
    }
}
