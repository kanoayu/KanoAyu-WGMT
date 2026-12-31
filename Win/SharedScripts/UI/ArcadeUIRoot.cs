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

        // Live Race HUD widgets (Authentic WMMT layout)
        private ArcadeTachoGraphic _tacho;
        private WmmtShiftGateGraphic _shiftGate;
        private TurnSignGraphic _turnSign;
        private MinimapGraphic _minimap;
        private Text _speedText;
        private Text _gearText;
        private Text _specText;
        private Text _driverHudText;
        private Text _transModeText;
        private Text _timerText;
        private Text _remainDistText;
        private Text _timeLeftText;
        private Text _gapText;
        private Text _gapLabelText;
        private Text _rivalCarPlateText;
        private Text _rivalNameHudText;
        private Text _countdownText;
        private Text _extendToastText;
        private Text _camHudText;
        private float _camToastTimer;
        private float _smoothedTurnDeg;
        private RawImage _hudPartnerFace;
        private RawImage _hudRivalFace;
        private GameObject _rivalBox;
        private RectTransform _rivalMarker;
        private Text _rivalMarkerText;
        private GameObject _cutInBanner;
        private RawImage _cutInFace;
        private Text _cutInQuote;

        // Selection state
        private int _storyIndex;
        private int _carIndex;
        private int _dialogueLineIdx;
        private StoryEpisodeEntry _pendingEpisode;
        private ResultOutcome _storyIntroOutcome = ResultOutcome.None;
        private GameModeType _pendingMode = GameModeType.Arcade;
        private int _optionsTab; // 0 = Character/Profile, 1 = Graphics, 2 = KeyConfig

        private readonly Dictionary<string, Texture2D> _charTexCache = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> _carTexCache = new Dictionary<string, Texture2D>();

        private static readonly Color CyanAccent = new Color(0.18f, 0.80f, 1.0f, 1.0f);
        private static readonly Color AmberAccent = new Color(1.0f, 0.66f, 0.16f, 1.0f);
        private static readonly Color RedAccent = new Color(1.0f, 0.25f, 0.34f, 1.0f);
        private static readonly Color CardDark = new Color(0.045f, 0.065f, 0.125f, 0.90f);
        private static readonly Color MirrorTint = new Color(0.82f, 0.76f, 1.0f, 1.0f);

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
                    BuildStoryIntroView(_pendingEpisode, _storyIntroOutcome);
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

        public void NotifyCameraSwitched()
        {
            _camToastTimer = 1.8f;
            UpdateCamHudLabel();
        }

        private void UpdateCamHudLabel()
        {
            if (_camHudText == null)
            {
                return;
            }

            string label = Vehicle.RaceCameraRig.Instance != null
                ? Vehicle.RaceCameraRig.Instance.GetViewLabel()
                : "標準チェイス";
            _camHudText.text = $"CAM [C/V]: {label}";
        }

        private static void QuitGame()
        {
            PlayClick();
            SaveDataManager.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (InputHub.Instance != null && InputHub.Instance.FullscreenTogglePressed)
            {
                PlayClick();
                GraphicsConfigurator.Instance?.ToggleFullscreen();
                if (_screen == ScreenState.Options)
                {
                    NavigateTo(ScreenState.Options);
                }
            }

            if (_camToastTimer > 0f)
            {
                _camToastTimer = Mathf.Max(0f, _camToastTimer - Time.unscaledDeltaTime);
            }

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
            RaceDirector rd = RaceDirector.Instance;
            if (rd != null && rd.ActiveMode == GameModeType.Story && rd.ActiveEpisode != null)
            {
                _pendingEpisode = rd.ActiveEpisode;
                _storyIntroOutcome = outcome;
                _dialogueLineIdx = 0;
                NavigateTo(ScreenState.StoryIntro);
                return;
            }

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

            MakeArcadeButton(root.transform, "STORY MODE   |   ストーリーモード", new Vector2(0.05f, 0.50f), new Vector2(0.46f, 0.58f), CyanAccent, () =>
            {
                PlayClick();
                _pendingMode = GameModeType.Story;
                NavigateTo(ScreenState.StorySelect);
            });

            MakeArcadeButton(root.transform, "ARCADE MODE   |   アーケード対戦", new Vector2(0.05f, 0.40f), new Vector2(0.46f, 0.48f), AmberAccent, () =>
            {
                PlayClick();
                _pendingMode = GameModeType.Arcade;
                NavigateTo(ScreenState.CarCourseSelect);
            });

            MakeArcadeButton(root.transform, "TIME ATTACK   |   タイムアタック", new Vector2(0.05f, 0.30f), new Vector2(0.46f, 0.38f), new Color(0.32f, 0.95f, 0.62f), () =>
            {
                PlayClick();
                _pendingMode = GameModeType.TimeAttack;
                NavigateTo(ScreenState.CarCourseSelect);
            });

            MakeArcadeButton(root.transform, "OPTIONS / PROFILE   |   キャラ・設定", new Vector2(0.05f, 0.20f), new Vector2(0.46f, 0.28f), new Color(0.76f, 0.56f, 1.0f), () =>
            {
                PlayClick();
                _optionsTab = 0;
                NavigateTo(ScreenState.Options);
            });

            MakeArcadeButton(root.transform, "QUIT GAME   |   ゲーム終了", new Vector2(0.05f, 0.10f), new Vector2(0.46f, 0.18f), RedAccent, () =>
            {
                QuitGame();
            });

            string api = GraphicsConfigurator.Instance != null ? GraphicsConfigurator.Instance.GetApiSummary() : SystemInfo.graphicsDeviceType.ToString();
            MakeText(root.transform, $"API: {api}   |   Cmd+Enter: 画面切替   |   C / V: 視点切替", 13, new Color(0.75f, 0.85f, 0.98f, 0.88f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.02f), new Vector2(0.55f, 0.08f));
            Debug.Log("[WGMT] TitleView Ready");
        }

        // ------------------------------------------------------------------
        // SCREEN 2: STORY SELECT (12 Cute Rival Girls!)
        // ------------------------------------------------------------------
        private void BuildStorySelectView()
        {
            GameObject root = MakePanel("StorySelectView");
            MakeBackdropTint(root.transform, new Color(0.02f, 0.03f, 0.08f, 0.86f));
            MakeText(root.transform, "STORY MODE — 美少女ライバル選択 (全13話)", 28, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.885f), new Vector2(0.55f, 0.96f));

            SavePayload save = SaveDataManager.Data;
            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(save.partnerCharId);

            // Direct Partner Switcher right on Story Select header!
            MakeArcadeButton(root.transform, "◀", new Vector2(0.57f, 0.885f), new Vector2(0.62f, 0.96f), partner.GetThemeColor(), () => CyclePartner(-1, ScreenState.StorySelect), fontSize: 18);
            MakeArcadeButton(root.transform, $"PARTNER: {partner.name}", new Vector2(0.625f, 0.885f), new Vector2(0.905f, 0.96f), partner.GetThemeColor(), () => CyclePartner(1, ScreenState.StorySelect), fontSize: 16);
            MakeArcadeButton(root.transform, "▶", new Vector2(0.91f, 0.885f), new Vector2(0.96f, 0.96f), partner.GetThemeColor(), () => CyclePartner(1, ScreenState.StorySelect), fontSize: 18);

            StoryEpisodeEntry ep = GameDataCatalog.Episodes[Mathf.Clamp(_storyIndex, 0, GameDataCatalog.Episodes.Count - 1)];
            CharacterProfileEntry rival = GameDataCatalog.GetCharacter(ep.rivalCharId);
            PartnerEpisodeScript pScript = ep.GetScriptForPartner(partner.id);
            CarSpecEntry rivalCar = GameDataCatalog.GetCar(ep.rivalCarId);
            bool cleared = save.clearedEpisodes >= ep.episode;
            bool isMirror = pScript != null && pScript.isMirror;

            // Episode list strip (left — compact spacing for all 13 episodes!)
            float step = 0.0565f;
            for (int i = 0; i < GameDataCatalog.Episodes.Count; i++)
            {
                int idx = i;
                StoryEpisodeEntry item = GameDataCatalog.Episodes[i];
                bool isSel = i == _storyIndex;
                bool isDone = save.clearedEpisodes >= item.episode;
                bool rowMirror = item.rivalCharId == partner.id;
                float yTop = 0.858f - i * step;
                Color border = isSel ? AmberAccent : (rowMirror ? new Color(0.86f, 0.44f, 1.0f) : (isDone ? new Color(0.32f, 0.95f, 0.62f) : new Color(0.28f, 0.42f, 0.62f)));
                string tag = rowMirror ? "◆ " : (isDone ? "★ " : "");
                string epLabel = item.episode == 13 ? "EX" : $"EP.{item.episode:00}";
                MakeArcadeButton(root.transform, $"{tag}{epLabel}  {item.rivalName} — {item.title}", new Vector2(0.04f, yTop - 0.0495f), new Vector2(0.42f, yTop), border, () =>
                {
                    PlayClick();
                    _storyIndex = idx;
                    NavigateTo(ScreenState.StorySelect);
                }, fontSize: 13);
            }

            // Right Rival Girl Card
            Color cardBorder = isMirror ? new Color(0.86f, 0.44f, 1.0f) : rival.GetThemeColor();
            SlantedCardGraphic card = MakeCard(root.transform, new Vector2(0.45f, 0.14f), new Vector2(0.96f, 0.86f), CardDark, cardBorder);
            RawImage rImg = MakeRawImage(card.transform, LoadCharTex(rival.id), new Vector2(0.03f, 0.06f), new Vector2(0.45f, 0.94f), true);
            if (isMirror) rImg.color = MirrorTint;

            string statusTxt = isMirror ? "MIRROR MATCH ★ 同キャラ対決！" : (cleared ? "CLEARED ★" : "CHALLENGE");
            string headTag = ep.episode == 13 ? "EX.13" : $"EP.{ep.episode:00}";
            string displayName = isMirror && !string.IsNullOrEmpty(pScript.mirrorRivalName) ? pScript.mirrorRivalName : rival.name;
            string displayTitle = isMirror && !string.IsNullOrEmpty(pScript.mirrorRivalTitle) ? pScript.mirrorRivalTitle : rival.title;

            MakeText(card.transform, $"{headTag}  {ep.subtitle}   [{statusTxt}]", 15, isMirror ? new Color(0.94f, 0.56f, 1.0f) : AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.48f, 0.84f), new Vector2(0.96f, 0.94f));
            MakeText(card.transform, displayName, 36, Color.white, TextAnchor.MiddleLeft, new Vector2(0.48f, 0.72f), new Vector2(0.96f, 0.84f));
            MakeText(card.transform, $"{displayTitle}  |  {rival.personality}", 16, CyanAccent, TextAnchor.MiddleLeft, new Vector2(0.48f, 0.64f), new Vector2(0.96f, 0.72f));

            string previewLine = (pScript != null && pScript.introLines != null && pScript.introLines.Length > 0) ? pScript.introLines[0] : rival.bio;
            MakeText(card.transform, $"シナリオ予告:\n{previewLine}", 16, new Color(0.92f, 0.95f, 1.0f), TextAnchor.UpperLeft, new Vector2(0.48f, 0.45f), new Vector2(0.95f, 0.63f));

            MakeRawImage(card.transform, LoadCarTex(rivalCar.id), new Vector2(0.48f, 0.20f), new Vector2(0.93f, 0.44f), true);
            MakeText(card.transform, $"愛車: {rivalCar.DisplayTitle} [{rivalCar.code}]   目標: {ep.targetPs} PS  |  {CourseLayouts.GetInfo(ep.GetCourseId()).DisplayName}", 15, AmberAccent, TextAnchor.MiddleLeft, new Vector2(0.48f, 0.10f), new Vector2(0.96f, 0.19f));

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
                _storyIntroOutcome = ResultOutcome.None;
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
            PartnerEpisodeScript pScript = ep.GetScriptForPartner(partner.id);
            bool isMirror = pScript != null && pScript.isMirror;

            string[] lines = outcome == ResultOutcome.None
                ? (pScript != null ? pScript.introLines : ep.introLines)
                : (outcome == ResultOutcome.Victory
                    ? (pScript != null ? pScript.winLines : ep.winLines)
                    : (pScript != null ? pScript.loseLines : ep.loseLines));
            int idx = Mathf.Clamp(_dialogueLineIdx, 0, Mathf.Max(0, lines.Length - 1));
            string line = (lines != null && lines.Length > 0) ? lines[idx] : "……さあ、行こう！";

            bool partnerSpeaking = !string.IsNullOrEmpty(partner.shortName)
                && line.StartsWith(partner.shortName + "「", StringComparison.Ordinal);

            // Dual anime heroine stage (Left: Player Partner, Right: Rival / Mirror Rival)
            RawImage leftImg = MakeRawImage(root.transform, LoadCharTex(partner.id), new Vector2(0.04f, 0.22f), new Vector2(0.40f, 0.94f), true);
            RawImage rightImg = MakeRawImage(root.transform, LoadCharTex(rival.id), new Vector2(0.60f, 0.22f), new Vector2(0.96f, 0.94f), true);

            leftImg.color = partnerSpeaking ? Color.white : new Color(0.58f, 0.58f, 0.64f, 1f);
            Color rBase = isMirror ? MirrorTint : Color.white;
            rightImg.color = partnerSpeaking ? new Color(rBase.r * 0.58f, rBase.g * 0.58f, rBase.b * 0.62f, 1f) : rBase;

            // Nameplates under each portrait
            string rightName = isMirror && !string.IsNullOrEmpty(pScript.mirrorRivalName) ? pScript.mirrorRivalName : rival.name;
            AddOutline(MakeText(root.transform, partner.name, 19, partner.GetThemeColor(), TextAnchor.MiddleCenter, new Vector2(0.05f, 0.24f), new Vector2(0.39f, 0.29f)));
            AddOutline(MakeText(root.transform, rightName, 19, isMirror ? new Color(0.90f, 0.58f, 1.0f) : rival.GetThemeColor(), TextAnchor.MiddleCenter, new Vector2(0.61f, 0.24f), new Vector2(0.95f, 0.29f)));

            // Center Episode Title Card
            string epHead = outcome == ResultOutcome.None
                ? (ep.episode == 13 ? "EX EPISODE 13" : $"EPISODE {ep.episode:00}")
                : (outcome == ResultOutcome.Victory ? "EPILOGUE  —  WIN!" : "EPILOGUE  —  RETRY");
            MakeText(root.transform, epHead, 24, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.34f, 0.78f), new Vector2(0.66f, 0.86f), useNumFont: true);
            MakeText(root.transform, ep.title, 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.33f, 0.68f), new Vector2(0.67f, 0.79f));
            MakeText(root.transform, isMirror ? "MIRROR VS" : "VS", isMirror ? 40 : 56, isMirror ? new Color(0.90f, 0.52f, 1.0f) : RedAccent, TextAnchor.MiddleCenter, new Vector2(0.36f, 0.48f), new Vector2(0.64f, 0.64f), useNumFont: true);

            Color dlgBorder = partnerSpeaking ? partner.GetThemeColor() : (isMirror ? new Color(0.86f, 0.44f, 1.0f) : rival.GetThemeColor());
            SlantedCardGraphic dlg = MakeCard(root.transform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.24f), CardDark, dlgBorder);
            MakeText(dlg.transform, line, 23, Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.20f), new Vector2(0.76f, 0.88f));

            bool hasMore = lines != null && _dialogueLineIdx < lines.Length - 1;
            string btnLabel = hasMore
                ? "NEXT  ▸"
                : (outcome == ResultOutcome.None ? "GO TO HIGHWAY!  ▸" : "RESULT  ▸");
            MakeArcadeButton(dlg.transform, btnLabel, new Vector2(0.77f, 0.22f), new Vector2(0.95f, 0.78f), AmberAccent, () =>
            {
                PlayClick();
                if (hasMore)
                {
                    _dialogueLineIdx++;
                    NavigateTo(ScreenState.StoryIntro);
                    return;
                }

                if (outcome != ResultOutcome.None)
                {
                    _storyIntroOutcome = ResultOutcome.None;
                    NavigateTo(ScreenState.Result);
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
            MakeArcadeButton(left.transform, $"GEARBOX: {tm.ToString().ToUpperInvariant()} (AT / MT 切替)", new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.54f), CyanAccent, () =>
            {
                PlayClick();
                save.selectedTransmission = (save.selectedTransmission + 1) % 2;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            string[] balLabels = { "HG (コーナリング重視)", "B (バランス)", "DG (湾岸最高速重視)" };
            int balIdx = Mathf.Clamp(save.selectedBalance, 0, 2);
            MakeArcadeButton(left.transform, $"SETTING: {balLabels[balIdx]}", new Vector2(0.06f, 0.32f), new Vector2(0.94f, 0.42f), new Color(0.95f, 0.44f, 0.66f), () =>
            {
                PlayClick();
                save.selectedBalance = (save.selectedBalance + 1) % 3;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            CourseId cid = (CourseId)save.selectedCourse;
            CourseDescriptor cd = CourseLayouts.GetInfo(cid);
            MakeArcadeButton(left.transform, $"COURSE: {cd.DisplayName}", new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.30f), cd.ThemeColor, () =>
            {
                PlayClick();
                save.selectedCourse = (save.selectedCourse + 1) % 3;
                SaveDataManager.Save();
                NavigateTo(ScreenState.CarCourseSelect);
            });

            float best = SaveDataManager.GetBestTime(cid);
            string bestStr = best > 0f ? FormatTime(best) : "--:--.---";
            MakeText(left.transform, $"コースベスト: {bestStr}   |   {cd.Subtitle}", 15, new Color(0.85f, 0.92f, 1.0f), TextAnchor.MiddleLeft, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.18f));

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
                    _storyIntroOutcome = ResultOutcome.None;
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
                InputActionId.ShiftUp, InputActionId.ShiftDown, InputActionId.Handbrake, InputActionId.PassFlash,
                InputActionId.CameraSwitch
            };

            for (int i = 0; i < acts.Length; i++)
            {
                InputActionId a = acts[i];
                float yTop = 0.94f - i * 0.097f;
                string kb = InputHub.Instance != null ? InputHub.Instance.GetBindingLabel(a, InputDeviceKind.Keyboard) : "-";
                string pd = InputHub.Instance != null ? InputHub.Instance.GetBindingLabel(a, InputDeviceKind.Gamepad) : "-";

                MakeText(card.transform, a.ToString().ToUpperInvariant(), 16, Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, yTop - 0.078f), new Vector2(0.28f, yTop));
                MakeArcadeButton(card.transform, $"KEY: {kb}", new Vector2(0.30f, yTop - 0.078f), new Vector2(0.61f, yTop), CyanAccent, () =>
                {
                    InputHub.Instance?.BeginRebind(a, InputDeviceKind.Keyboard, _ => NavigateTo(ScreenState.Options));
                }, fontSize: 14);
                MakeArcadeButton(card.transform, $"PAD: {pd}", new Vector2(0.64f, yTop - 0.078f), new Vector2(0.95f, yTop), AmberAccent, () =>
                {
                    InputHub.Instance?.BeginRebind(a, InputDeviceKind.Gamepad, _ => NavigateTo(ScreenState.Options));
                }, fontSize: 14);
            }
        }

        // ------------------------------------------------------------------
        // SCREEN 6: AUTHENTIC WMMT RACE HUD
        // ------------------------------------------------------------------
        private void BuildRaceHud()
        {
            _hudPanel = MakePanel("RaceHudPanel", autoReplace: false);

            // 1. TOP-LEFT: "till goal" + huge slanted km + metallic TOTAL TIME pill
            AddOutline(MakeText(_hudPanel.transform, "till goal", 21, Color.white, TextAnchor.LowerLeft, new Vector2(0.032f, 0.925f), new Vector2(0.24f, 0.975f), useNumFont: true));
            _remainDistText = AddOutline(MakeText(_hudPanel.transform, "11.7", 52, Color.white, TextAnchor.MiddleLeft, new Vector2(0.032f, 0.840f), new Vector2(0.200f, 0.935f), useNumFont: true));
            AddOutline(MakeText(_hudPanel.transform, "km", 28, Color.white, TextAnchor.LowerLeft, new Vector2(0.155f, 0.850f), new Vector2(0.24f, 0.915f), useNumFont: true));

            // Flat sibling text inside ttRim so sub-box never occludes Unity Canvas label ordering
            MakeSolidBox(_hudPanel.transform, new Vector2(0.024f, 0.778f), new Vector2(0.205f, 0.842f), new Color(0.76f, 0.82f, 0.90f, 0.94f));
            MakeSolidBox(_hudPanel.transform, new Vector2(0.027f, 0.812f), new Vector2(0.202f, 0.839f), new Color(0.14f, 0.17f, 0.23f, 0.95f));
            MakeSolidBox(_hudPanel.transform, new Vector2(0.027f, 0.781f), new Vector2(0.202f, 0.810f), new Color(0.05f, 0.07f, 0.11f, 0.97f));
            MakeText(_hudPanel.transform, "TOTAL TIME", 11, Color.white, TextAnchor.MiddleCenter, new Vector2(0.028f, 0.812f), new Vector2(0.201f, 0.840f), useNumFont: true).horizontalOverflow = HorizontalWrapMode.Overflow;
            _timerText = MakeText(_hudPanel.transform, "00' 00\" 000", 16, new Color(0.94f, 0.99f, 1.0f), TextAnchor.MiddleCenter, new Vector2(0.028f, 0.780f), new Vector2(0.201f, 0.812f), useNumFont: true);
            _remainDistText.verticalOverflow = VerticalWrapMode.Overflow;
            _remainDistText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _timerText.verticalOverflow = VerticalWrapMode.Overflow;
            _timerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Clickable CAM [C/V] pill directly beneath TOTAL TIME
            Image camBtnBg = MakeSolidBox(_hudPanel.transform, new Vector2(0.024f, 0.728f), new Vector2(0.205f, 0.768f), new Color(0.06f, 0.10f, 0.18f, 0.88f));
            camBtnBg.raycastTarget = true;
            Button camBtn = camBtnBg.gameObject.AddComponent<Button>();
            camBtn.onClick.AddListener(() =>
            {
                PlayClick();
                Vehicle.RaceCameraRig.Instance?.CycleViewMode();
                NotifyCameraSwitched();
            });
            _camHudText = MakeText(camBtnBg.transform, "CAM [C/V]: 標準チェイス", 12, CyanAccent, TextAnchor.MiddleCenter, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            _camHudText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 2. TOP-CENTER: Iconic Blue/Red Highway Turn-Direction Sign
            _turnSign = new GameObject("TurnSign", typeof(RectTransform), typeof(TurnSignGraphic)).GetComponent<TurnSignGraphic>();
            _turnSign.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_turnSign.rectTransform, new Vector2(0.458f, 0.720f), new Vector2(0.542f, 0.865f));
            _turnSign.raycastTarget = false;

            _extendToastText = AddOutline(MakeText(_hudPanel.transform, "", 28, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.32f, 0.65f), new Vector2(0.68f, 0.72f), useNumFont: true));

            // 3. TOP-RIGHT: Framed Partner/Rival Pair Box + Car Model Plate + ADVANTAGE gap + VS BATTLE badge
            _rivalBox = new GameObject("RivalHudBox", typeof(RectTransform));
            _rivalBox.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_rivalBox.GetComponent<RectTransform>(), new Vector2(0.80f, 0.72f), new Vector2(0.985f, 0.975f));

            MakeSolidBox(_rivalBox.transform, new Vector2(0.10f, 0.60f), new Vector2(0.98f, 0.97f), new Color(0.88f, 0.42f, 0.66f, 0.95f));
            MakeSolidBox(_rivalBox.transform, new Vector2(0.118f, 0.615f), new Vector2(0.962f, 0.955f), new Color(0.07f, 0.09f, 0.14f, 0.94f));
            _hudPartnerFace = MakeRawImage(_rivalBox.transform, null, new Vector2(0.125f, 0.625f), new Vector2(0.53f, 0.945f), true);
            _hudRivalFace = MakeRawImage(_rivalBox.transform, null, new Vector2(0.55f, 0.625f), new Vector2(0.955f, 0.945f), true);
            _rivalNameHudText = AddOutline(MakeText(_rivalBox.transform, "", 12, Color.white, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.50f), new Vector2(0.98f, 0.61f)));

            Image carPlate = MakeSolidBox(_rivalBox.transform, new Vector2(0.05f, 0.31f), new Vector2(0.98f, 0.50f), new Color(0.86f, 0.90f, 0.96f, 0.95f));
            MakeSolidBox(carPlate.transform, new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.94f), new Color(0.05f, 0.06f, 0.09f, 0.96f));
            _rivalCarPlateText = MakeText(carPlate.transform, "", 14, Color.white, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), useNumFont: true);

            _gapLabelText = AddOutline(MakeText(_rivalBox.transform, "ADVANTAGE", 13, new Color(1.0f, 0.28f, 0.28f), TextAnchor.MiddleRight, new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.31f), useNumFont: true));
            _gapText = AddOutline(MakeText(_rivalBox.transform, "-34 m", 28, new Color(1.0f, 0.30f, 0.24f), TextAnchor.MiddleRight, new Vector2(0.10f, 0.08f), new Vector2(0.96f, 0.24f), useNumFont: true));
            _gapLabelText.verticalOverflow = VerticalWrapMode.Overflow;
            _gapLabelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _gapText.verticalOverflow = VerticalWrapMode.Overflow;
            _gapText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Image vsBadge = MakeSolidBox(_rivalBox.transform, new Vector2(0.18f, 0.00f), new Vector2(0.98f, 0.10f), new Color(0.22f, 0.62f, 0.96f, 0.95f));
            MakeText(vsBadge.transform, "VS BATTLE", 12, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, useNumFont: true);

            // 4. 3D World-to-Screen Rival Overhead Diamond Marker (▼ + distance)
            GameObject mkGo = new GameObject("RivalOverheadMarker", typeof(RectTransform));
            mkGo.transform.SetParent(_hudPanel.transform, false);
            _rivalMarker = mkGo.GetComponent<RectTransform>();
            _rivalMarker.sizeDelta = new Vector2(90f, 44f);
            _rivalMarkerText = AddOutline(MakeText(mkGo.transform, "▼\n34m", 17, new Color(1.0f, 0.84f, 0.22f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, useNumFont: true));
            mkGo.SetActive(false);

            // 5. UPPER-LEFT/CENTER: Frameless WMMT Character Portrait + Outlined Speech Strip
            _cutInBanner = new GameObject("WmmtCutIn", typeof(RectTransform));
            _cutInBanner.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_cutInBanner.GetComponent<RectTransform>(), new Vector2(0.04f, 0.46f), new Vector2(0.84f, 0.73f));

            Image portraitRim = MakeSolidBox(_cutInBanner.transform, new Vector2(0.00f, 0.04f), new Vector2(0.19f, 0.96f), new Color(0.24f, 0.80f, 1.0f, 0.92f));
            MakeSolidBox(portraitRim.transform, new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.975f), new Color(0.04f, 0.06f, 0.12f, 0.92f));
            _cutInFace = MakeRawImage(portraitRim.transform, null, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), true);
            MakeSolidBox(_cutInBanner.transform, new Vector2(0.205f, 0.37f), new Vector2(0.98f, 0.61f), new Color(0.03f, 0.05f, 0.10f, 0.68f));
            _cutInQuote = AddOutline(MakeText(_cutInBanner.transform, "", 21, Color.white, TextAnchor.MiddleLeft, new Vector2(0.22f, 0.30f), new Vector2(0.97f, 0.68f)));
            _cutInQuote.gameObject.transform.SetAsLastSibling();
            _cutInQuote.horizontalOverflow = HorizontalWrapMode.Overflow;
            _cutInQuote.verticalOverflow = VerticalWrapMode.Overflow;
            _cutInBanner.SetActive(false);

            // 6. BOTTOM-LEFT: H-Pattern Chrome Shift Gate + Forward-Up Local Highway Radar + TIME countdown
            _shiftGate = new GameObject("ShiftGate", typeof(RectTransform), typeof(WmmtShiftGateGraphic)).GetComponent<WmmtShiftGateGraphic>();
            _shiftGate.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_shiftGate.rectTransform, new Vector2(0.022f, 0.075f), new Vector2(0.126f, 0.255f));
            _shiftGate.raycastTarget = false;
            _transModeText = AddOutline(MakeText(_hudPanel.transform, "6AT", 26, new Color(0.45f, 0.84f, 1.0f), TextAnchor.MiddleCenter, new Vector2(0.020f, 0.015f), new Vector2(0.128f, 0.078f), useNumFont: true));

            _minimap = new GameObject("ShutoMinimap", typeof(RectTransform), typeof(RectMask2D), typeof(MinimapGraphic)).GetComponent<MinimapGraphic>();
            _minimap.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_minimap.rectTransform, new Vector2(0.138f, 0.080f), new Vector2(0.258f, 0.278f));
            _minimap.raycastTarget = false;

            AddOutline(MakeText(_hudPanel.transform, "TIME", 18, Color.white, TextAnchor.LowerLeft, new Vector2(0.136f, 0.018f), new Vector2(0.190f, 0.072f), useNumFont: true));
            _timeLeftText = AddOutline(MakeText(_hudPanel.transform, "275", 32, Color.white, TextAnchor.LowerLeft, new Vector2(0.186f, 0.012f), new Vector2(0.270f, 0.080f), useNumFont: true));

            // 7. BOTTOM-RIGHT: Silver-Bezel Analog Tachometer (0..9) + Metallic Speed & Spec Bar
            _tacho = new GameObject("ArcadeTacho", typeof(RectTransform), typeof(ArcadeTachoGraphic)).GetComponent<ArcadeTachoGraphic>();
            _tacho.transform.SetParent(_hudPanel.transform, false);
            SetAnchors(_tacho.rectTransform, new Vector2(0.818f, 0.175f), new Vector2(0.985f, 0.455f));
            _tacho.raycastTarget = false;

            for (int n = 0; n <= 9; n++)
            {
                float a = (ArcadeTachoGraphic.StartDeg - ArcadeTachoGraphic.SweepDeg * (n / 9f)) * Mathf.Deg2Rad;
                float px = 0.5f + Mathf.Cos(a) * 0.295f;
                float py = 0.5f + Mathf.Sin(a) * 0.295f;
                Color nc = n >= 7 ? new Color(1.0f, 0.28f, 0.28f) : Color.white;
                MakeText(_tacho.transform, n.ToString(), 13, nc, TextAnchor.MiddleCenter, new Vector2(px - 0.08f, py - 0.08f), new Vector2(px + 0.08f, py + 0.08f), useNumFont: true);
            }

            Image speedRim = MakeSolidBox(_hudPanel.transform, new Vector2(0.700f, 0.018f), new Vector2(0.988f, 0.170f), new Color(0.82f, 0.86f, 0.92f, 0.96f));
            MakeSolidBox(speedRim.transform, new Vector2(0.012f, 0.055f), new Vector2(0.988f, 0.945f), new Color(0.11f, 0.13f, 0.17f, 0.94f));
            MakeSolidBox(speedRim.transform, new Vector2(0.495f, 0.08f), new Vector2(0.502f, 0.92f), new Color(0.72f, 0.78f, 0.86f, 0.80f));

            _gearText = AddOutline(MakeText(speedRim.transform, "3", 22, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.18f, 0.60f), new Vector2(0.36f, 0.94f), useNumFont: true));
            _speedText = AddOutline(MakeText(speedRim.transform, "124", 44, Color.white, TextAnchor.MiddleRight, new Vector2(0.04f, 0.16f), new Vector2(0.44f, 0.74f), useNumFont: true));
            MakeText(speedRim.transform, "km/h", 14, new Color(0.86f, 0.92f, 0.98f), TextAnchor.MiddleCenter, new Vector2(0.14f, 0.02f), new Vector2(0.42f, 0.28f), useNumFont: true).verticalOverflow = VerticalWrapMode.Overflow;
            _gearText.verticalOverflow = VerticalWrapMode.Overflow;
            _speedText.verticalOverflow = VerticalWrapMode.Overflow;

            _driverHudText = MakeText(speedRim.transform, "天宮 凛", 20, Color.white, TextAnchor.MiddleCenter, new Vector2(0.52f, 0.44f), new Vector2(0.97f, 0.90f));
            _specText = MakeText(speedRim.transform, "600PS / B", 17, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.52f, 0.06f), new Vector2(0.97f, 0.44f), useNumFont: true);

            // Flat sibling text inside speedRim so nested Image never clips label layering
            _speedText.transform.SetAsLastSibling();
            _gearText.transform.SetAsLastSibling();
            _driverHudText.transform.SetAsLastSibling();
            _specText.transform.SetAsLastSibling();
            // Countdown text
            _countdownText = AddOutline(MakeText(_hudPanel.transform, "", 96, AmberAccent, TextAnchor.MiddleCenter, new Vector2(0.30f, 0.36f), new Vector2(0.70f, 0.62f), useNumFont: true));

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

            if (_shiftGate != null)
            {
                _shiftGate.ActiveGear = p.CurrentGear;
                _shiftGate.IsReverse = p.IsReversing;
                _shiftGate.SetVerticesDirty();
            }

            if (_transModeText != null)
            {
                int maxG = p.Spec != null ? p.Spec.gears : 6;
                string modeSuffix = p.Transmission == TransmissionMode.Manual ? "MT" : "AT";
                _transModeText.text = $"{maxG}{modeSuffix}";
            }

            if (_speedText != null)
            {
                _speedText.text = Mathf.RoundToInt(Mathf.Abs(p.SpeedKmh)).ToString();
            }

            if (_gearText != null)
            {
                _gearText.text = p.IsReversing ? "R" : p.CurrentGear.ToString();
            }

            if (_driverHudText != null)
            {
                _driverHudText.text = SaveDataManager.Data.driverName;
            }

            if (_specText != null)
            {
                int ps = p.Spec != null ? p.Spec.GetDisplayPs(p.Tier) : 600;
                string balTag = p.Balance == HandlingBalance.HandlingHG ? "HG" : (p.Balance == HandlingBalance.DangerousDG ? "DG" : "B");
                _specText.text = $"{ps}PS / {balTag}";
            }

            _timerText.text = FormatWmmtTime(rd.ElapsedTime);
            _remainDistText.text = $"{(rd.RemainingMeters / 1000f):0.0}";
            _timeLeftText.text = Mathf.CeilToInt(rd.RemainingTimeSec).ToString();

            UpdateTurnSignAhead(p);
            UpdateRivalHudAndMarker(rd);

            if (_minimap != null)
            {
                bool hasRival = rd.RivalVehicle != null;
                _minimap.UpdateMarkers(
                    p.SplineDistance,
                    p.LateralOffset,
                    p.YawOffsetDeg,
                    hasRival ? rd.RivalVehicle.SplineDistance : 0f,
                    hasRival ? rd.RivalVehicle.LateralOffset : 0f,
                    hasRival
                );
            }

            if (rd.Phase == RacePhase.Countdown)
            {
                _countdownText.text = rd.CountdownTimer > 0.25f ? Mathf.CeilToInt(rd.CountdownTimer).ToString() : "GO!";
            }
            else
            {
                _countdownText.text = "";
            }

            if (_extendToastText != null)
            {
                if (rd.TimeExtendToastTimer > 0f)
                {
                    _extendToastText.text = "CHECKPOINT!  TIME +45\"";
                }
                else if (_camToastTimer > 0f)
                {
                    string lbl = Vehicle.RaceCameraRig.Instance != null ? Vehicle.RaceCameraRig.Instance.GetViewLabel() : "";
                    _extendToastText.text = $"VIEW: {lbl}";
                }
                else
                {
                    _extendToastText.text = "";
                }
            }

            UpdateCamHudLabel();

            bool showCutIn = rd.ActiveCutInTimer > 0f && !string.IsNullOrEmpty(rd.ActiveCutInCharId);
            _cutInBanner.SetActive(showCutIn);
            if (showCutIn)
            {
                CharacterProfileEntry ch = GameDataCatalog.GetCharacter(rd.ActiveCutInCharId);
                _cutInFace.texture = LoadCharTex(ch.id);
                _cutInFace.color = rd.ActiveCutInIsMirrorRival ? MirrorTint : Color.white;
                _cutInQuote.text = rd.ActiveCutInText;
            }
        }

        private void UpdateTurnSignAhead(Vehicle.ArcadeVehiclePhysics player)
        {
            HighwaySpline sp = HighwayWorldBuilder.Instance?.ActiveSpline;
            if (_turnSign == null || sp == null || player == null)
            {
                return;
            }

            if (player.IsReversing)
            {
                _smoothedTurnDeg = 0f;
                _turnSign.TurnAngleDeg = 0f;
                _turnSign.SetVerticesDirty();
                return;
            }

            float playerDist = player.SplineDistance;
            float speedMs = Mathf.Max(0f, player.SpeedMs);
            float d0 = 18f;
            float dNear = Mathf.Clamp(45f + speedMs * 1.45f, 95f, 175f);
            float dMid = dNear * 0.65f;
            float dFar = Mathf.Clamp(90f + speedMs * 2.85f, 165f, 320f);

            Vector3 f0 = FlattenXZ(sp.SampleAtDistance(playerDist + d0).Forward);
            Vector3 fNear = FlattenXZ(sp.SampleAtDistance(playerDist + dNear).Forward);
            Vector3 fMid = FlattenXZ(sp.SampleAtDistance(playerDist + dMid).Forward);
            Vector3 fFar = FlattenXZ(sp.SampleAtDistance(playerDist + dFar).Forward);

            float nearDeg = Vector3.SignedAngle(f0, fNear, Vector3.up);
            float farDeg = Vector3.SignedAngle(fMid, fFar, Vector3.up);

            float targetDeg;
            if (Mathf.Abs(nearDeg) >= 7.5f)
            {
                bool sameSign = nearDeg * farDeg >= 0f;
                targetDeg = (!sameSign || Mathf.Abs(nearDeg) >= Mathf.Abs(farDeg) * 0.55f) ? nearDeg : farDeg;
            }
            else if (Mathf.Abs(nearDeg) >= 6.0f && nearDeg * farDeg < 0f)
            {
                // S-curve priority: show the immediate bend first
                targetDeg = nearDeg;
            }
            else
            {
                targetDeg = farDeg * 0.85f;
            }

            if (Time.deltaTime <= 0.0001f)
            {
                _smoothedTurnDeg = targetDeg;
            }
            else
            {
                _smoothedTurnDeg = Mathf.Lerp(_smoothedTurnDeg, targetDeg, 1f - Mathf.Exp(-10f * Time.deltaTime));
            }

            _turnSign.TurnAngleDeg = _smoothedTurnDeg;
            _turnSign.SetVerticesDirty();
        }

        private static Vector3 FlattenXZ(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private void UpdateRivalHudAndMarker(RaceDirector rd)
        {
            bool hasRival = rd.RivalVehicle != null;
            _rivalBox.SetActive(hasRival);

            if (!hasRival)
            {
                _rivalMarker.gameObject.SetActive(false);
                return;
            }

            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
            if (partner != null) _hudPartnerFace.texture = LoadCharTex(partner.id);
            if (rd.ActiveRivalChar != null)
            {
                _hudRivalFace.texture = LoadCharTex(rd.ActiveRivalChar.id);
                bool mirrorLook = rd.IsMirrorMatch || (partner != null && rd.ActiveRivalChar.id == partner.id);
                _hudRivalFace.color = mirrorLook ? MirrorTint : Color.white;
                _rivalNameHudText.text = rd.ActiveRivalDisplayName;
            }

            if (rd.ActiveRivalCarSpec != null)
            {
                _rivalCarPlateText.text = $"{rd.ActiveRivalCarSpec.make} {rd.ActiveRivalCarSpec.code}";
            }

            bool leading = rd.GapMeters >= 0f;
            _gapLabelText.text = leading ? "LEAD" : "ADVANTAGE";
            _gapText.text = $"{(leading ? "+" : "-")}{Mathf.Abs(rd.GapMeters):0} m";
            Color gc = leading ? new Color(0.28f, 0.92f, 1.0f) : new Color(1.0f, 0.30f, 0.24f);
            _gapText.color = gc;
            _gapLabelText.color = gc;
            _gapText.transform.SetAsLastSibling();
            _gapLabelText.transform.SetAsLastSibling();

            // Project rival car overhead position into normalized HUD space
            Camera cam = Camera.main;
            if (cam == null)
            {
                _rivalMarker.gameObject.SetActive(false);
                return;
            }

            Vector3 vp = cam.WorldToViewportPoint(rd.RivalVehicle.transform.position + Vector3.up * 2.1f);
            bool onScreen = vp.z > 2.5f && vp.z < 360f && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.08f && vp.y < 0.92f;
            _rivalMarker.gameObject.SetActive(onScreen);
            if (onScreen)
            {
                _rivalMarker.anchorMin = new Vector2(vp.x, vp.y);
                _rivalMarker.anchorMax = new Vector2(vp.x, vp.y);
                _rivalMarker.anchoredPosition = Vector2.zero;
                _rivalMarkerText.text = $"▼\n{Mathf.Abs(rd.GapMeters):0}m";
            }
        }

        private void BuildPauseOverlay()
        {
            GameObject root = MakePanel("PauseOverlay");
            MakeBackdropTint(root.transform, new Color(0.01f, 0.02f, 0.05f, 0.78f));
            MakeText(root.transform, "PAUSED", 56, CyanAccent, TextAnchor.MiddleCenter, new Vector2(0.30f, 0.69f), new Vector2(0.70f, 0.83f), useNumFont: true);

            string curView = Vehicle.RaceCameraRig.Instance != null ? Vehicle.RaceCameraRig.Instance.GetViewLabel() : "標準チェイス";
            MakeArcadeButton(root.transform, "RESUME  |  レース再開", new Vector2(0.32f, 0.56f), new Vector2(0.68f, 0.65f), CyanAccent, () => NavigateTo(ScreenState.Racing));
            MakeArcadeButton(root.transform, $"CAMERA  |  視点切替 ({curView})", new Vector2(0.32f, 0.45f), new Vector2(0.68f, 0.54f), new Color(0.32f, 0.95f, 0.62f), () =>
            {
                PlayClick();
                Vehicle.RaceCameraRig.Instance?.CycleViewMode();
                NotifyCameraSwitched();
                NavigateTo(ScreenState.Paused);
            });
            MakeArcadeButton(root.transform, "OPTIONS  |  設定", new Vector2(0.32f, 0.34f), new Vector2(0.68f, 0.43f), AmberAccent, () => NavigateTo(ScreenState.Options));
            MakeArcadeButton(root.transform, "TITLE  |  タイトルへ戻る", new Vector2(0.32f, 0.23f), new Vector2(0.68f, 0.32f), new Color(0.76f, 0.56f, 1.0f), () => NavigateTo(ScreenState.Title));
            MakeArcadeButton(root.transform, "QUIT GAME  |  ゲーム終了", new Vector2(0.32f, 0.12f), new Vector2(0.68f, 0.21f), RedAccent, () => QuitGame());
            MakeText(root.transform, "Cmd+Enter: フルスクリーン/ウィンドウ切替   |   C / V: 視点切替   |   Esc: 再開", 14, new Color(0.80f, 0.88f, 0.98f), TextAnchor.MiddleCenter, new Vector2(0.20f, 0.03f), new Vector2(0.80f, 0.09f));
        }

        private void BuildResultView()
        {
            RaceDirector rd = RaceDirector.Instance;
            GameObject root = MakePanel("ResultView");
            MakeBackdropTint(root.transform, new Color(0.02f, 0.03f, 0.08f, 0.88f));

            ResultOutcome outc = rd != null ? rd.LastOutcome : ResultOutcome.TimeFinish;
            string head = outc == ResultOutcome.Victory ? "WIN!!" : (outc == ResultOutcome.Defeat ? "LOSE..." : (outc == ResultOutcome.NewRecord ? "NEW RECORD!" : "FINISH!"));
            Color col = outc == ResultOutcome.Defeat ? RedAccent : AmberAccent;

            bool showPartner = outc == ResultOutcome.Victory || rd == null || rd.ActiveRivalChar == null;
            CharacterProfileEntry showChar = showPartner
                ? GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId)
                : rd.ActiveRivalChar;

            RawImage resImg = MakeRawImage(root.transform, LoadCharTex(showChar.id), new Vector2(0.58f, 0.06f), new Vector2(0.95f, 0.92f), true);
            if (!showPartner && rd != null && rd.IsMirrorMatch) resImg.color = MirrorTint;
            MakeText(root.transform, head, 72, col, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.72f), new Vector2(0.58f, 0.90f), useNumFont: true);

            string summary = rd != null
                ? $"TIME: {FormatTime(rd.ElapsedTime)}\nGAP: {(rd.GapMeters >= 0f ? "+" : "")}{rd.GapMeters:0.0} m\nS1: {FormatTime(rd.Sector1Time)}  |  S2: {FormatTime(rd.Sector2Time)}"
                : "";
            MakeText(root.transform, summary, 24, Color.white, TextAnchor.UpperLeft, new Vector2(0.06f, 0.44f), new Vector2(0.56f, 0.70f));

            string epText = "";
            if (rd != null && rd.ActiveStoryScript != null)
            {
                string[] lines = outc == ResultOutcome.Victory ? rd.ActiveStoryScript.winLines : rd.ActiveStoryScript.loseLines;
                if (lines != null && lines.Length > 0) epText = string.Join("\n", lines);
            }
            else if (rd != null && rd.ActiveEpisode != null)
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

        private void CyclePartner(int delta, ScreenState redrawScreen = ScreenState.Options)
        {
            PlayClick();
            IReadOnlyList<CharacterProfileEntry> list = GameDataCatalog.Characters;
            CharacterProfileEntry prev = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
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
            CharacterProfileEntry next = list[idx];
            SaveDataManager.Data.partnerCharId = next.id;
            if (string.IsNullOrEmpty(SaveDataManager.Data.driverName)
                || (prev != null && SaveDataManager.Data.driverName == prev.name))
            {
                SaveDataManager.Data.driverName = next.name;
            }
            SaveDataManager.Save();
            NavigateTo(redrawScreen);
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

        private static Image MakeSolidBox(Transform parent, Vector2 aMin, Vector2 aMax, Color col)
        {
            Image img = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            SetAnchors(img.rectTransform, aMin, aMax);
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static Text AddOutline(Text t)
        {
            Outline ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.92f);
            ol.effectDistance = new Vector2(2.2f, -2.2f);
            return t;
        }

        private static string FormatWmmtTime(float sec)
        {
            int mins = Mathf.FloorToInt(sec / 60f);
            int whole = Mathf.FloorToInt(sec - mins * 60f);
            int ms = Mathf.FloorToInt((sec - Mathf.Floor(sec)) * 1000f);
            return $"{mins:00}' {whole:00}\" {ms:000}";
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
