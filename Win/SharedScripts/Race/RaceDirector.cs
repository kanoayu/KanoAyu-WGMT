using System;
using UnityEngine;
using KanoAyuWGMT.Audio;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Input;
using KanoAyuWGMT.Vehicle;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Race
{
    public class RaceDirector : MonoBehaviour
    {
        public static RaceDirector Instance { get; private set; }

        public GameModeType ActiveMode { get; private set; } = GameModeType.None;
        public RacePhase Phase { get; private set; } = RacePhase.Garage;
        public CourseId ActiveCourse { get; private set; } = CourseId.WanganBayshore;
        public StoryEpisodeEntry ActiveEpisode { get; private set; }
        public CarSpecEntry ActivePlayerCarSpec { get; private set; }
        public CarSpecEntry ActiveRivalCarSpec { get; private set; }
        public CharacterProfileEntry ActiveRivalChar { get; private set; }
        public PartnerEpisodeScript ActiveStoryScript { get; private set; }
        public bool IsMirrorMatch => ActiveStoryScript != null && ActiveStoryScript.isMirror;
        public string ActiveRivalDisplayName =>
            IsMirrorMatch && !string.IsNullOrEmpty(ActiveStoryScript.mirrorRivalName)
                ? ActiveStoryScript.mirrorRivalName
                : (ActiveRivalChar != null ? ActiveRivalChar.name : "");
        public bool ActiveCutInIsMirrorRival { get; private set; }
        public ArcadeVehiclePhysics PlayerVehicle { get; private set; }
        public ArcadeVehiclePhysics RivalVehicle { get; private set; }

        public float CountdownTimer { get; private set; }
        public float ElapsedTime { get; private set; }
        public float RemainingMeters { get; private set; }
        public float RemainingTimeSec { get; private set; } = 275f;
        public float TimeExtendToastTimer { get; private set; }
        public float GapMeters { get; private set; }
        public HandlingBalance ActiveBalance { get; private set; } = HandlingBalance.BalancedB;
        public float Sector1Time { get; private set; }
        public float Sector2Time { get; private set; }
        public float Sector3Time { get; private set; }
        public ResultOutcome LastOutcome { get; private set; } = ResultOutcome.None;
        public RaceRewardSummary LastRewardSummary { get; private set; }
        public GaragePreviewAngle ActiveGarageAngle { get; private set; } = GaragePreviewAngle.FrontQuarter;
        public float PeakSpeedKmh { get; private set; }

        public string ActiveCutInCharId { get; private set; }
        public string ActiveCutInText { get; private set; }
        public float ActiveCutInTimer { get; private set; }

        public event Action<ResultOutcome> OnRaceFinished;

        private GameObject _garageStage;
        private GameObject _garageCarObj;
        private GameObject _vehiclesRoot;
        private float _courseRaceLen = 14800f;
        private int _checkpointsHit;
        private int _lastCountdownInt = 4;
        private bool _triggered300CutIn;
        private bool _triggeredOvertakeCutIn;
        private bool _triggeredRivalMidCutIn;
        private bool _wasBehind;

        private void Awake()
        {
            Instance = this;
        }

        public void ShowGaragePreview(string carId, Color paintColor, GaragePreviewAngle angle = GaragePreviewAngle.FrontQuarter)
        {
            CleanupRaceObjects();
            Phase = RacePhase.Garage;
            ActiveMode = GameModeType.None;
            ActiveGarageAngle = angle;

            if (_garageStage == null)
            {
                BuildGarageStage();
            }

            _garageStage.SetActive(true);

            if (_garageCarObj != null)
            {
                SafeDestroy(_garageCarObj);
            }

            CarSpecEntry spec = GameDataCatalog.GetCar(carId);
            ActivePlayerCarSpec = spec;
            Quaternion previewRot = angle == GaragePreviewAngle.RearQuarter
                ? Quaternion.Euler(0f, 168f, 0f)
                : Quaternion.identity;
            _garageCarObj = SpawnCarVisual(carId, paintColor, _garageStage.transform, Vector3.zero, previewRot);

            CarVisualRig rig = _garageCarObj != null ? _garageCarObj.GetComponent<CarVisualRig>() : null;
            if (rig != null)
            {
                CarGarageCard card = SaveDataManager.GetOrCreateCarCard(carId);
                rig.ApplyCustomization(card, paintColor);
            }

            RaceCameraRig.Instance?.SetGarageTarget(_garageStage.transform);
            AudioDirector.Instance?.StopEngine();
            AudioDirector.Instance?.PlayBgm("BGM_Garage_Midnight");
        }

        public void PreviewGarageDressUp(CarGarageCard previewCard, Color paintColor, GaragePreviewAngle angle)
        {
            if (previewCard == null)
            {
                return;
            }

            if (_garageCarObj == null || ActivePlayerCarSpec == null || ActivePlayerCarSpec.id != previewCard.carId || ActiveGarageAngle != angle)
            {
                ShowGaragePreview(previewCard.carId, paintColor, angle);
            }

            CarVisualRig rig = _garageCarObj != null ? _garageCarObj.GetComponent<CarVisualRig>() : null;
            if (rig != null)
            {
                rig.ApplyCustomization(previewCard, paintColor);
            }
        }

        public void StartStoryRace(StoryEpisodeEntry episode)
        {
            ActiveMode = GameModeType.Story;
            ActiveEpisode = episode;
            ActiveCourse = episode.GetCourseId();
            ActiveRivalChar = GameDataCatalog.GetCharacter(episode.rivalCharId);

            SavePayload save = SaveDataManager.Data;
            ActiveStoryScript = episode.GetScriptForPartner(save.partnerCharId);
            PlayStyleMode style = SaveDataManager.GetPlayStyle();
            CarGarageCard pCard = SaveDataManager.GetOrCreateCarCard(save.selectedCarId);
            TuningTier tier = style == PlayStyleMode.Beginner
                ? (TuningTier)Mathf.Max((int)TuningTier.Street600, save.selectedTuning)
                : TuningTier.Stock;
            int rivalProPs = WmmtProgressionSystem.GetProRivalPs(episode.episode);

            string rivalHex = episode.rivalColor;
            bool sameColorCar = save.selectedCarId == episode.rivalCarId
                && string.Equals(save.selectedColorHex, episode.rivalColor, StringComparison.OrdinalIgnoreCase);
            if ((IsMirrorMatch || sameColorCar) && ActiveStoryScript != null && !string.IsNullOrEmpty(ActiveStoryScript.mirrorRivalColor))
            {
                rivalHex = ActiveStoryScript.mirrorRivalColor;
            }
            else if (IsMirrorMatch)
            {
                rivalHex = "#181C26";
            }

            LaunchRace(
                save.selectedCarId,
                GameDataCatalog.ParseHexColor(save.selectedColorHex, Color.white),
                tier,
                (TransmissionMode)save.selectedTransmission,
                episode.rivalCarId,
                GameDataCatalog.ParseHexColor(rivalHex, Color.red),
                (DifficultyLevel)Mathf.Clamp(episode.difficulty, 0, 2),
                TrafficDensity.Normal,
                style,
                pCard,
                rivalProPs
            );
        }

        public void StartArcadeRace()
        {
            ActiveMode = GameModeType.Arcade;
            ActiveEpisode = null;
            ActiveStoryScript = null;
            SavePayload save = SaveDataManager.Data;
            ActiveCourse = (CourseId)save.selectedCourse;
            PlayStyleMode style = SaveDataManager.GetPlayStyle();
            CarGarageCard pCard = SaveDataManager.GetOrCreateCarCard(save.selectedCarId);
            DifficultyLevel diff = (DifficultyLevel)save.settings.difficulty;
            int diffDelta = diff == DifficultyLevel.Legend ? 30 : (diff == DifficultyLevel.Rookie ? -20 : 0);
            int rivalProPs = Mathf.Clamp(pCard.GetProHorsepower() + diffDelta, 300, 840);

            int rivalEp = UnityEngine.Random.Range(1, GameDataCatalog.Episodes.Count + 1);
            StoryEpisodeEntry ep = GameDataCatalog.GetEpisode(rivalEp);
            ActiveRivalChar = GameDataCatalog.GetCharacter(ep.rivalCharId);
            string rivalHex = (ActiveRivalChar != null && ActiveRivalChar.id == save.partnerCharId) ? "#1C2234" : ep.rivalColor;

            LaunchRace(
                save.selectedCarId,
                GameDataCatalog.ParseHexColor(save.selectedColorHex, Color.white),
                (TuningTier)save.selectedTuning,
                (TransmissionMode)save.selectedTransmission,
                ep.rivalCarId,
                GameDataCatalog.ParseHexColor(rivalHex, Color.red),
                diff,
                (TrafficDensity)save.selectedTraffic,
                style,
                pCard,
                rivalProPs
            );
        }

        public void StartTimeAttack()
        {
            ActiveMode = GameModeType.TimeAttack;
            ActiveEpisode = null;
            ActiveStoryScript = null;
            ActiveRivalChar = null;
            SavePayload save = SaveDataManager.Data;
            ActiveCourse = (CourseId)save.selectedCourse;
            PlayStyleMode style = SaveDataManager.GetPlayStyle();
            CarGarageCard pCard = SaveDataManager.GetOrCreateCarCard(save.selectedCarId);

            LaunchRace(
                save.selectedCarId,
                GameDataCatalog.ParseHexColor(save.selectedColorHex, Color.white),
                (TuningTier)save.selectedTuning,
                (TransmissionMode)save.selectedTransmission,
                null,
                Color.white,
                DifficultyLevel.Street,
                TrafficDensity.Off,
                style,
                pCard,
                300
            );
        }

        public void TriggerCutIn(string charId, string text, float duration = 3.2f, bool isMirrorRival = false)
        {
            if (SaveDataManager.Data.cutInState != (int)AssistState.On)
            {
                return;
            }

            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            ActiveCutInCharId = charId;
            ActiveCutInText = text;
            ActiveCutInTimer = duration;
            ActiveCutInIsMirrorRival = isMirrorRival;
        }

        public void ReturnToGarage(GaragePreviewAngle angle = GaragePreviewAngle.FrontQuarter)
        {
            SavePayload save = SaveDataManager.Data;
            ShowGaragePreview(save.selectedCarId, GameDataCatalog.ParseHexColor(save.selectedColorHex, Color.white), angle);
        }

        private void LaunchRace(
            string playerCarId,
            Color playerColor,
            TuningTier tier,
            TransmissionMode trans,
            string rivalCarId,
            Color rivalColor,
            DifficultyLevel diff,
            TrafficDensity traffic,
            PlayStyleMode style,
            CarGarageCard playerCard,
            int rivalProPs)
        {
            CleanupRaceObjects();
            if (_garageStage != null)
            {
                _garageStage.SetActive(false);
            }

            CourseDescriptor info = CourseLayouts.GetInfo(ActiveCourse);
            HighwayWorldBuilder.Instance?.BuildCourse(ActiveCourse);
            HighwaySpline spline = HighwayWorldBuilder.Instance?.ActiveSpline;
            _courseRaceLen = spline != null ? spline.TotalLength : info.RaceLengthMeters;

            _vehiclesRoot = new GameObject("RaceVehicles");
            _vehiclesRoot.transform.SetParent(transform, false);

            ActivePlayerCarSpec = GameDataCatalog.GetCar(playerCarId);
            ActiveBalance = (HandlingBalance)Mathf.Clamp(SaveDataManager.Data.selectedBalance, 0, 2);
            float rollKmh = ActiveCourse == CourseId.WanganBayshore ? 124f : 108f;

            int pPs = style == PlayStyleMode.Pro && playerCard != null ? playerCard.GetProHorsepower() : 0;
            int pHand = style == PlayStyleMode.Pro && playerCard != null ? playerCard.handlingStep : 0;
            PlayerVehicle = SpawnPhysicsCar(ActivePlayerCarSpec, playerColor, tier, trans, spline, 20f, -2.4f, "PlayerCar", style, pPs, pHand, playerCard);
            PlayerVehicle.SetBalance(ActiveBalance);
            ZeroInputs(PlayerVehicle);
            PlayerVehicle.StartRolling(rollKmh, 3);

            if (!string.IsNullOrEmpty(rivalCarId))
            {
                ActiveRivalCarSpec = GameDataCatalog.GetCar(rivalCarId);
                int rHand = Mathf.Clamp((rivalProPs - 300) / 54, 0, 10);
                RivalVehicle = SpawnPhysicsCar(ActiveRivalCarSpec, rivalColor, tier, TransmissionMode.Automatic, spline, 29f, 2.4f, "RivalCar", style, rivalProPs, rHand, null);
                ZeroInputs(RivalVehicle);
                RivalVehicle.StartRolling(rollKmh, 3);
                RivalAIDriver ai = RivalVehicle.gameObject.AddComponent<RivalAIDriver>();
                ai.Initialize(RivalVehicle, PlayerVehicle, spline, diff, 2.4f);
            }
            else
            {
                ActiveRivalCarSpec = null;
                RivalVehicle = null;
            }

            TrafficSpawner.Instance?.SpawnTraffic(spline, traffic);
            RaceCameraRig.Instance?.SetRaceTarget(PlayerVehicle);
            AudioDirector.Instance?.SetEngineProfile(ActivePlayerCarSpec.GetAudioProfile());
            AudioDirector.Instance?.PlayBgm(info.BgmTrack);

            Phase = RacePhase.Countdown;
            CountdownTimer = 3.2f;
            _lastCountdownInt = 4;
            ElapsedTime = 0f;
            PeakSpeedKmh = 0f;
            Sector1Time = 0f;
            Sector2Time = 0f;
            Sector3Time = 0f;
            RemainingMeters = _courseRaceLen;
            RemainingTimeSec = ActiveCourse == CourseId.WanganBayshore ? 300f : 275f;
            _checkpointsHit = 0;
            TimeExtendToastTimer = 0f;
            GapMeters = 0f;
            LastOutcome = ResultOutcome.None;
            LastRewardSummary = null;
            _triggered300CutIn = false;
            _triggeredOvertakeCutIn = false;
            _triggeredRivalMidCutIn = false;
            _wasBehind = true;

            CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
            if (partner != null)
            {
                TriggerCutIn(partner.id, partner.quoteStart, 2.8f);
            }
        }

        private void Update()
        {
            if (ActiveCutInTimer > 0f)
            {
                ActiveCutInTimer = Mathf.Max(0f, ActiveCutInTimer - Time.deltaTime);
            }

            if (TimeExtendToastTimer > 0f)
            {
                TimeExtendToastTimer = Mathf.Max(0f, TimeExtendToastTimer - Time.deltaTime);
            }

            if (Phase == RacePhase.Garage)
            {
                return;
            }

            if (InputHub.Instance != null && InputHub.Instance.CameraPressed)
            {
                RaceCameraRig.Instance?.CycleViewMode();
                AudioDirector.Instance?.PlaySfx("UI_Confirm", 0.7f);
                UI.ArcadeUIRoot.Instance?.NotifyCameraSwitched();
            }

            if (Phase == RacePhase.Countdown)
            {
                UpdateCountdown();
                PlayerVehicle?.SimulateFrame(Time.deltaTime);
                RivalVehicle?.SimulateFrame(Time.deltaTime);
                TrafficSpawner.Instance?.TickTraffic(Time.deltaTime);
                AudioDirector.Instance?.UpdateVehicleAudio(PlayerVehicle, Time.deltaTime);
                return;
            }

            if (Phase != RacePhase.Active)
            {
                AudioDirector.Instance?.UpdateVehicleAudio(PlayerVehicle, Time.deltaTime);
                return;
            }

            FeedPlayerInputs();
            RivalVehicle?.GetComponent<RivalAIDriver>()?.TickAI(Time.deltaTime);
            PlayerVehicle?.SimulateFrame(Time.deltaTime);
            RivalVehicle?.SimulateFrame(Time.deltaTime);
            TrafficSpawner.Instance?.TickTraffic(Time.deltaTime);

            ElapsedTime += Time.deltaTime;
            RemainingTimeSec = Mathf.Max(0f, RemainingTimeSec - Time.deltaTime);
            RemainingMeters = Mathf.Max(0f, _courseRaceLen - PlayerVehicle.TotalProgressMeters);
            TrackSectors();
            UpdateBattleDynamics();
            AudioDirector.Instance?.UpdateVehicleAudio(PlayerVehicle, Time.deltaTime);

            if (PlayerVehicle.TotalProgressMeters >= _courseRaceLen || RemainingTimeSec <= 0f)
            {
                FinishRace();
            }
        }

        private static void ZeroInputs(ArcadeVehiclePhysics car)
        {
            if (car == null)
            {
                return;
            }

            car.ThrottleInput = 0f;
            car.BrakeInput = 0f;
            car.SteerInput = 0f;
            car.HandbrakeInput = false;
            car.FlashInput = false;
            car.ControlsEnabled = false;
        }

        private void HoldCountdown()
        {
            ZeroInputs(PlayerVehicle);
            ZeroInputs(RivalVehicle);
        }

        private void UpdateCountdown()
        {
            HoldCountdown();
            CountdownTimer -= Time.deltaTime;
            int ceil = Mathf.CeilToInt(CountdownTimer);

            if (ceil < _lastCountdownInt && ceil >= 1 && ceil <= 3)
            {
                _lastCountdownInt = ceil;
                AudioDirector.Instance?.PlaySfx("Race_Countdown", 0.9f);
            }

            if (CountdownTimer <= 0f)
            {
                Phase = RacePhase.Active;
                AudioDirector.Instance?.PlaySfx("Race_Go", 1.0f);
                ZeroInputs(PlayerVehicle);
                ZeroInputs(RivalVehicle);
                if (PlayerVehicle != null) PlayerVehicle.ControlsEnabled = true;
                if (RivalVehicle != null) RivalVehicle.ControlsEnabled = true;
            }
        }

        private void FeedPlayerInputs()
        {
            InputHub inp = InputHub.Instance;
            if (PlayerVehicle == null || inp == null)
            {
                return;
            }

            PlayerVehicle.ThrottleInput = inp.Throttle;
            PlayerVehicle.BrakeInput = inp.Brake;
            PlayerVehicle.SteerInput = inp.Steer;
            PlayerVehicle.HandbrakeInput = inp.HandbrakeHeld;
            PlayerVehicle.FlashInput = inp.PassFlashHeld;

            if (inp.ShiftUpPressed)
            {
                PlayerVehicle.RequestShiftUp();
            }

            if (inp.ShiftDownPressed)
            {
                PlayerVehicle.RequestShiftDown();
            }
        }

        private void TrackSectors()
        {
            float p = PlayerVehicle.TotalProgressMeters;
            if (_checkpointsHit == 0 && p >= _courseRaceLen * 0.25f)
            {
                _checkpointsHit = 1;
                Sector1Time = ElapsedTime;
                RemainingTimeSec += 45f;
                TimeExtendToastTimer = 2.6f;
                AudioDirector.Instance?.PlaySfx("UI_Confirm", 0.9f);
            }

            if (_checkpointsHit == 1 && p >= _courseRaceLen * 0.50f)
            {
                _checkpointsHit = 2;
                Sector2Time = ElapsedTime;
                RemainingTimeSec += 45f;
                TimeExtendToastTimer = 2.6f;
                AudioDirector.Instance?.PlaySfx("UI_Confirm", 0.9f);
            }

            if (_checkpointsHit == 2 && p >= _courseRaceLen * 0.75f)
            {
                _checkpointsHit = 3;
                RemainingTimeSec += 45f;
                TimeExtendToastTimer = 2.6f;
                AudioDirector.Instance?.PlaySfx("UI_Confirm", 0.9f);
            }

            if (Sector3Time <= 0f && p >= _courseRaceLen) Sector3Time = ElapsedTime;
        }

        private void UpdateBattleDynamics()
        {
            if (PlayerVehicle == null)
            {
                return;
            }

            if (PlayerVehicle != null && PlayerVehicle.SpeedKmh > PeakSpeedKmh)
            {
                PeakSpeedKmh = PlayerVehicle.SpeedKmh;
            }

            if (!_triggered300CutIn && PlayerVehicle.SpeedKmh >= 300f)
            {
                _triggered300CutIn = true;
                CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
                if (partner != null)
                {
                    TriggerCutIn(partner.id, partner.quoteHighSpeed, 3.0f);
                }
            }

            if (RivalVehicle == null)
            {
                GapMeters = 0f;
                return;
            }

            GapMeters = PlayerVehicle.TotalProgressMeters - RivalVehicle.TotalProgressMeters;

            // WMMT-style slipstream draft boost when chasing directly behind rival
            if (GapMeters < -3f && GapMeters > -52f && Mathf.Abs(PlayerVehicle.LateralOffset - RivalVehicle.LateralOffset) < 2.8f)
            {
                PlayerVehicle.SetSlipstreamBoost(6.2f);
            }

            if (_wasBehind && GapMeters > 6f && !_triggeredOvertakeCutIn)
            {
                _triggeredOvertakeCutIn = true;
                CharacterProfileEntry partner = GameDataCatalog.GetCharacter(SaveDataManager.Data.partnerCharId);
                if (partner != null)
                {
                    TriggerCutIn(partner.id, partner.quoteOvertake, 2.8f);
                }
            }

            if (!_triggeredRivalMidCutIn
                && ElapsedTime >= 8.5f
                && Mathf.Abs(GapMeters) < 48f
                && ActiveCutInTimer <= 0f
                && ActiveStoryScript != null
                && ActiveRivalChar != null
                && !string.IsNullOrEmpty(ActiveStoryScript.rivalMidCutIn))
            {
                _triggeredRivalMidCutIn = true;
                TriggerCutIn(ActiveRivalChar.id, ActiveStoryScript.rivalMidCutIn, 3.2f, IsMirrorMatch);
            }

            _wasBehind = GapMeters < 0f;
        }

        private void FinishRace()
        {
            Phase = RacePhase.Finished;
            Sector3Time = ElapsedTime;

            ZeroInputs(PlayerVehicle);
            ZeroInputs(RivalVehicle);

            PlayStyleMode style = SaveDataManager.GetPlayStyle();
            if (ActiveMode == GameModeType.TimeAttack)
            {
                TimeAttackRecord rec = new TimeAttackRecord
                {
                    carId = ActivePlayerCarSpec.id,
                    carCode = ActivePlayerCarSpec.code,
                    timeSeconds = ElapsedTime,
                    sector1 = Sector1Time,
                    sector2 = Sector2Time,
                    sector3 = Sector3Time,
                    dateText = DateTime.Now.ToString("yyyy/MM/dd")
                };
                LastOutcome = SaveDataManager.AddTimeRecord(ActiveCourse, rec);
            }
            else
            {
                bool won = RemainingTimeSec > 0f && (RivalVehicle == null || GapMeters >= 0f);
                LastOutcome = won ? ResultOutcome.Victory : ResultOutcome.Defeat;

                if (won && ActiveMode == GameModeType.Story && ActiveEpisode != null && style == PlayStyleMode.Beginner)
                {
                    SaveDataManager.RecordStoryClear(ActiveEpisode.episode);
                }
            }

            RaceEvaluationContext evalCtx = new RaceEvaluationContext
            {
                Mode = ActiveMode,
                Style = style,
                Outcome = LastOutcome,
                Course = ActiveCourse,
                Car = ActivePlayerCarSpec,
                Difficulty = ActiveEpisode != null ? (DifficultyLevel)Mathf.Clamp(ActiveEpisode.difficulty, 0, 2) : (DifficultyLevel)SaveDataManager.Data.settings.difficulty,
                PeakSpeedKmh = PeakSpeedKmh,
                GapMeters = GapMeters,
                RemainingTimeSec = RemainingTimeSec,
                WallScrapeCount = PlayerVehicle != null ? PlayerVehicle.WallHitEvents : 0,
                TrafficHitCount = PlayerVehicle != null ? PlayerVehicle.TrafficHitEvents : 0,
                StoryEpisode = ActiveEpisode != null ? ActiveEpisode.episode : 0,
                WinStreak = SaveDataManager.Data.winStreak
            };
            LastRewardSummary = WmmtProgressionSystem.EvaluateRaceRewards(evalCtx);

            OnRaceFinished?.Invoke(LastOutcome);
        }

        private ArcadeVehiclePhysics SpawnPhysicsCar(
            CarSpecEntry spec,
            Color color,
            TuningTier tier,
            TransmissionMode trans,
            HighwaySpline spline,
            float dist,
            float lat,
            string objName,
            PlayStyleMode style,
            int proPs,
            int handlingStep,
            CarGarageCard dressCard)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(_vehiclesRoot.transform, false);
            CarVisualRig rig = go.AddComponent<CarVisualRig>();
            GameObject visual = SpawnCarVisual(spec.id, color, go.transform, Vector3.zero, Quaternion.identity);
            rig.InitializeFromModel(visual, color);

            if (dressCard != null)
            {
                rig.ApplyCustomization(dressCard, color);
            }

            ArcadeVehiclePhysics phys = go.AddComponent<ArcadeVehiclePhysics>();
            if (style == PlayStyleMode.Pro && proPs > 0)
            {
                phys.ConfigureProCard(spec, proPs, handlingStep, trans, rig, spline, dist, lat);
            }
            else
            {
                phys.Configure(spec, tier, trans, rig, spline, dist, lat);
            }

            return phys;
        }

        private GameObject SpawnCarVisual(string carId, Color color, Transform parent, Vector3 pos, Quaternion rot)
        {
            GameObject prefab = Resources.Load<GameObject>($"Prefabs/Cars/{carId}");
            if (prefab == null)
            {
                return GameObject.CreatePrimitive(PrimitiveType.Cube);
            }

            GameObject inst = Instantiate(prefab, parent);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            CarVisualRig tempRig = inst.GetComponent<CarVisualRig>();
            if (tempRig == null && parent == _garageStage?.transform)
            {
                tempRig = inst.AddComponent<CarVisualRig>();
                tempRig.InitializeFromModel(inst, color);
            }

            return inst;
        }

        private void BuildGarageStage()
        {
            _garageStage = new GameObject("MidnightGarageStage");
            _garageStage.transform.position = new Vector3(0f, -200f, 0f);

            Material tplLit = Resources.Load<Material>("Materials/Template_URP_Lit");
            Material tplEm = Resources.Load<Material>("Materials/Template_URP_Lit_Emissive") ?? tplLit;

            // Smooth polished dark concrete showroom floor (no bumpy road normal)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ShowroomFloor";
            floor.transform.SetParent(_garageStage.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            floor.transform.localScale = new Vector3(26f, 0.2f, 26f);
            if (tplLit != null)
            {
                Material fm = new Material(tplLit);
                if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", new Color(0.022f, 0.028f, 0.044f));
                if (fm.HasProperty("_Smoothness")) fm.SetFloat("_Smoothness", 0.78f);
                if (fm.HasProperty("_Metallic")) fm.SetFloat("_Metallic", 0.32f);
                floor.GetComponent<Renderer>().sharedMaterial = fm;
            }
            SafeDestroy(floor.GetComponent<Collider>());

            // Dark architectural backdrop walls enclosing the midnight underground bay
            Material wallMat = null;
            if (tplLit != null)
            {
                wallMat = new Material(tplLit);
                if (wallMat.HasProperty("_BaseColor")) wallMat.SetColor("_BaseColor", new Color(0.018f, 0.024f, 0.038f));
                if (wallMat.HasProperty("_Smoothness")) wallMat.SetFloat("_Smoothness", 0.28f);
                if (wallMat.HasProperty("_Metallic")) wallMat.SetFloat("_Metallic", 0.15f);
            }

            AddGarageBox("BackWall", new Vector3(0f, 4.0f, -9.5f), new Vector3(26f, 8.2f, 0.6f), wallMat);
            AddGarageBox("LeftWall", new Vector3(-12.5f, 4.0f, 0f), new Vector3(0.6f, 8.2f, 26f), wallMat);
            AddGarageBox("RightWall", new Vector3(12.5f, 4.0f, 0f), new Vector3(0.6f, 8.2f, 26f), wallMat);
            AddGarageBox("CeilingDeck", new Vector3(0f, 7.6f, 0f), new Vector3(26f, 0.5f, 26f), wallMat);

            // Concrete showroom pillars flanking the hero bay
            foreach (float px in new[] { -6.5f, 6.5f })
            {
                AddGarageBox($"Pillar_{px}", new Vector3(px, 3.8f, -6.2f), new Vector3(0.75f, 7.6f, 0.75f), wallMat);
                AddGarageBox($"PillarFront_{px}", new Vector3(px, 3.8f, 5.2f), new Vector3(0.75f, 7.6f, 0.75f), wallMat);
            }

            // Sleek overhead cyan & warm amber showroom LED light strips
            if (tplEm != null)
            {
                Material cyanLed = new Material(tplEm);
                cyanLed.EnableKeyword("_EMISSION");
                cyanLed.SetColor("_EmissionColor", new Color(0.22f, 0.78f, 1.0f) * 3.8f);
                if (cyanLed.HasProperty("_BaseColor")) cyanLed.SetColor("_BaseColor", new Color(0.35f, 0.85f, 1.0f));

                Material amberLed = new Material(tplEm);
                amberLed.EnableKeyword("_EMISSION");
                amberLed.SetColor("_EmissionColor", new Color(1.0f, 0.56f, 0.18f) * 3.2f);
                if (amberLed.HasProperty("_BaseColor")) amberLed.SetColor("_BaseColor", new Color(1.0f, 0.68f, 0.30f));

                AddGarageBox("LedBar_Center", new Vector3(0f, 4.6f, 0.0f), new Vector3(6.8f, 0.10f, 0.22f), cyanLed);
                AddGarageBox("LedBar_BackLeft", new Vector3(-4.2f, 4.5f, -3.2f), new Vector3(0.22f, 0.10f, 5.0f), amberLed);
                AddGarageBox("LedBar_BackRight", new Vector3(4.2f, 4.5f, -3.2f), new Vector3(0.22f, 0.10f, 5.0f), cyanLed);
                AddGarageBox("FloorAccent_L", new Vector3(-3.2f, 0.01f, 0f), new Vector3(0.08f, 0.02f, 7.2f), cyanLed);
                AddGarageBox("FloorAccent_R", new Vector3(3.2f, 0.01f, 0f), new Vector3(0.08f, 0.02f, 7.2f), amberLed);
            }

            Material sky = Resources.Load<Material>("Materials/NightTokyo_Skybox");
            Cubemap cube = Resources.Load<Cubemap>("Materials/NightTokyo_Cubemap");
            if (sky != null) RenderSettings.skybox = sky;
            if (cube != null)
            {
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cube;
                RenderSettings.reflectionIntensity = 0.95f;
            }
            RenderSettings.ambientLight = new Color(0.055f, 0.075f, 0.125f);

            AddGarageLight("GarageKey", new Vector3(3.8f, 4.2f, 4.6f), new Color(0.95f, 0.97f, 1.0f), 38f);
            AddGarageLight("GarageCyan", new Vector3(-4.6f, 3.2f, 2.2f), new Color(0.25f, 0.78f, 1.0f), 30f);
            AddGarageLight("GarageAmber", new Vector3(0.4f, 3.3f, -5.2f), new Color(1.0f, 0.56f, 0.24f), 28f);
        }

        private void AddGarageBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_garageStage.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            SafeDestroy(go.GetComponent<Collider>());
        }

        private void AddGarageLight(string name, Vector3 pos, Color col, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_garageStage.transform, false);
            go.transform.localPosition = pos;
            Light lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = col;
            lt.intensity = intensity;
            lt.range = 18f;
        }

        private void CleanupRaceObjects()
        {
            TrafficSpawner.Instance?.ClearTraffic();
            HighwayWorldBuilder.Instance?.ClearWorld();

            if (_vehiclesRoot != null)
            {
                SafeDestroy(_vehiclesRoot);
                _vehiclesRoot = null;
            }

            PlayerVehicle = null;
            RivalVehicle = null;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
