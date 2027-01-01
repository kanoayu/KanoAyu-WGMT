using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KanoAyuWGMT.Core
{
    [Serializable]
    public class TimeAttackRecord
    {
        public string carId;
        public string carCode;
        public float timeSeconds;
        public float sector1;
        public float sector2;
        public float sector3;
        public string dateText;
    }

    [Serializable]
    public class CourseRecordList
    {
        public string courseId;
        public List<TimeAttackRecord> entries = new List<TimeAttackRecord>();
    }

    [Serializable]
    public class BindingOverrideEntry
    {
        public int actionId;
        public string keyName;
        public string gamepadControl;
    }

    [Serializable]
    public class CarGarageCard
    {
        public string carId;
        public int powerStep;
        public int handlingStep;
        public int clearedStoryMask;
        public int aeroKit;
        public int wingType;
        public int hoodType;
        public int wheelColor;
        public int underglow;
        public int unlockedAeroMask = 1;
        public int unlockedWingMask = 1;
        public int unlockedHoodMask = 1;
        public int unlockedWheelMask = 1;
        public int unlockedNeonMask = 1;

        public int TotalSteps => Mathf.Clamp(powerStep, 0, 10) + Mathf.Clamp(handlingStep, 0, 10);

        public int GetProHorsepower()
        {
            int p = Mathf.Clamp(powerStep, 0, 10);
            int h = Mathf.Clamp(handlingStep, 0, 10);
            return 300 + p * 42 + h * 12;
        }

        public bool IsSlotUnlocked(DressUpSlot slot, int index)
        {
            int bit = 1 << Mathf.Clamp(index, 0, 30);
            return (GetMask(slot) & bit) != 0;
        }

        public void UnlockSlot(DressUpSlot slot, int index)
        {
            int bit = 1 << Mathf.Clamp(index, 0, 30);
            SetMask(slot, GetMask(slot) | bit);
        }

        public int GetSlotValue(DressUpSlot slot)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: return aeroKit;
                case DressUpSlot.Wing: return wingType;
                case DressUpSlot.Hood: return hoodType;
                case DressUpSlot.WheelColor: return wheelColor;
                case DressUpSlot.Underglow: return underglow;
                default: return 0;
            }
        }

        public void SetSlotValue(DressUpSlot slot, int value)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: aeroKit = value; break;
                case DressUpSlot.Wing: wingType = value; break;
                case DressUpSlot.Hood: hoodType = value; break;
                case DressUpSlot.WheelColor: wheelColor = value; break;
                case DressUpSlot.Underglow: underglow = value; break;
            }
        }

        private int GetMask(DressUpSlot slot)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: return unlockedAeroMask | 1;
                case DressUpSlot.Wing: return unlockedWingMask | 1;
                case DressUpSlot.Hood: return unlockedHoodMask | 1;
                case DressUpSlot.WheelColor: return unlockedWheelMask | 1;
                case DressUpSlot.Underglow: return unlockedNeonMask | 1;
                default: return 1;
            }
        }

        private void SetMask(DressUpSlot slot, int value)
        {
            switch (slot)
            {
                case DressUpSlot.AeroKit: unlockedAeroMask = value; break;
                case DressUpSlot.Wing: unlockedWingMask = value; break;
                case DressUpSlot.Hood: unlockedHoodMask = value; break;
                case DressUpSlot.WheelColor: unlockedWheelMask = value; break;
                case DressUpSlot.Underglow: unlockedNeonMask = value; break;
            }
        }
    }

    [Serializable]
    public class GameSettingsData
    {
        public int difficulty = (int)DifficultyLevel.Street;
        public int assist = (int)AssistState.On;
        public int qualityTier = (int)QualityTier.Ultra;
        public int resolutionIndex = 0;
        public int fullscreen = (int)FullscreenState.Windowed;
        public int targetFps = 60;
        public int vsync = (int)VSyncState.On;
        public int bloom = (int)AssistState.On;
        public int motionBlur = (int)AssistState.On;
        public float renderScale = 1.0f;
        public float masterVolume = 0.85f;
        public float bgmVolume = 0.58f;
        public float sfxVolume = 0.88f;
    }

    [Serializable]
    public class SavePayload
    {
        public string selectedCarId = "nissan_skyline_r34";
        public string selectedColorHex = "#0C66D4";
        public string driverName = "天宮 凛";
        public string partnerCharId = "char_protagonist";
        public int cutInState = (int)AssistState.On;
        public int selectedCourse = (int)CourseId.WanganBayshore;
        public int selectedTuning = (int)TuningTier.Street600;
        public int selectedBalance = (int)HandlingBalance.BalancedB;
        public int selectedTransmission = (int)TransmissionMode.Automatic;
        public int selectedCameraView = (int)CameraViewMode.ChaseDynamic;
        public int selectedTraffic = (int)TrafficDensity.Normal;
        public int playStyleMode = (int)PlayStyleMode.Pro;
        public int wanganPoints = 0;
        public string activeTitle = "首都高ルーキー";
        public List<string> unlockedTitles = new List<string> { "首都高ルーキー" };
        public int totalWins = 0;
        public int totalLosses = 0;
        public int winStreak = 0;
        public int clearedEpisodes = 0;
        public int storyStepTunePs = 300;
        public List<CarGarageCard> garageCards = new List<CarGarageCard>();
        public GameSettingsData settings = new GameSettingsData();
        public List<CourseRecordList> leaderboards = new List<CourseRecordList>();
        public List<BindingOverrideEntry> bindings = new List<BindingOverrideEntry>();
    }

    public static class SaveDataManager
    {
        private const int MaxEntriesPerCourse = 10;
        private static SavePayload s_data;

        public static SavePayload Data
        {
            get
            {
                EnsureLoaded();
                return s_data;
            }
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, "wgmt_save.json");

        public static void EnsureLoaded()
        {
            if (s_data != null)
            {
                return;
            }

            if (File.Exists(SavePath))
            {
                try
                {
                    string json = File.ReadAllText(SavePath);
                    s_data = JsonUtility.FromJson<SavePayload>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[WGMT] Save read fallback: {ex.Message}");
                }
            }

            if (s_data == null)
            {
                s_data = new SavePayload();
            }

            if (s_data.settings == null)
            {
                s_data.settings = new GameSettingsData();
            }

            if (s_data.garageCards == null)
            {
                s_data.garageCards = new List<CarGarageCard>();
            }

            if (s_data.unlockedTitles == null)
            {
                s_data.unlockedTitles = new List<string>();
            }

            if (string.IsNullOrEmpty(s_data.activeTitle))
            {
                s_data.activeTitle = "首都高ルーキー";
            }

            if (!s_data.unlockedTitles.Contains(s_data.activeTitle))
            {
                s_data.unlockedTitles.Add(s_data.activeTitle);
            }
        }

        public static void Save()
        {
            EnsureLoaded();

            try
            {
                string json = JsonUtility.ToJson(s_data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WGMT] Save write failed: {ex.Message}");
            }
        }

        public static PlayStyleMode GetPlayStyle()
        {
            EnsureLoaded();
            return s_data.playStyleMode == (int)PlayStyleMode.Beginner
                ? PlayStyleMode.Beginner
                : PlayStyleMode.Pro;
        }

        public static void SetPlayStyle(PlayStyleMode mode)
        {
            EnsureLoaded();
            s_data.playStyleMode = (int)mode;
            Save();
        }

        public static CarGarageCard GetOrCreateCarCard(string carId)
        {
            EnsureLoaded();
            string key = string.IsNullOrEmpty(carId) ? "nissan_skyline_r34" : carId;

            for (int i = 0; i < s_data.garageCards.Count; i++)
            {
                if (s_data.garageCards[i] != null && s_data.garageCards[i].carId == key)
                {
                    return s_data.garageCards[i];
                }
            }

            CarGarageCard created = new CarGarageCard
            {
                carId = key,
                powerStep = 0,
                handlingStep = 0,
                unlockedAeroMask = 1,
                unlockedWingMask = 1,
                unlockedHoodMask = 1,
                unlockedWheelMask = 1,
                unlockedNeonMask = 1
            };
            s_data.garageCards.Add(created);
            return created;
        }

        public static void AddWanganPoints(int amount)
        {
            EnsureLoaded();
            if (amount <= 0)
            {
                return;
            }

            s_data.wanganPoints += amount;
            Save();
        }

        public static bool TrySpendPoints(int cost)
        {
            EnsureLoaded();
            if (GetPlayStyle() == PlayStyleMode.Beginner || cost <= 0)
            {
                return true;
            }

            if (s_data.wanganPoints < cost)
            {
                return false;
            }

            s_data.wanganPoints -= cost;
            Save();
            return true;
        }

        public static Vector2Int AdvanceStoryTune(string carId, int episodeNumber)
        {
            EnsureLoaded();
            CarGarageCard card = GetOrCreateCarCard(carId);
            int epBit = 1 << Mathf.Clamp(episodeNumber - 1, 0, 29);
            bool firstClear = (card.clearedStoryMask & epBit) == 0;
            card.clearedStoryMask |= epBit;

            int addP = 0;
            int addH = 0;

            if (firstClear)
            {
                if (card.powerStep < 10) { card.powerStep++; addP++; }
                if (card.handlingStep < 10) { card.handlingStep++; addH++; }
            }
            else if (card.TotalSteps < 20)
            {
                if (card.powerStep <= card.handlingStep && card.powerStep < 10)
                {
                    card.powerStep++;
                    addP++;
                }
                else if (card.handlingStep < 10)
                {
                    card.handlingStep++;
                    addH++;
                }
            }

            if (episodeNumber > s_data.clearedEpisodes)
            {
                s_data.clearedEpisodes = episodeNumber;
            }

            s_data.storyStepTunePs = card.GetProHorsepower();
            Save();
            return new Vector2Int(addP, addH);
        }

        public static void UnlockAndEquipTitle(string title)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(title))
            {
                return;
            }

            if (!s_data.unlockedTitles.Contains(title))
            {
                s_data.unlockedTitles.Add(title);
            }

            s_data.activeTitle = title;
            Save();
        }

        public static List<TimeAttackRecord> GetRecords(CourseId courseId)
        {
            EnsureLoaded();
            string key = courseId.ToString();

            foreach (CourseRecordList bucket in s_data.leaderboards)
            {
                if (bucket.courseId == key)
                {
                    return bucket.entries;
                }
            }

            CourseRecordList created = new CourseRecordList { courseId = key };
            s_data.leaderboards.Add(created);
            return created.entries;
        }

        public static float GetBestTime(CourseId courseId)
        {
            List<TimeAttackRecord> list = GetRecords(courseId);
            return list.Count > 0 ? list[0].timeSeconds : 0.0f;
        }

        public static ResultOutcome AddTimeRecord(CourseId courseId, TimeAttackRecord entry)
        {
            List<TimeAttackRecord> list = GetRecords(courseId);
            float prevBest = list.Count > 0 ? list[0].timeSeconds : float.MaxValue;

            list.Add(entry);
            list.Sort((a, b) => a.timeSeconds.CompareTo(b.timeSeconds));

            if (list.Count > MaxEntriesPerCourse)
            {
                list.RemoveRange(MaxEntriesPerCourse, list.Count - MaxEntriesPerCourse);
            }

            Save();
            return entry.timeSeconds < prevBest ? ResultOutcome.NewRecord : ResultOutcome.TimeFinish;
        }

        public static void RecordStoryClear(int episodeNumber)
        {
            EnsureLoaded();

            if (episodeNumber > s_data.clearedEpisodes)
            {
                s_data.clearedEpisodes = episodeNumber;
                Save();
            }
        }

        public static BindingOverrideEntry GetBinding(InputActionId actionId)
        {
            EnsureLoaded();
            int target = (int)actionId;

            foreach (BindingOverrideEntry entry in s_data.bindings)
            {
                if (entry.actionId == target)
                {
                    return entry;
                }
            }

            return null;
        }

        public static void SetBinding(InputActionId actionId, InputDeviceKind device, string controlName)
        {
            EnsureLoaded();
            int target = (int)actionId;
            BindingOverrideEntry slot = null;

            foreach (BindingOverrideEntry entry in s_data.bindings)
            {
                if (entry.actionId == target)
                {
                    slot = entry;
                    break;
                }
            }

            if (slot == null)
            {
                slot = new BindingOverrideEntry { actionId = target };
                s_data.bindings.Add(slot);
            }

            if (device == InputDeviceKind.Keyboard)
            {
                slot.keyName = controlName;
            }
            else
            {
                slot.gamepadControl = controlName;
            }

            Save();
        }
    }
}
