using System;
using System.Collections.Generic;
using UnityEngine;

namespace KanoAyuWGMT.Core
{
    [Serializable]
    public class CarSpecEntry
    {
        public string id;
        public string make;
        public string name;
        public string code;
        public string drivetrain;
        public string engineProfile;
        public string aspiration;
        public int stockPs;
        public float stockTorqueKgm;
        public int weightKg;
        public int redlineRpm;
        public int gears;
        public int topSpeedStockKmh;
        public int topSpeedStreetKmh;
        public int topSpeedMaxKmh;
        public string defaultColor;
        public string[] palette;
        public string lore;

        public DrivetrainType GetDrivetrain()
        {
            if (Enum.TryParse(drivetrain, true, out DrivetrainType parsed))
            {
                return parsed;
            }

            return DrivetrainType.FR;
        }

        public EngineAudioProfile GetAudioProfile()
        {
            if (Enum.TryParse(engineProfile, true, out EngineAudioProfile parsed))
            {
                return parsed;
            }

            return EngineAudioProfile.Inline6;
        }

        public int GetDisplayPs(TuningTier tier)
        {
            switch (tier)
            {
                case TuningTier.Street600:
                    return Mathf.Max(stockPs + 120, 600);
                case TuningTier.WanganMax840:
                    return Mathf.Max(stockPs + 200, 840);
                default:
                    return stockPs;
            }
        }

        public int GetTopSpeed(TuningTier tier)
        {
            switch (tier)
            {
                case TuningTier.Street600:
                    return topSpeedStreetKmh;
                case TuningTier.WanganMax840:
                    return topSpeedMaxKmh;
                default:
                    return topSpeedStockKmh;
            }
        }

        public string DisplayTitle => $"{make} {name}";
    }

    [Serializable]
    public class CarDatabaseWrapper
    {
        public CarSpecEntry[] cars;
    }

    [Serializable]
    public class CharacterProfileEntry
    {
        public string id;
        public string name;
        public string shortName;
        public string title;
        public string carId;
        public string themeColor;
        public string age;
        public string personality;
        public string bio;
        public string quoteStart;
        public string quoteOvertake;
        public string quoteHighSpeed;

        public Color GetThemeColor()
        {
            return GameDataCatalog.ParseHexColor(themeColor, new Color(0.20f, 0.78f, 1.0f));
        }
    }

    [Serializable]
    public class CharacterDatabaseWrapper
    {
        public CharacterProfileEntry[] characters;
    }

    [Serializable]
    public class PartnerEpisodeScript
    {
        public string partnerCharId;
        public bool isMirror;
        public string mirrorRivalName;
        public string mirrorRivalTitle;
        public string mirrorRivalColor;
        public string[] introLines;
        public string[] winLines;
        public string[] loseLines;
        public string rivalMidCutIn;
    }

    [Serializable]
    public class StoryEpisodeEntry
    {
        public int episode;
        public string title;
        public string subtitle;
        public string rivalCharId;
        public string rivalName;
        public string rivalTitle;
        public string rivalCarId;
        public string rivalColor;
        public string courseId;
        public int difficulty;
        public int targetPs;
        public string[] introLines;
        public string[] winLines;
        public string[] loseLines;
        public PartnerEpisodeScript[] partnerScripts;

        public PartnerEpisodeScript GetScriptForPartner(string partnerId)
        {
            if (partnerScripts != null && !string.IsNullOrEmpty(partnerId))
            {
                for (int i = 0; i < partnerScripts.Length; i++)
                {
                    if (partnerScripts[i] != null && partnerScripts[i].partnerCharId == partnerId)
                    {
                        return partnerScripts[i];
                    }
                }
            }

            return new PartnerEpisodeScript
            {
                partnerCharId = partnerId ?? "char_protagonist",
                isMirror = !string.IsNullOrEmpty(partnerId) && partnerId == rivalCharId,
                mirrorRivalName = rivalName + " (影)",
                mirrorRivalTitle = "鏡夜のドッペルゲンガー",
                mirrorRivalColor = "#1C2234",
                introLines = introLines ?? Array.Empty<string>(),
                winLines = winLines ?? Array.Empty<string>(),
                loseLines = loseLines ?? Array.Empty<string>(),
                rivalMidCutIn = ""
            };
        }

        public CourseId GetCourseId()
        {
            if (Enum.TryParse(courseId, true, out CourseId parsed))
            {
                return parsed;
            }

            return CourseId.C1Inner;
        }
    }

    [Serializable]
    public class StoryDatabaseWrapper
    {
        public StoryEpisodeEntry[] episodes;
    }

    public static class GameDataCatalog
    {
        private static readonly List<CarSpecEntry> s_cars = new List<CarSpecEntry>();
        private static readonly Dictionary<string, CarSpecEntry> s_carMap = new Dictionary<string, CarSpecEntry>();
        private static readonly List<CharacterProfileEntry> s_chars = new List<CharacterProfileEntry>();
        private static readonly Dictionary<string, CharacterProfileEntry> s_charMap = new Dictionary<string, CharacterProfileEntry>();
        private static readonly List<StoryEpisodeEntry> s_episodes = new List<StoryEpisodeEntry>();
        private static bool s_loaded;

        public static IReadOnlyList<CarSpecEntry> Cars
        {
            get
            {
                EnsureLoaded();
                return s_cars;
            }
        }

        public static IReadOnlyList<CharacterProfileEntry> Characters
        {
            get
            {
                EnsureLoaded();
                return s_chars;
            }
        }

        public static IReadOnlyList<StoryEpisodeEntry> Episodes
        {
            get
            {
                EnsureLoaded();
                return s_episodes;
            }
        }

        public static void EnsureLoaded()
        {
            if (s_loaded)
            {
                return;
            }

            s_loaded = true;
            s_cars.Clear();
            s_carMap.Clear();
            s_chars.Clear();
            s_charMap.Clear();
            s_episodes.Clear();

            LoadCars();
            LoadCharacters();
            LoadEpisodes();
        }

        public static CharacterProfileEntry GetCharacter(string charId)
        {
            EnsureLoaded();

            if (!string.IsNullOrEmpty(charId) && s_charMap.TryGetValue(charId, out CharacterProfileEntry entry))
            {
                return entry;
            }

            return s_chars.Count > 0 ? s_chars[0] : null;
        }

        public static CarSpecEntry GetCar(string carId)
        {
            EnsureLoaded();

            if (!string.IsNullOrEmpty(carId) && s_carMap.TryGetValue(carId, out CarSpecEntry entry))
            {
                return entry;
            }

            return s_cars.Count > 0 ? s_cars[0] : null;
        }

        public static StoryEpisodeEntry GetEpisode(int episodeNumber)
        {
            EnsureLoaded();

            foreach (StoryEpisodeEntry ep in s_episodes)
            {
                if (ep.episode == episodeNumber)
                {
                    return ep;
                }
            }

            return s_episodes.Count > 0 ? s_episodes[0] : null;
        }

        public static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return fallback;
            }

            if (ColorUtility.TryParseHtmlString(hex, out Color parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static void LoadCars()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/cars_database");

            if (asset == null)
            {
                Debug.LogError("[WGMT] Missing Resources/Data/cars_database.json");
                return;
            }

            CarDatabaseWrapper wrapper = JsonUtility.FromJson<CarDatabaseWrapper>(asset.text);

            if (wrapper == null || wrapper.cars == null)
            {
                return;
            }

            foreach (CarSpecEntry car in wrapper.cars)
            {
                s_cars.Add(car);
                s_carMap[car.id] = car;
            }
        }

        private static void LoadCharacters()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/characters_database");

            if (asset == null)
            {
                Debug.LogWarning("[WGMT] Missing Resources/Data/characters_database.json");
                return;
            }

            CharacterDatabaseWrapper wrapper = JsonUtility.FromJson<CharacterDatabaseWrapper>(asset.text);

            if (wrapper == null || wrapper.characters == null)
            {
                return;
            }

            foreach (CharacterProfileEntry ch in wrapper.characters)
            {
                s_chars.Add(ch);
                s_charMap[ch.id] = ch;
            }
        }

        private static void LoadEpisodes()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/story_episodes");

            if (asset == null)
            {
                Debug.LogError("[WGMT] Missing Resources/Data/story_episodes.json");
                return;
            }

            StoryDatabaseWrapper wrapper = JsonUtility.FromJson<StoryDatabaseWrapper>(asset.text);

            if (wrapper == null || wrapper.episodes == null)
            {
                return;
            }

            s_episodes.AddRange(wrapper.episodes);
        }
    }
}
