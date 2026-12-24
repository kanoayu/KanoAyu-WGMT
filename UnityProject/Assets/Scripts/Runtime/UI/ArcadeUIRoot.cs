using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using KanoAyuWGMT.Audio;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Input;
using KanoAyuWGMT.Race;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.UI
{
    public class ArcadeUIRoot : MonoBehaviour
    {
        public static ArcadeUIRoot Instance { get; private set; }

        private Canvas _canvas;
        private Font _jpFont;
        private Font _numFont;

        private ScreenState _screen = ScreenState.Title;
        private GameObject _activePanel;
        private GameObject _hudPanel;

        // Live Race HUD widgets
        private ArcadeTachoGraphic _tacho;
        private BattleBarGraphic _battleBar;
        private MinimapGraphic _minimap;
        private Text _speedText;
        private Text _gearText;
        private Text _boostText;
        private Text _timerText;
        private Text _remainText;
        private Text _gapText;
        private Text _countdownText;
        private RawImage _hudRivalFace;
        private GameObject _cutInBanner;
        private RawImage _cutInFace;
        private Text _cutInName;
        private Text _cutInQuote;

        // Selection state
        private int _storyIndex;
        private int _carIndex;
        private int _dialogueLineIdx;
        private StoryEpisodeEntry _pendingEpisode;
        private GameModeType _pendingMode = GameModeType.Arcade;
        private int _optionsTab; // 0 = Character/Profile, 1 = Graphics, 2 = KeyConfig

        private readonly Dictionary<string, Texture2D> _charTexCache = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> _carTexCache = new Dictionary<string, Texture2D>();

        private static readonly Color CyanAccent = new Color(0.18f, 0.80f, 1.0f, 1.0f);
        private static readonly Color AmberAccent = new Color(1.0f, 0.66f, 0.16f, 1.0f);
        private static readonly Color RedAccent = new Color(1.0f, 0.25f, 0.34f, 1.0f);
        private static readonly Color CardDark = new Color(0.045f, 0.065f, 0.125f, 0.90f);

        private void Awake()
        {
            Instance = this;
            LoadFonts();
            BuildCanvas();
            BuildRaceHud();
            SyncCarIndexFromSave();
        }

        private void Start()
        {
            if (RaceDirector.Instance != null)
            {
                RaceDirector.Instance.OnRaceFinished += HandleRaceFinished;
            }

            NavigateTo(ScreenState.Title);
        }

        public void NavigateTo(ScreenState target)
        {
            _screen = target;
            if (_activePanel != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_activePanel);
                }
                else
                {
                    DestroyImmediate(_activePanel);
                }
                _activePanel = null;
            }

            _hudPanel.SetActive(target == ScreenState.Racing || target == ScreenState.Paused);
            Time.timeScale = target == ScreenState.Paused ? 0f : 1f;

            switch (target)
            {
                case ScreenState.Title:
                    try { RaceDirector.Instance?.ReturnToGarage(); } catch (Exception ex) { Debug.LogWarning($"[WGMT] Garage preview fallback: {ex.Message}"); }
                    BuildTitleView();
                    break;
                case ScreenState.StorySelect:
                    BuildStorySelectView();
                    break;
                case ScreenState.StoryIntro:
                    BuildStoryIntroView(_pendingEpisode, ResultOutcome.None);
                    break;
                case ScreenState.CarCourseSelect:
                    try { RaceDirector.Instance?.ReturnToGarage(); } catch (Exception ex) { Debug.LogWarning($"[WGMT] Garage preview fallback: {ex.Message}"); }
                    BuildCarCourseView();
                    break;
                case ScreenState.Options:
                    BuildOptionsView();
                    break;
                case ScreenState.Racing:
                    _minimap?.SetCourse(HighwayWorldBuilder.Instance?.ActiveSpline);
                    break;
                case ScreenState.Paused:
                    BuildPauseOverlay();
                    break;
                case ScreenState.Result:
                    BuildResultView();
                    break;
            }
        }

        private void Update()
        {
            if (_screen == ScreenState.Racing)
            {
                UpdateRaceHud();

                if (InputHub.Instance != null && InputHub.Instance.PausePressed)
                {
                    NavigateTo(ScreenState.Paused);
                }
            }
            else if (_screen == ScreenState.Paused && InputHub.Instance != null && InputHub.Instance.PausePressed)
            {
                NavigateTo(ScreenState.Racing);
            }
        }

        private void HandleRaceFinished(ResultOutcome outcome)
        {
            NavigateTo(ScreenState.Result);
        }

        // ------------------------------------------------------------------
        // SCREEN 1: TITLE (Heroine Partner Portrait + 3D Garage + 4 Modes)
        // ------------------------------------------------------------------
        private void BuildTitleView()
        {
            GameObject root = MakePanel("TitleView");
            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);

            // Right standing cute anime heroine portrait (framed neatly in right column!)
            MakeRawImage(root.transform, LoadCharTex(partner.id), new Vector2(0.57f, 0.17f), new Vector2(0.95f, 0.94f), true);

            // Heroine speech bubble
            SlantedCardGraphic bubble = MakeCard(root.transform, new Vector2(0.52f, 0.04f), new Vector2(0.96f, 0.16f), CardDark, CyanAccent);
            MakeText(bubble.transform, $"{partner.name}  [{partner.title}]", 18, CyanAccent, TextAnchor.UpperLeft, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.92f));
            MakeText(bubble.transform, partner.quoteStart, 20, Color.white, TextAnchor.LowerLeft, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.55f));

            // Left arcade title logo & 4 mode buttons
            MakeText(root.transform, "KanoAyu", 46, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.80f), new Vector2(0.52f, 0.92f), useNumFont: true);
            MakeText(root.transform, "WGMT", 82, Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.67f), new Vector2(0.55f, 0.84f), useNumFont: true);
            MakeText(root.transform, "東京首都高 深夜最高速バトル  ×  33車種・美少女ライバル12話", 18, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.055f, 0.62f), new Vector2(0.56f, 0.68f));

            MakeArcadeButton(root.transform, "STORY MODE   |   ストーリーモード", new Vector2(0.05f, 0.48f), new Vector2(0.46f, 0.57f), CyanAccent, () =>
            {
                PlayClick();
                _pendingMode = GameModeType.Story;
                NavigateTo(ScreenState.StorySelect);
            });

            MakeArcadeButton(root.transform, "ARCADE MODE   |   アーケード対戦", new Vector2(0.05f, 0.37f), new Vector2(0.46f, 0.46f), AmberAccent, () =>
            {
                PlayClick();
                _pendingMode = GameModeType.Arcade;
                NavigateTo(ScreenState.CarCourseSelect);
            });

            MakeArcadeButton(root.transform, "TIME ATTACK   |   タイムアタック", new Vector2(0.05f, 0.26f), new Vector2(0.46f, 0.35f), new Color(0.32f, 0.95f, 0.62f), () =>
            {
                PlayClick();
                _pendingMode = GameModeType.TimeAttack;
                NavigateTo(ScreenState.CarCourseSelect);
            });

            MakeArcadeButton(root.transform, "OPTIONS / PROFILE   |   キャラ・設定", new Vector2(0.05f, 0.15f), new Vector2(0.46f, 0.24f), new Color(0.76f, 0.56f, 1.0f), () =>
            {
                PlayClick();
                _optionsTab = 0;
                NavigateTo(ScreenState.Options);
            });

            string api = GraphicsConfigurator.Instance != null ? GraphicsConfigurator.Instance.GetApiSummary() : SystemInfo.graphicsDeviceType.ToString();
            MakeText(root.transform, $"API: {api}   |   DRIVER: {SaveDataManager.Data.driverName}   |   KEYBOARD & GAMEPAD READY", 14, new Color(0.75f, 0.85f, 0.98f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.03f), new Vector2(0.54f, 0.09f));
            Debug.Log("[WGMT] TitleView Ready");
        }

        // ------------------------------------------------------------------
        // SCREEN 2: STORY SELECT (12 Cute Rival Girls!)
        // ------------------------------------------------------------------
        private void BuildStorySelectView()
        {
            GameObject root = MakePanel("StorySelectView");
            MakeBackdropTint(root.transform, new Color(0.02f, 0.03f, 0.08f, 0.86f));
            MakeText(root.transform, "STORY MODE  —  美少女ライバル選択 (全12話)", 32, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.88f), new Vector2(0.75f, 0.96f));

            StoryEpisodeEntry ep = GameDataCatalog.Episodes[_storyIndex];
            CharacterProfileEntry rival = GameDataCatalog.GetCharacter(ep.rivalCharId);
            CarSpecEntry rivalCar = GameDataCatalog.GetCar(ep.rivalCarId);
            bool cleared = SaveDataManager.Data.clearedEpisodes >= ep.episode;

            // Episode list strip (left)
            for (int i = 0; i < GameDataCatalog.Episodes.Count; i++)
            {
                int idx = i;
                StoryEpisodeEntry item = GameDataCatalog.Episodes[i];
                bool isSel = i == _storyIndex;
                bool isDone = SaveDataManager.Data.clearedEpisodes >= item.episode;
                float yTop = 0.85f - i * 0.064f;
                Color border = isSel ? AmberAccent : (isDone ? new Color(0.32f, 0.95f, 0.62f) : new Color(0.28f, 0.42f, 0.62f));
                string tag = isDone ? "★ " : "";
                MakeArcadeButton(root.transform, $"{tag}EP.{item.episode:00}  {item.rivalName}  —  {item.title}", new Vector2(0.04f, yTop - 0.056f), new Vector2(0.42f, yTop), border, () =>
                {
                    PlayClick();
                    _storyIndex = idx;
                    NavigateTo(ScreenState.StorySelect);
                }, fontSize: 15);
            }

            // Right Rival Girl Card
            SlantedCardGraphic card = MakeCard(root.transform, new Vector2(0.45f, 0.14f), new Vector2(0.96f, 0.86f), CardDark, rival.GetThemeColor());
            MakeRawImage(card.transform, LoadCharTex(rival.id), new Vector2(0.03f, 0.06f), new Vector2(0.46f, 0.94f), true);

            string statusTxt = cleared ? "CLEARED ★ パートナー解放済み" : "CHALLENGE";
            MakeText(card.transform, $"EP.{ep.episode:00}  {ep.subtitle}   [{statusTxt}]", 16, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.49f, 0.84f), new Vector2(0.96f, 0.94f));
            MakeText(card.transform, rival.name, 38, Color.white, TextAnchor.MiddleLeft, new Vector2(0.49f, 0.72f), new Vector2(0.96f, 0.84f));
            MakeText(card.transform, $"{rival.title}  |  {rival.personality}", 17, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.49f, 0.64f), new Vector2(0.96f, 0.72f));
            MakeText(card.transform, rival.bio, 16, new Color(0.88f, 0.92f, 0.98f), TextAnchor.UpperLeft, new Vector2(0.49f, 0.44f), new Vector2(0.95f, 0.63f));

            MakeRawImage(card.transform, LoadCarTex(rivalCar.id), new Vector2(0.49f, 0.20f), new Vector2(0.93f, 0.44f), true);
            MakeText(card.transform, $"愛車: {rivalCar.DisplayTitle} [{rivalCar.code}]   目標: {ep.targetPs} PS  |  {CourseLayouts.GetInfo(ep.GetCourseId()).DisplayName}", 15, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.49f, 0.10f), new Vector2(0.96f, 0.19f));

            MakeArcadeButton(root.transform, "BACK  |  戻る", new Vector2(0.04f, 0.03f), new Vector2(0.24f, 0.10f), new Color(0.55f, 0.65f, 0.8f), () =>
            {
                PlayClick();
                NavigateTo(ScreenState.Title);
            });

            MakeArcadeButton(root.transform, "SELECT CAR  |  マシン変更", new Vector2(0.46f, 0.03f), new Vector2(0.69f, 0.10f), CyanAccent, () =>
            {
                PlayClick();
                _pendingMode = GameModeType.Story;
                _pendingEpisode = ep;
                NavigateTo(ScreenState.CarCourseSelect);
            });

            MakeArcadeButton(root.transform, "BATTLE START  |  バトル開始！", new Vector2(0.71f, 0.03f), new Vector2(0.96f, 0.10f), RedAccent, () =>
            {
                PlayClick();
                _pendingEpisode = ep;
                _dialogueLineIdx = 0;
                NavigateTo(ScreenState.StoryIntro);
            });
        }

        // ------------------------------------------------------------------
        // SCREEN 3: STORY VISUAL-NOVEL INTRO / EPILOGUE CUT-IN
        // ------------------------------------------------------------------
        private void BuildStoryIntroView(StoryEpisodeEntry ep, ResultOutcome outcome)
        {
            if (ep == null)
            {
                NavigateTo(ScreenState.StorySelect);
                return;
            }

            GameObject root = MakePanel("StoryIntroView");
            MakeBackdropTint(root.transform, new Color(0.015f, 0.022f, 0.055f, 0.94f));

            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
            CharacterProfileEntry rival = GameDataCatalog.GetCharacter(ep.rivalCharId);

            // Dual anime heroine stage (Left: Player Partner, Right: Rival)
            MakeRawImage(root.transform, LoadCharTex(partner.id), new Vector2(0.04f, 0.22f), new Vector2(0.40f, 0.94f), true);
            MakeRawImage(root.transform, LoadCharTex(rival.id), new Vector2(0.60f, 0.22f), new Vector2(0.96f, 0.94f), true);

            // Center WMMT / Initial D Episode Title Card
            MakeText(root.transform, $"EPISODE {ep.episode:00}", 26, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.36f, 0.78f), new Vector2(0.64f, 0.86f), useNumFont: true);
            MakeText(root.transform, ep.title, 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0.34f, 0.68f), new Vector2(0.66f, 0.79f));
            MakeText(root.transform, "VS", 56, RedAccent, TextAnchor.MiddleCenter, new Vector2(0.42f, 0.48f), new Vector2(0.58f, 0.64f), useNumFont: true);

            string[] lines = outcome == ResultOutcome.None
                ? ep.introLines
                : (outcome == ResultOutcome.Victory ? ep.winLines : ep.loseLines);
            int idx = Mathf.Clamp(_dialogueLineIdx, 0, Mathf.Max(0, lines.Length - 1));
            string line = (lines != null && lines.Length > 0) ? lines[idx] : "……さあ、行こう！";

            SlantedCardGraphic dlg = MakeCard(root.transform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.25f), CardDark, rival.GetThemeColor());
            MakeText(dlg.transform, line, 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.22f), new Vector2(0.76f, 0.86f));

            string btnLabel = (lines != null && _dialogueLineIdx < lines.Length - 1) ? "NEXT  ▸" : (outcome == ResultOutcome.None ? "GO TO HIGHWAY!  ▸" : "DONE  ▸");
            MakeArcadeButton(dlg.transform, btnLabel, new Vector2(0.77f, 0.22f), new Vector2(0.95f, 0.78f), AmberAccent, () =>
            {
                PlayClick();
                if (lines != null && _dialogueLineIdx < lines.Length - 1)
                {
                    _dialogueLineIdx++;
                    NavigateTo(ScreenState.StoryIntro);
                    return;
                }

                RaceDirector.Instance?.StartStoryRace(ep);
                NavigateTo(ScreenState.Racing);
            });
        }

        // ------------------------------------------------------------------
        // SCREEN 4: CAR (ALL 33) & COURSE SELECT + COLOR / TUNE / LEADERBOARD
        // ------------------------------------------------------------------
        private void BuildCarCourseView()
        {
            GameObject root = MakePanel("CarCourseSelectView");
            IReadOnlyList<CarSpecEntry> cars = GameDataCatalog.Cars;
            CarSpecEntry car = cars[Mathf.Clamp(_carIndex, 0, cars.Count - 1)];
            SavePayload save = SaveDataManager.Data;

            MakeText(root.transform, $"{_pendingMode.ToString().ToUpperInvariant()}  —  MACHINE & COURSE SELECT", 28, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.90f), new Vector2(0.70f, 0.97f), useNumFont: true);

            // Top-right 3D studio thumbnail + specs card
            SlantedCardGraphic info = MakeCard(root.transform, new Vector2(0.54f, 0.20f), new Vector2(0.96f, 0.88f), CardDark, CyanAccent);
            MakeRawImage(info.transform, LoadCarTex(car.id), new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.95f), true);
            MakeText(info.transform, $"{car.make}", 18, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.55f), useNumFont: true);
            MakeText(info.transform, $"{car.name} [{car.code}]", 26, Color.white, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.49f));

            TuningTier tier = (TuningTier)save.selectedTuning;
            MakeText(info.transform, $"出力: {car.GetDisplayPs(tier)} PS  |  駆動: {car.drivetrain}  |  車重: {car.weightKg} kg\n最高速目安: {car.GetTopSpeed(tier)} km/h  |  {car.aspiration}\n{car.lore}", 16, new Color(0.88f, 0.94f, 1.0f), TextAnchor.UpperLeft, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.39f));

            // Paint color swatches
            if (car.palette != null)
            {
                for (int i = 0; i < Mathf.Min(car.palette.Length, 7); i++)
                {
                    string hex = car.palette[i];
                    float x0 = 0.06f + i * 0.11f;
                    Color swatchCol = GameDataCatalog.ParseHexColor(hex, Color.white);
                    MakeColorButton(info.transform, swatchCol, new Vector2(x0, 0.06f), new Vector2(x0 + 0.085f, 0.15f), () =>
                    {
                        PlayClick();
                        save.selectedColorHex = hex;
                        SaveDataManager.Save();
                        RaceDirector.Instance?.ShowGaragePreview(car.id, swatchCol);
                    });
                }
            }

            // Left Car Cycle + Tune + Transmission + Course controls
            SlantedCardGraphic left = MakeCard(root.transform, new Vector2(0.04f, 0.20f), new Vector2(0.51f, 0.88f), CardDark, AmberAccent);
            MakeText(left.transform, $"車種 {_carIndex + 1} / {cars.Count}", 18, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.94f));

            MakeArcadeButton(left.transform, "◀ PREV CAR", new Vector2(0.06f, 0.72f), new Vector2(0.48f, 0.84f), CyanAccent, () =>
            {
                PlayClick();
                _carIndex = (_carIndex - 1 + cars.Count) % cars.Count;
                ApplySelectedCar(cars[_carIndex]);
            });
            MakeArcadeButton(left.transform, "NEXT CAR ▶", new Vector2(0.52f, 0.72f), new Vector2(0.94f, 0.84f), CyanAccent, () =>
            {
                PlayClick();
                _carIndex = (_carIndex + 1) % cars.Count;
                ApplySelectedCar(cars[_carIndex]);
            });

            string[] tuneLabels = { "STOCK", "STREET 600PS", "WANGAN 840PS" };
            MakeArcadeButton(left.transform, $"TUNING: {tuneLabels[Mathf.Clamp(save.selectedTuning, 0, 2)]}", new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.67f), AmberAccent, () =>
            {
                PlayClick();
                save.selectedTuning = (save.selectedTuning + 1) % 3;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            TransmissionMode tm = (TransmissionMode)save.selectedTransmission;
            MakeArcadeButton(left.transform, $"GEARBOX: {tm.ToString().ToUpperInvariant()} (AT / MT 切替)", new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.54f), CyanAccent, () =>
            {
                PlayClick();
                save.selectedTransmission = (save.selectedTransmission + 1) % 2;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            CourseId cid = (CourseId)save.selectedCourse;
            CourseDescriptor cd = CourseLayouts.GetInfo(cid);
            MakeArcadeButton(left.transform, $"COURSE: {cd.DisplayName}", new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.40f), cd.ThemeColor, () =>
            {
                PlayClick();
                save.selectedCourse = (save.selectedCourse + 1) % 3;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            float best = SaveDataManager.GetBestTime(cid);
            string bestStr = best > 0f ? FormatTime(best) : "--:--.---";
            MakeText(left.transform, $"コースベスト: {bestStr}   |   {cd.Subtitle}", 15, new Color(0.85f, 0.92f, 1.0f), TextAnchor.MiddleLeft, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.24f));

            MakeArcadeButton(root.transform, "BACK  |  戻る", new Vector2(0.04f, 0.05f), new Vector2(0.28f, 0.15f), new Color(0.55f, 0.65f, 0.8f), () =>
            {
                PlayClick();
                NavigateTo(_pendingMode == GameModeType.Story ? ScreenState.StorySelect : ScreenState.Title);
            });

            MakeArcadeButton(root.transform, "RACE START  |  首都高へ出撃！", new Vector2(0.54f, 0.05f), new Vector2(0.96f, 0.15f), RedAccent, () =>
            {
                PlayClick();
                if (_pendingMode == GameModeType.Story && _pendingEpisode != null)
                {
                    _dialogueLineIdx = 0;
                    NavigateTo(ScreenState.StoryIntro);
                }
                else if (_pendingMode == GameModeType.TimeAttack)
                {
                    RaceDirector.Instance?.StartTimeAttack();
                    NavigateTo(ScreenState.Racing);
                }
                else
                {
                    RaceDirector.Instance?.StartArcadeRace();
                    NavigateTo(ScreenState.Racing);
                }
            });
        }

        // ------------------------------------------------------------------
        // SCREEN 5: OPTIONS & CHARACTER PROFILE / PARTNER SELECT / KEY CONFIG
        // ------------------------------------------------------------------
        private void BuildOptionsView()
        {
            GameObject root = MakePanel("OptionsView");
            MakeBackdropTint(root.transform, new Color(0.02f, 0.03f, 0.08f, 0.90f));
            MakeText(root.transform, "OPTIONS & CHARACTER SETTINGS", 30, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.89f), new Vector2(0.75f, 0.96f), useNumFont: true);

            // Tabs
            string[] tabs = { "キャラ・プロフィール", "画質・ゲーム設定", "キーコンフィグ (KB/PAD)" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int ti = t;
                MakeArcadeButton(root.transform, tabs[t], new Vector2(0.04f + t * 0.31f, 0.80f), new Vector2(0.33f + t * 0.31f, 0.87f), _optionsTab == t ? AmberAccent : new Color(0.28f, 0.42f, 0.65f), () =>
                {
                    PlayClick();
                    _optionsTab = ti;
                    NavigateTo(ScreenState.Options);
                }, fontSize: 16);
            }

            if (_optionsTab == 0)
            {
                BuildCharacterSettingsTab(root.transform);
            }
            else if (_optionsTab == 1)
            {
                BuildGraphicsTab(root.transform);
            }
            else
            {
                BuildKeyConfigTab(root.transform);
            }

            MakeArcadeButton(root.transform, "SAVE & BACK  |  保存して戻る", new Vector2(0.04f, 0.04f), new Vector2(0.32f, 0.12f), CyanAccent, () =>
            {
                PlayClick();
                SaveDataManager.Save();
                GraphicsConfigurator.Instance?.ApplyAll();
                NavigateTo(ScreenState.Title);
            });
        }

        private void BuildCharacterSettingsTab(Transform parent)
        {
            SavePayload save = SaveDataManager.Data;
            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(save.partnerCharId);

            SlantedCardGraphic card = MakeCard(parent, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.77f), CardDark, partner.GetThemeColor());
            MakeRawImage(card.transform, LoadCharTex(partner.id), new Vector2(0.04f, 0.08f), new Vector2(0.34f, 0.92f), true);

            MakeText(card.transform, $"現在のパートナー: {partner.name}  [{partner.title}]", 26, Color.white, TextAnchor.MiddleLeft, new Vector2(0.38f, 0.80f), new Vector2(0.95f, 0.91f));
            MakeText(card.transform, $"{partner.personality}\n{partner.bio}", 17, new Color(0.86f, 0.93f, 1.0f), TextAnchor.UpperLeft, new Vector2(0.38f, 0.58f), new Vector2(0.95f, 0.79f));

            // Partner switcher (all 13 heroines selectable right away or previewed cleanly!)
            MakeArcadeButton(card.transform, "◀ 前のキャラ", new Vector2(0.38f, 0.42f), new Vector2(0.65f, 0.54f), CyanAccent, () =>
            {
                CyclePartner(-1);
            });
            MakeArcadeButton(card.transform, "次のキャラ ▶", new Vector2(0.67f, 0.42f), new Vector2(0.94f, 0.54f), CyanAccent, () =>
            {
                CyclePartner(1);
            });

            // Editable Driver Name preset/input
            MakeText(card.transform, $"ドライバー名: {save.driverName}", 20, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.38f, 0.25f), new Vector2(0.68f, 0.36f));
            MakeArcadeButton(card.transform, "パートナー名にする", new Vector2(0.68f, 0.25f), new Vector2(0.94f, 0.36f), AmberAccent, () =>
            {
                PlayClick();
                save.driverName = partner.name;
                SaveDataManager.Save();
                NavigateTo(ScreenState.Options);
            }, fontSize: 15);

            string cutLabel = save.cutInState == (int)AssistState.On ? "ON (表示)" : "OFF (非表示)";
            MakeArcadeButton(card.transform, $"レース中美少女カットイン演出: {cutLabel}", new Vector2(0.38f, 0.09f), new Vector2(0.94f, 0.21f), new Color(0.76f, 0.56f, 1.0f), () =>
            {
                PlayClick();
                save.cutInState = save.cutInState == (int)AssistState.On ? (int)AssistState.Off : (int)AssistState.On;
                SaveDataManager.Save();
                NavigateTo(ScreenState.Options);
            });
        }

        private void BuildGraphicsTab(Transform parent)
        {
            GameSettingsData s = SaveDataManager.Data.settings;
            SlantedCardGraphic card = MakeCard(parent, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.77f), CardDark, CyanAccent);

            MakeArcadeButton(card.transform, $"難易度: {(DifficultyLevel)s.difficulty}", new Vector2(0.05f, 0.74f), new Vector2(0.47f, 0.87f), AmberAccent, () =>
            {
                s.difficulty = (s.difficulty + 1) % 3;
                RefreshOptions();
            });
            MakeArcadeButton(card.transform, $"ステアアシスト: {(AssistState)s.assist}", new Vector2(0.53f, 0.74f), new Vector2(0.95f, 0.87f), CyanAccent, () =>
            {
                s.assist = (s.assist + 1) % 2;
                RefreshOptions();
            });

            MakeArcadeButton(card.transform, $"画質プリセット: {(QualityTier)s.qualityTier}", new Vector2(0.05f, 0.56f), new Vector2(0.47f, 0.69f), CyanAccent, () =>
            {
                s.qualityTier = (s.qualityTier + 1) % 3;
                RefreshOptions();
            });
            MakeArcadeButton(card.transform, $"画面モード: {(FullscreenState)s.fullscreen}", new Vector2(0.53f, 0.56f), new Vector2(0.95f, 0.69f), CyanAccent, () =>
            {
                s.fullscreen = (s.fullscreen + 1) % 2;
                RefreshOptions();
            });

            MakeArcadeButton(card.transform, $"目標FPS: {s.targetFps} fps", new Vector2(0.05f, 0.38f), new Vector2(0.47f, 0.51f), AmberAccent, () =>
            {
                s.targetFps = s.targetFps == 60 ? 120 : (s.targetFps == 120 ? 30 : 60);
                RefreshOptions();
            });
            MakeArcadeButton(card.transform, $"VSync: {(VSyncState)s.vsync}", new Vector2(0.53f, 0.38f), new Vector2(0.95f, 0.51f), CyanAccent, () =>
            {
                s.vsync = (s.vsync + 1) % 2;
                RefreshOptions();
            });

            MakeArcadeButton(card.transform, $"Bloom発光: {(AssistState)s.bloom}", new Vector2(0.05f, 0.20f), new Vector2(0.47f, 0.33f), new Color(0.76f, 0.56f, 1.0f), () =>
            {
                s.bloom = (s.bloom + 1) % 2;
                RefreshOptions();
            });
            MakeArcadeButton(card.transform, $"Motion Blur: {(AssistState)s.motionBlur}", new Vector2(0.53f, 0.20f), new Vector2(0.95f, 0.33f), new Color(0.76f, 0.56f, 1.0f), () =>
            {
                s.motionBlur = (s.motionBlur + 1) % 2;
                RefreshOptions();
            });

            string api = GraphicsConfigurator.Instance != null ? GraphicsConfigurator.Instance.GetApiSummary() : SystemInfo.graphicsDeviceType.ToString();
            MakeText(card.transform, $"アクティブ描画API: {api}", 18, new Color(0.42f, 0.95f, 0.68f), TextAnchor.MiddleCenter, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.16f));
        }

        private void BuildKeyConfigTab(Transform parent)
        {
            SlantedCardGraphic card = MakeCard(parent, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.77f), CardDark, AmberAccent);
            InputActionId[] acts =
            {
                InputActionId.Throttle, InputActionId.Brake, InputActionId.SteerLeft, InputActionId.SteerRight,
                InputActionId.ShiftUp, InputActionId.ShiftDown, InputActionId.Handbrake, InputActionId.PassFlash
            };

            for (int i = 0; i < acts.Length; i++)
            {
                InputActionId a = acts[i];
                float yTop = 0.92f - i * 0.105f;
                string kb = InputHub.Instance != null ? InputHub.Instance.GetBindingLabel(a, InputDeviceKind.Keyboard) : "-";
                string pd = InputHub.Instance != null ? InputHub.Instance.GetBindingLabel(a, InputDeviceKind.Gamepad) : "-";

                MakeText(card.transform, a.ToString().ToUpperInvariant(), 17, Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, yTop - 0.085f), new Vector2(0.28f, yTop));
                MakeArcadeButton(card.transform, $"KEY: {kb}", new Vector2(0.30f, yTop - 0.085f), new Vector2(0.61f, yTop), CyanAccent, () =>
                {
                    InputHub.Instance?.BeginRebind(a, InputDeviceKind.Keyboard, _ => NavigateTo(ScreenState.Options));
                }, fontSize: 15);
                MakeArcadeButton(card.transform, $"PAD: {pd}", new Vector2(0.64f, yTop - 0.085f), new Vector2(0.95f, yTop), AmberAccent, () =>
                {
                    InputHub.Instance?.BeginRebind(a, InputDeviceKind.Gamepad, _ => NavigateTo(ScreenState.Options));
                }, fontSize: 15);
            }
        }

        // ------------------------------------------------------------------
        // SCREEN 6: RACE HUD (Vector Tacho + Battle Bar + Minimap + Girl Cut-In)
        // ------------------------------------------------------------------
        private void BuildRaceHud()
        {
            _hudPanel = MakePanel("RaceHudPanel", autoReplace: false);

            // Top-center WMMT-style dual-wing battle bar + remaining distance
            _battleBar = new GameObject("BattleBar", typeof(RectTransform), typeof(BattleBarGraphic)).GetComponent<BattleBarGraphic>();
            _battleBar.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_battleBar.rectTransform, new Vector2(0.30f, 0.89f), new Vector2(0.70f, 0.945f));

            _gapText = MakeText(_hudPanel.transform, "GAP 0.0m", 19, Color.white, TextAnchor.MiddleCenter, new Vector2(0.34f, 0.84f), new Vector2(0.66f, 0.89f), useNumFont: true);
            _remainText = MakeText(_hudPanel.transform, "残り 3.60 km", 22, AmberAccent, TextAnchor.MiddleRight, new Vector2(0.73f, 0.88f), new Vector2(0.97f, 0.95f));
            _timerText = MakeText(_hudPanel.transform, "00:00.000", 26, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.88f), new Vector2(0.28f, 0.95f), useNumFont: true);

            // Rival portrait mini-badge near top-center
            _hudRivalFace = MakeRawImage(_hudPanel.transform, null, new Vector2(0.23f, 0.84f), new Vector2(0.295f, 0.96f), true);

            // Bottom-left minimap
            _minimap = new GameObject("ShutoMinimap", typeof(RectTransform), typeof(MinimapGraphic)).GetComponent<MinimapGraphic>();
            _minimap.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_minimap.rectTransform, new Vector2(0.025f, 0.04f), new Vector2(0.185f, 0.28f));

            // Bottom-right custom arcade radial tachometer + digital km/h + gear
            _tacho = new GameObject("ArcadeTacho", typeof(RectTransform), typeof(ArcadeTachoGraphic)).GetComponent<ArcadeTachoGraphic>();
            _tacho.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_tacho.rectTransform, new Vector2(0.76f, 0.02f), new Vector2(0.98f, 0.38f));

            _gearText = MakeText(_tacho.transform, "1", 44, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.34f, 0.56f), new Vector2(0.66f, 0.82f), useNumFont: true);
            _speedText = MakeText(_tacho.transform, "0", 54, Color.white, TextAnchor.MiddleCenter, new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.54f), useNumFont: true);
            MakeText(_tacho.transform, "km/h", 16, CyanAccent, TextAnchor.MiddleCenter, new Vector2(0.30f, 0.14f), new Vector2(0.70f, 0.26f), useNumFont: true);
            _boostText = MakeText(_tacho.transform, "BOOST +0.0", 14, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.16f, 0.02f), new Vector2(0.84f, 0.14f), useNumFont: true);

            // Countdown text
            _countdownText = MakeText(_hudPanel.transform, "", 96, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.30f, 0.38f), new Vector2(0.70f, 0.65f), useNumFont: true);

            // Dynamic Anime Heroine In-Race Cut-In Toast (left-middle)
            _cutInBanner = MakeCard(_hudPanel.transform, new Vector2(0.02f, 0.35f), new Vector2(0.36f, 0.50f), CardDark, CyanAccent).gameObject;
            _cutInFace = MakeRawImage(_cutInBanner.transform, null, new Vector2(0.02f, 0.06f), new Vector2(0.24f, 0.94f), true);
            _cutInName = MakeText(_cutInBanner.transform, "", 16, CyanAccent, TextAnchor.UpperLeft, new Vector2(0.26f, 0.60f), new Vector2(0.95f, 0.92f));
            _cutInQuote = MakeText(_cutInBanner.transform, "", 16, Color.white, TextAnchor.MiddleLeft, new Vector2(0.26f, 0.10f), new Vector2(0.96f, 0.60f));
            _cutInBanner.SetActive(false);

            _hudPanel.SetActive(false);
        }

        private void UpdateRaceHud()
        {
            RaceDirector rd = RaceDirector.Instance;
            if (rd == null || rd.PlayerVehicle == null)
            {
                return;
            }

            Vehicle.ArcadeVehiclePhysics p = rd.PlayerVehicle;
            _tacho.RpmNormalized = Mathf.Clamp01(p.Rpm / Mathf.Max(4000f, p.RedlineRpm));
            _tacho.BoostBar = p.BoostBar;
            _tacho.SetVerticesDirty();

            if (_speedText != null)
            {
                _speedText.text = Mathf.RoundToInt(p.SpeedKmh).ToString();
            }

            if (_gearText != null)
            {
                _gearText.text = p.IsReversing ? "R" : p.CurrentGear.ToString();
            }
            _boostText.text = $"BOOST {(p.BoostBar >= 0f ? "+" : "")}{p.BoostBar:0.00} BAR";

            _timerText.text = FormatTime(rd.ElapsedTime);
            _remainText.text = $"残り {(rd.RemainingMeters / 1000f):0.00} km";

            bool hasRival = rd.RivalVehicle != null;
            _battleBar.gameObject.SetActive(hasRival);
            _hudRivalFace.gameObject.SetActive(hasRival && rd.ActiveRivalChar != null);

            if (hasRival)
            {
                _battleBar.GapMeters = rd.GapMeters;
                _battleBar.SetVerticesDirty();
                string side = rd.GapMeters >= 0f ? "LEAD" : "BEHIND";
                _gapText.text = $"{side} {Mathf.Abs(rd.GapMeters):0.0}m";
                if (rd.ActiveRivalChar != null)
                {
                    _hudRivalFace.texture = LoadCharTex(rd.ActiveRivalChar.id);
                }
            }
            else
            {
                _gapText.text = "TIME ATTACK";
            }

            if (_minimap != null)
            {
                _minimap.UpdateMarkers(p.transform.position, hasRival ? rd.RivalVehicle.transform.position : Vector3.zero, hasRival);
            }

            if (rd.Phase == RacePhase.Countdown)
            {
                _countdownText.text = rd.CountdownTimer > 0.2f ? Mathf.CeilToInt(rd.CountdownTimer).ToString() : "GO!";
            }
            else
            {
                _countdownText.text = "";
            }

            bool showCutIn = rd.ActiveCutInTimer > 0f && !string.IsNullOrEmpty(rd.ActiveCutInCharId);
            _cutInBanner.SetActive(showCutIn);
            if (showCutIn)
            {
                CharacterProfileEntry ch = GameDataCatalog.GetCharacter(rd.ActiveCutInCharId);
                _cutInFace.texture = LoadCharTex(ch.id);
                _cutInName.text = ch.name;
                _cutInQuote.text = rd.ActiveCutInText;
            }
        }

        private void BuildPauseOverlay()
        {
            GameObject root = MakePanel("PauseOverlay");
            MakeBackdropTint(root.transform, new Color(0.01f, 0.02f, 0.05f, 0.72f));
            MakeText(root.transform, "PAUSED", 58, CyanAccent, TextAnchor.MiddleCenter, new Vector2(0.30f, 0.65f), new Vector2(0.70f, 0.80f), useNumFont: true);

            MakeArcadeButton(root.transform, "RESUME  |  再開", new Vector2(0.34f, 0.48f), new Vector2(0.66f, 0.58f), CyanAccent, () => NavigateTo(ScreenState.Racing));
            MakeArcadeButton(root.transform, "OPTIONS  |  設定", new Vector2(0.34f, 0.35f), new Vector2(0.66f, 0.45f), AmberAccent, () => NavigateTo(ScreenState.Options));
            MakeArcadeButton(root.transform, "TITLE  |  タイトルへ", new Vector2(0.34f, 0.22f), new Vector2(0.66f, 0.32f), RedAccent, () => NavigateTo(ScreenState.Title));
        }

        private void BuildResultView()
        {
            RaceDirector rd = RaceDirector.Instance;
            GameObject root = MakePanel("ResultView");
            MakeBackdropTint(root.transform, new Color(0.02f, 0.03f, 0.08f, 0.88f));

            ResultOutcome outc = rd != null ? rd.LastOutcome : ResultOutcome.TimeFinish;
            string head = outc == ResultOutcome.Victory ? "WIN!!" : (outc == ResultOutcome.Defeat ? "LOSE..." : (outc == ResultOutcome.NewRecord ? "NEW RECORD!" : "FINISH!"));
            Color col = outc == ResultOutcome.Defeat ? RedAccent : AmberAccent;

            CharacterProfileEntry showChar = rd != null && rd.ActiveRivalChar != null
                ? rd.ActiveRivalChar
                : GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);

            MakeRawImage(root.transform, LoadCharTex(showChar.id), new Vector2(0.58f, 0.06f), new Vector2(0.95f, 0.92f), true);
            MakeText(root.transform, head, 72, col, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.72f), new Vector2(0.58f, 0.90f), useNumFont: true);

            string summary = rd != null
                ? $"TIME: {FormatTime(rd.ElapsedTime)}\nGAP: {(rd.GapMeters >= 0f ? "+" : "")}{rd.GapMeters:0.0} m\nS1: {FormatTime(rd.Sector1Time)}  |  S2: {FormatTime(rd.Sector2Time)}"
                : "";
            MakeText(root.transform, summary, 24, Color.white, TextAnchor.UpperLeft, new Vector2(0.06f, 0.44f), new Vector2(0.56f, 0.70f));

            string epText = "";
            if (rd != null && rd.ActiveEpisode != null)
            {
                string[] lines = outc == ResultOutcome.Victory ? rd.ActiveEpisode.winLines : rd.ActiveEpisode.loseLines;
                if (lines != null && lines.Length > 0) epText = string.Join("\n", lines);
            }
            MakeText(root.transform, epText, 20, CyanAccent, TextAnchor.UpperLeft, new Vector2(0.06f, 0.24f), new Vector2(0.56f, 0.43f));

            MakeArcadeButton(root.transform, "RETRY  |  もう一度", new Vector2(0.06f, 0.08f), new Vector2(0.28f, 0.17f), AmberAccent, () =>
            {
                if (rd == null) return;
                if (rd.ActiveMode == GameModeType.Story && rd.ActiveEpisode != null) rd.StartStoryRace(rd.ActiveEpisode);
                else if (rd.ActiveMode == GameModeType.TimeAttack) rd.StartTimeAttack();
                else rd.StartArcadeRace();
                NavigateTo(ScreenState.Racing);
            });
            MakeArcadeButton(root.transform, "TITLE  |  タイトルへ", new Vector2(0.31f, 0.08f), new Vector2(0.53f, 0.17f), CyanAccent, () => NavigateTo(ScreenState.Title));
        }

        // ------------------------------------------------------------------
        // HELPERS
        // ------------------------------------------------------------------
        private void RefreshOptions()
        {
            PlayClick();
            SaveDataManager.Save();
            GraphicsConfigurator.Instance?.ApplyAll();
            NavigateTo(ScreenState.Options);
        }

        private void CyclePartner(int delta)
        {
            PlayClick();
            IReadOnlyList<CharacterProfileEntry> list = GameDataCatalog.Characters;
            int idx = 0;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].id == SaveDataManager.Data.partnerCharId)
                {
                    idx = i;
                    break;
                }
            }

            idx = (idx + delta + list.Count) % list.Count;
            SaveDataManager.Data.partnerCharId = list[idx].id;
            SaveDataManager.Save();
            NavigateTo(ScreenState.Options);
        }

        private void ApplySelectedCar(CarSpecEntry car)
        {
            SaveDataManager.Data.selectedCarId = car.id;
            SaveDataManager.Data.selectedColorHex = car.defaultColor;
            SaveDataManager.Save();
            RaceDirector.Instance?.ShowGaragePreview(car.id, GameDataCatalog.ParseHexColor(car.defaultColor, Color.white));
            NavigateTo(ScreenState.CarCourseSelect);
        }

        private void SyncCarIndexFromSave()
        {
            IReadOnlyList<CarSpecEntry> cars = GameDataCatalog.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i].id == SaveDataManager.Data.selectedCarId)
                {
                    _carIndex = i;
                    return;
                }
            }
        }

        private void LoadFonts()
        {
            _jpFont = Resources.Load<Font>("Fonts/NotoSansJP-Bold");
            _numFont = Resources.Load<Font>("Fonts/ChakraPetch-BoldItalic");

            if (_jpFont == null)
            {
                _jpFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_numFont == null)
            {
                _numFont = _jpFont;
            }
        }

        private Texture2D LoadCharTex(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return null;
            if (_charTexCache.TryGetValue(charId, out Texture2D cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>($"Characters/{charId}");
            _charTexCache[charId] = tex;
            return tex;
        }

        private Texture2D LoadCarTex(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return null;
            if (_carTexCache.TryGetValue(carId, out Texture2D cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>($"CarThumbnails/{carId}");
            _carTexCache[carId] = tex;
            return tex;
        }

        private void BuildCanvas()
        {
            GameObject cObj = new GameObject("ArcadeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cObj.transform.SetParent(transform, false);
            _canvas = cObj.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = cObj.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.matchWidthOrHeight = 0.5f;

            if (PhysicsCompat.FindFirst<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private GameObject MakePanel(string name, bool autoReplace = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_canvas.transform, false);
            SetAnchors(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            if (autoReplace)
            {
                _activePanel = go;
            }
            return go;
        }

        private void MakeBackdropTint(Transform parent, Color col)
        {
            Image img = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            SetAnchors(img.rectTransform, Vector2.zero, Vector2.one);
            img.color = col;
            img.raycastTarget = false;
        }

        private SlantedCardGraphic MakeCard(Transform parent, Vector2 aMin, Vector2 aMax, Color fill, Color border)
        {
            SlantedCardGraphic c = new GameObject("Card", typeof(RectTransform), typeof(SlantedCardGraphic)).GetComponent<SlantedCardGraphic>();
            c.transform.SetParent(parent, false);
            SetAnchors(c.rectTransform, aMin, aMax);
            c.color = fill;
            c.BorderColor = border;
            c.SkewPixels = 16f;
            c.raycastTarget = false;
            c.SetVerticesDirty();
            return c;
        }

        private void MakeArcadeButton(Transform parent, string label, Vector2 aMin, Vector2 aMax, Color accent, Action onClick, int fontSize = 18)
        {
            SlantedCardGraphic card = MakeCard(parent, aMin, aMax, CardDark, accent);
            card.raycastTarget = true;
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.onClick.AddListener(() => onClick?.Invoke());
            MakeText(card.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
        }

        private void MakeColorButton(Transform parent, Color col, Vector2 aMin, Vector2 aMax, Action onClick)
        {
            Image img = new GameObject("Swatch", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            SetAnchors(img.rectTransform, aMin, aMax);
            img.color = col;
            img.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private RawImage MakeRawImage(Transform parent, Texture tex, Vector2 aMin, Vector2 aMax, bool keepAspect)
        {
            // Wrap inside an anchored slot GameObject so AspectRatioFitter never expands outside aMin/aMax!
            GameObject slot = new GameObject("ArtSlot", typeof(RectTransform));
            slot.transform.SetParent(parent, false);
            SetAnchors(slot.GetComponent<RectTransform>(), aMin, aMax);

            RawImage ri = new GameObject("Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            ri.transform.SetParent(slot.transform, false);
            SetAnchors(ri.rectTransform, Vector2.zero, Vector2.one);
            ri.texture = tex;
            ri.raycastTarget = false;

            if (keepAspect && tex != null)
            {
                AspectRatioFitter fit = ri.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = tex.width / Mathf.Max(1f, tex.height);
            }

            return ri;
        }

        private Text MakeText(Transform parent, string content, int size, Color col, TextAnchor align, Vector2 aMin, Vector2 aMax, bool useNumFont = false)
        {
            Text t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            SetAnchors(t.rectTransform, aMin, aMax);
            t.font = useNumFont ? _numFont : _jpFont;
            t.fontSize = size;
            t.color = col;
            t.alignment = align;
            t.text = content;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static string FormatTime(float sec)
        {
            int mins = Mathf.FloorToInt(sec / 60f);
            float rem = sec - mins * 60f;
            return $"{mins:00}:{rem:00.000}";
        }

        private static void PlayClick()
        {
            AudioDirector.Instance?.PlaySfx("UI_Confirm", 0.7f);
        }
    }
}
