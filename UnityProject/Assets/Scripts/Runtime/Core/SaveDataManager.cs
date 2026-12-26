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
        public int clearedEpisodes = 0;
        public int storyStepTunePs = 400;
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
                s_data.storyStepTunePs = Mathf.Min(840, 400 + episodeNumber * 38);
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
