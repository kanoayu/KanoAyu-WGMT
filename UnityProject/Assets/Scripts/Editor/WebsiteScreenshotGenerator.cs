#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using KanoAyuWGMT.Audio;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Input;
using KanoAyuWGMT.Race;
using KanoAyuWGMT.UI;
using KanoAyuWGMT.Vehicle;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Editor
{
    public static class WebsiteScreenshotGenerator
    {
        private const int Width = 1920;
        private const int Height = 1080;
        private const float CanvasW = 1280f;
        private const float CanvasH = 720f;
        private const int UiLayer = 5;
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";

        private static readonly Vector3 UiStageCenter = new Vector3(0f, -500f, 10f);

        private static string OutputDir => Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "サイト公開用資材"));

        [MenuItem("KanoAyu WGMT/4. Capture Website Screenshots (1080p)")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputDir);

            // Prefabs & MainGame.unity are already freshly built with upright wrappers; skip redundant rebuild unless missing
            if (!File.Exists("Assets/Resources/Prefabs/Cars/nissan_skyline_r34.prefab"))
            {
                ProjectSetupBuilder.SetupAllAndVerify();
            }
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            GameDataCatalog.EnsureLoaded();
            SaveDataManager.EnsureLoaded();

            GameObject root = new GameObject("WGMT_ScreenshotHost");
            GraphicsConfigurator gfx = root.AddComponent<GraphicsConfigurator>();
            gfx.ApplyAll();

            root.AddComponent<InputHub>();
            root.AddComponent<AudioDirector>();
            HighwayWorldBuilder world = root.AddComponent<HighwayWorldBuilder>();
            TrafficSpawner traffic = root.AddComponent<TrafficSpawner>();
            RaceDirector race = root.AddComponent<RaceDirector>();
            ArcadeUIRoot ui = root.AddComponent<ArcadeUIRoot>();

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
            }

            RaceCameraRig camRig = mainCam.GetComponent<RaceCameraRig>();
            if (camRig == null)
            {
                camRig = mainCam.gameObject.AddComponent<RaceCameraRig>();
            }

            InvokeMethod(gfx, "Awake");
            InvokeMethod(world, "Awake");
            InvokeMethod(traffic, "Awake");
            InvokeMethod(race, "Awake");
            InvokeMethod(camRig, "Awake");
            InvokeMethod(ui, "Awake");

            Camera uiCam = SetupUiWorldSpaceCamera(mainCam, ui);
            RenderTexture rt3d = CreateRt();
            RenderTexture rtBlack = CreateRt();
            RenderTexture rtWhite = CreateRt();

            try
            {
                CaptureMenuScreens(mainCam, uiCam, ui, race, rt3d, rtBlack, rtWhite);
                CaptureRaceScreens(mainCam, uiCam, ui, race, world, rt3d, rtBlack, rtWhite);
            }
            finally
            {
                mainCam.targetTexture = null;
                if (uiCam != null)
                {
                    uiCam.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(uiCam.gameObject);
                }
                RenderTexture.active = null;
                ReleaseRt(rt3d);
                ReleaseRt(rtBlack);
                ReleaseRt(rtWhite);
                UnityEngine.Object.DestroyImmediate(root);
            }

            Debug.Log($"[WGMT-SHOTS] Complete! Saved 8 composited 1080p PNGs to {OutputDir}");
        }

        private static void CaptureMenuScreens(
            Camera mainCam,
            Camera uiCam,
            ArcadeUIRoot ui,
            RaceDirector race,
            RenderTexture rt3d,
            RenderTexture rtBlack,
            RenderTexture rtWhite)
        {
            SavePayload save = SaveDataManager.Data;
            save.driverName = "天宮 凛";
            save.partnerCharId = "char_protagonist";
            save.selectedCarId = "nissan_skyline_r34";
            save.selectedColorHex = "#0C66D4";
            save.selectedCourse = (int)CourseId.WanganBayshore;
            save.selectedTuning = (int)TuningTier.WanganMax840;
            save.clearedEpisodes = 8;
            save.cutInState = (int)AssistState.On;

            // Make sure garage car frames nicely on the left-center for Title screen!
            ui.NavigateTo(ScreenState.Title);
            race.ShowGaragePreview(save.selectedCarId, GameDataCatalog.ParseHexColor(save.selectedColorHex, Color.white));
            PositionGarageCamera(mainCam, new Vector3(-2.6f, 1.35f, 4.9f), new Vector3(1.25f, 0.72f, 0f), 42f);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "01_Title_Screen.png");

            // 2. Story Rival Select (Ep.03 高嶺 啓奈 FD-3S)
            SetField(ui, "_storyIndex", 2);
            ui.NavigateTo(ScreenState.StorySelect);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "02_Story_Rival_Select.png");

            // 3. Story VS Cut-In (天宮 凛 vs 朝倉 魅音 SF-80)
            StoryEpisodeEntry ep12 = GameDataCatalog.GetEpisode(12);
            SetField(ui, "_pendingEpisode", ep12);
            SetField(ui, "_storyIntroOutcome", ResultOutcome.None);
            SetField(ui, "_dialogueLineIdx", 0);
            ui.NavigateTo(ScreenState.StoryIntro);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "03_Story_VS_CutIn.png");

            // Bonus verification capture: Same-Character Mirror Match (高嶺 啓奈 vs Ep.03 高嶺 啓奈(影))
            string scratchDir = "/Users/kanoayu/.gemini/antigravity/brain/be19a3a3-d91c-48a9-907f-c9a69e7d8ddd/scratch";
            Directory.CreateDirectory(scratchDir);
            save.partnerCharId = "char_ep03";
            save.driverName = "高嶺 啓奈";
            SetField(ui, "_storyIndex", 2);
            ui.NavigateTo(ScreenState.StorySelect);
            SaveCompositedToPath(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, Path.Combine(scratchDir, "verify_mirror_select.png"));
            SetField(ui, "_pendingEpisode", GameDataCatalog.GetEpisode(3));
            SetField(ui, "_storyIntroOutcome", ResultOutcome.None);
            SetField(ui, "_dialogueLineIdx", 0);
            ui.NavigateTo(ScreenState.StoryIntro);
            SaveCompositedToPath(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, Path.Combine(scratchDir, "verify_mirror_vs.png"));
            save.partnerCharId = "char_protagonist";
            save.driverName = "天宮 凛";

            // 4. Machine & Course Select (SF-80 Hyper-V6)
            save.selectedCarId = "ferrari_f80";
            save.selectedColorHex = "#C90F1A";
            SetField(ui, "_carIndex", FindCarIndex("ferrari_f80"));
            SetField(ui, "_pendingMode", GameModeType.Arcade);
            ui.NavigateTo(ScreenState.CarCourseSelect);
            PositionGarageCamera(mainCam, new Vector3(3.8f, 1.38f, 4.8f), new Vector3(-0.3f, 0.56f, 0f), 42f);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "04_Car_And_Course_Select.png");

            // 8. Options & Metal API readout
            SetField(ui, "_optionsTab", 1);
            ui.NavigateTo(ScreenState.Options);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "08_Options_Character_And_MetalAPI.png");

            // 12. Pro Mode Tuning & 3D Dress-Up Garage (Rear 3/4 view showing custom GT wing, diffuser & neons!)
            save.selectedCarId = "nissan_skyline_r34";
            save.selectedColorHex = "#0C66D4";
            save.playStyleMode = (int)PlayStyleMode.Pro;
            save.wanganPoints = 1280;
            save.activeTitle = "湾岸の蒼き閃光";
            CarGarageCard r34Card = SaveDataManager.GetOrCreateCarCard("nissan_skyline_r34");
            r34Card.powerStep = 6;
            r34Card.handlingStep = 5;
            r34Card.aeroKit = (int)AeroKitType.TimeAttackGtC;
            r34Card.wingType = (int)WingCustomType.SwanNeckGt;
            r34Card.hoodType = (int)HoodCustomType.VentedCarbon;
            r34Card.wheelColor = (int)WheelColorPreset.RacingGold;
            r34Card.underglow = (int)UnderglowType.CyanBlue;
            SetField(ui, "_customTab", 1);
            SetField(ui, "_previewAngle", GaragePreviewAngle.RearQuarter);
            ui.NavigateTo(ScreenState.Customize);
            race.ShowGaragePreview("nissan_skyline_r34", GameDataCatalog.ParseHexColor("#0C66D4", Color.blue), GaragePreviewAngle.RearQuarter);
            PositionGarageCamera(mainCam, new Vector3(-2.6f, 1.52f, 5.2f), new Vector3(1.55f, 0.65f, 0f), 42f);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "12_ProMode_Tuning_And_DressUp.png");
            // Reset preview card back to stock so race shots show clean hero car
            r34Card.aeroKit = 0;
            r34Card.wingType = 0;
            r34Card.hoodType = 0;
            r34Card.wheelColor = 0;
            r34Card.underglow = 0;
            r34Card.powerStep = 10;
            r34Card.handlingStep = 10;
            SetField(ui, "_previewAngle", GaragePreviewAngle.FrontQuarter);
        }

        private static void CaptureRaceScreens(
            Camera mainCam,
            Camera uiCam,
            ArcadeUIRoot ui,
            RaceDirector race,
            HighwayWorldBuilder world,
            RenderTexture rt3d,
            RenderTexture rtBlack,
            RenderTexture rtWhite)
        {
            SavePayload save = SaveDataManager.Data;
            save.selectedCarId = "nissan_skyline_r34";
            save.selectedColorHex = "#0C66D4";
            save.selectedCourse = (int)CourseId.WanganBayshore;
            save.selectedTuning = (int)TuningTier.WanganMax840;
            save.storyStepTunePs = 840;
            save.partnerCharId = "char_protagonist";

            // 5. 湾岸線 324 km/h 深夜バトル（お台場大観覧車＋球体ビル＋Wangan漢字標識＋黄色急便トラック！）
            StoryEpisodeEntry ep12 = GameDataCatalog.GetEpisode(12);
            race.StartStoryRace(ep12);
            ui.NavigateTo(ScreenState.Racing);
            StageRacePose(race, world.ActiveSpline, 560f, 0.2f, 598f, -2.2f, 324f, 6, 7850f, 1.92f, 24.116f);
            SetProp(race, "Phase", RacePhase.Active);
            SetProp(race, "GapMeters", -38.0f);
            SetProp(race, "RemainingMeters", 17070f);
            SetProp(race, "RemainingTimeSec", 286f);
            SetProp(race, "ElapsedTime", 24.116f);
            StageYellowTruckAhead(world.ActiveSpline, 625f, 3.1f);
            race.TriggerCutIn("char_protagonist", "「きゃーっ！300キロとっぱー！お台場の観覧車もきらきらだよ〜！」", 5.0f);
            PositionChaseCamera(mainCam, race.PlayerVehicle.transform, new Vector3(0f, 1.96f, -6.10f), new Vector3(0f, 0.92f, 11.5f), 62f);
            world.UpdateRollingLights();
            InvokeMethod(ui, "UpdateRaceHud");
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "05_Race_Wangan_320kmh_HUD.png");

            // 6. C1内回りバトル（浜崎橋〜芝公園・東京タワー＋防音壁＋ビル群＋漢字C1看板！）
            save.selectedCarId = "toyota_levin_ae86";
            save.selectedColorHex = "#F2F2F0";
            save.selectedCourse = (int)CourseId.C1Inner;
            save.storyStepTunePs = 600;
            StoryEpisodeEntry ep3 = GameDataCatalog.GetEpisode(3);
            race.StartStoryRace(ep3);
            ui.NavigateTo(ScreenState.Racing);
            float c1ShotD = Mathf.Max(200f, world.ActiveSpline.TotalLength - 1350f);
            StageRacePose(race, world.ActiveSpline, c1ShotD, -1.6f, c1ShotD + 22f, 1.6f, 208f, 4, 7180f, 0.85f, 214.402f);
            SetProp(race, "Phase", RacePhase.Active);
            SetProp(race, "GapMeters", -22.0f);
            SetProp(race, "RemainingMeters", 1350f);
            SetProp(race, "RemainingTimeSec", 142f);
            SetProp(race, "ElapsedTime", 214.402f);
            race.TriggerCutIn("char_ep03", "「ふふん♪ 東京タワーみえてきたよ！おいかけられるかな〜？」", 5.0f);
            PositionChaseCamera(mainCam, race.PlayerVehicle.transform, new Vector3(0.42f, 1.98f, -6.15f), new Vector3(-0.10f, 1.10f, 12.5f), 62f);
            world.UpdateRollingLights();
            InvokeMethod(ui, "UpdateRaceHud");
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "06_Race_C1_TokyoTower_Battle.png");

            // 7. ボンネット視点で大井ETC本線料金所（正面漢字看板！）へ突入！
            save.selectedCarId = "bmw_m3_gtr_e46";
            save.selectedColorHex = "#D5DCE4";
            save.selectedCourse = (int)CourseId.WanganBayshore;
            race.StartArcadeRace();
            ui.NavigateTo(ScreenState.Racing);
            StageRacePose(race, world.ActiveSpline, 6132f, -1.2f, 6162f, 2.8f, 296f, 6, 7650f, 1.48f, 82.842f);
            SetProp(race, "Phase", RacePhase.Active);
            SetProp(race, "GapMeters", -30.0f);
            SetProp(race, "RemainingMeters", 11498f);
            SetProp(race, "RemainingTimeSec", 262f);
            SetProp(race, "ElapsedTime", 82.842f);
            SetProp(race, "ActiveCutInTimer", 0f);
            PositionChaseCamera(mainCam, race.PlayerVehicle.transform, new Vector3(0f, 1.18f, 0.45f), new Vector3(0f, 1.65f, 34f), 78f);
            world.UpdateRollingLights();
            InvokeMethod(ui, "UpdateRaceHud");
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, "07_Race_Tollgate_BonnetView.png");
        }

        private static void StageYellowTruckAhead(HighwaySpline spline, float dist, float lat)
        {
            GameObject prefab = Resources.Load<GameObject>("Prefabs/Environment/Traffic_DeliveryTruck");
            if (prefab == null || spline == null) return;
            GameObject go = UnityEngine.Object.Instantiate(prefab);
            SplineSample s = spline.SampleAtDistance(dist);
            go.transform.position = s.Position + s.Right * lat;
            go.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);
        }

        private static void StageRacePose(
            RaceDirector race,
            HighwaySpline spline,
            float pDist,
            float pLat,
            float rDist,
            float rLat,
            float speedKmh,
            int gear,
            float rpm,
            float boost,
            float elapsed)
        {
            if (race.PlayerVehicle != null)
            {
                race.PlayerVehicle.PlaceOnSpline(pDist, pLat);
                SetProp(race.PlayerVehicle, "SpeedKmh", speedKmh);
                SetProp(race.PlayerVehicle, "SpeedMs", speedKmh / 3.6f);
                SetProp(race.PlayerVehicle, "CurrentGear", gear);
                SetProp(race.PlayerVehicle, "Rpm", rpm);
                SetProp(race.PlayerVehicle, "BoostBar", boost);
                race.PlayerVehicle.VisualRig?.SetHeadLamp(LampState.Lit);
                race.PlayerVehicle.VisualRig?.SetBrakeLamp(LampState.Dim);
            }

            if (race.RivalVehicle != null)
            {
                race.RivalVehicle.PlaceOnSpline(rDist, rLat);
                race.RivalVehicle.VisualRig?.SetHeadLamp(LampState.Lit);
                race.RivalVehicle.VisualRig?.SetBrakeLamp(LampState.Lit);
            }

            SetProp(race, "ElapsedTime", elapsed);
        }

        private static Camera SetupUiWorldSpaceCamera(Camera mainCam, ArcadeUIRoot ui)
        {
            mainCam.cullingMask = ~(1 << UiLayer);
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.backgroundColor = new Color(0.012f, 0.020f, 0.048f);
            mainCam.farClipPlane = 3500f;

            UniversalAdditionalCameraData baseData = mainCam.GetUniversalAdditionalCameraData();
            baseData.renderType = CameraRenderType.Base;
            baseData.renderPostProcessing = true;

            GameObject uiCamObj = new GameObject("WGMT_UICompositorCam");
            uiCamObj.transform.position = new Vector3(UiStageCenter.x, UiStageCenter.y, 0f);
            uiCamObj.transform.rotation = Quaternion.identity;

            Camera uiCam = uiCamObj.AddComponent<Camera>();
            uiCam.cullingMask = 1 << UiLayer;
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.orthographic = true;
            uiCam.orthographicSize = CanvasH * 0.5f;
            uiCam.aspect = CanvasW / CanvasH;
            uiCam.nearClipPlane = 0.1f;
            uiCam.farClipPlane = 50f;

            UniversalAdditionalCameraData uiData = uiCam.GetUniversalAdditionalCameraData();
            uiData.renderType = CameraRenderType.Base;
            uiData.renderPostProcessing = false;

            Canvas canvas = ui.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.enabled = false;
                }

                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = uiCam;
                RectTransform rt = canvas.GetComponent<RectTransform>();
                rt.position = UiStageCenter;
                rt.rotation = Quaternion.identity;
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(CanvasW, CanvasH);
                SetLayerRecursive(canvas.gameObject, UiLayer);
            }

            return uiCam;
        }

        private static void SaveComposited(
            Camera mainCam,
            Camera uiCam,
            ArcadeUIRoot ui,
            RenderTexture rt3d,
            RenderTexture rtBlack,
            RenderTexture rtWhite,
            string fileName)
        {
            Canvas canvas = ui.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                SetLayerRecursive(canvas.gameObject, UiLayer);
                RectTransform cRect = canvas.GetComponent<RectTransform>();
                cRect.sizeDelta = new Vector2(CanvasW, CanvasH);
                LayoutRebuilder.ForceRebuildLayoutImmediate(cRect);
                Canvas.ForceUpdateCanvases();
                ForceFitImages(canvas);
                Canvas.ForceUpdateCanvases();

                foreach (Graphic g in canvas.GetComponentsInChildren<Graphic>(true))
                {
                    if (!g.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    g.canvasRenderer.cull = false;
                    g.SetAllDirty();
                    g.Rebuild(CanvasUpdate.PreRender);
                }
                Canvas.ForceUpdateCanvases();
            }

            // Pass 1: 3D midnight world render
            mainCam.targetTexture = rt3d;
            mainCam.Render();
            Texture2D tex3d = ReadTex(rt3d);

            // Pass 2: UI over pure black (gives pre-multiplied RGB = C_B)
            uiCam.backgroundColor = Color.black;
            uiCam.targetTexture = rtBlack;
            uiCam.Render();
            Texture2D texBlack = ReadTex(rtBlack);

            // Pass 3: UI over pure white (gives C_W = C_B + (1 - alpha))
            uiCam.backgroundColor = Color.white;
            uiCam.targetTexture = rtWhite;
            uiCam.Render();
            Texture2D texWhite = ReadTex(rtWhite);

            // Exact difference matting: Final = C_B + B_3D * clamp(C_W - C_B, 0, 1)
            Color32[] p3d = tex3d.GetPixels32();
            Color32[] pB = texBlack.GetPixels32();
            Color32[] pW = texWhite.GetPixels32();
            Color32[] outPx = new Color32[p3d.Length];

            for (int i = 0; i < p3d.Length; i++)
            {
                float br = p3d[i].r / 255f;
                float bg = p3d[i].g / 255f;
                float bb = p3d[i].b / 255f;

                float ar = Mathf.Clamp01((pW[i].r - pB[i].r) / 255f);
                float ag = Mathf.Clamp01((pW[i].g - pB[i].g) / 255f);
                float ab = Mathf.Clamp01((pW[i].b - pB[i].b) / 255f);

                outPx[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(pB[i].r + br * ar * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(pB[i].g + bg * ag * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(pB[i].b + bb * ab * 255f), 0, 255),
                    255
                );
            }

            Texture2D finalTex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            finalTex.SetPixels32(outPx);
            finalTex.Apply();

            string outPath = Path.Combine(OutputDir, fileName);
            File.WriteAllBytes(outPath, finalTex.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(tex3d);
            UnityEngine.Object.DestroyImmediate(texBlack);
            UnityEngine.Object.DestroyImmediate(texWhite);
            UnityEngine.Object.DestroyImmediate(finalTex);

            Debug.Log($"[WGMT-SHOTS] Saved {fileName}");
        }

        private static void SaveCompositedToPath(
            Camera mainCam,
            Camera uiCam,
            ArcadeUIRoot ui,
            RenderTexture rt3d,
            RenderTexture rtBlack,
            RenderTexture rtWhite,
            string fullPath)
        {
            string tempName = Path.GetFileName(fullPath);
            SaveComposited(mainCam, uiCam, ui, rt3d, rtBlack, rtWhite, tempName);
            string genPath = Path.Combine(OutputDir, tempName);
            if (File.Exists(genPath))
            {
                if (File.Exists(fullPath)) File.Delete(fullPath);
                File.Move(genPath, fullPath);
            }
        }

        private static void ForceFitImages(Canvas canvas)
        {
            foreach (AspectRatioFitter fit in canvas.GetComponentsInChildren<AspectRatioFitter>(true))
            {
                RectTransform rt = fit.transform as RectTransform;
                if (rt != null)
                {
                    fit.SetLayoutHorizontal();
                    fit.SetLayoutVertical();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                }
            }
        }

        private static RenderTexture CreateRt()
        {
            RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1
            };
            rt.Create();
            return rt;
        }

        private static void ReleaseRt(RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }

        private static Texture2D ReadTex(RenderTexture rt)
        {
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            return tex;
        }

        private static void PositionGarageCamera(Camera cam, Vector3 offset, Vector3 lookOffset, float fov)
        {
            Vector3 center = new Vector3(0f, -200f, 0f);
            cam.transform.position = center + offset;
            cam.transform.LookAt(center + lookOffset);
            cam.fieldOfView = fov;
        }

        private static void PositionChaseCamera(Camera cam, Transform car, Vector3 localOffset, Vector3 localLook, float fov)
        {
            cam.transform.position = car.TransformPoint(localOffset);
            cam.transform.LookAt(car.TransformPoint(localLook));
            cam.fieldOfView = fov;
        }

        private static int FindCarIndex(string carId)
        {
            for (int i = 0; i < GameDataCatalog.Cars.Count; i++)
            {
                if (GameDataCatalog.Cars[i].id == carId)
                {
                    return i;
                }
            }
            return 0;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        private static void InvokeMethod(object target, string name)
        {
            MethodInfo mi = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            mi?.Invoke(target, null);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo fi = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            fi?.SetValue(target, value);
        }

        private static void SetProp(object target, string name, object value)
        {
            PropertyInfo pi = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (pi != null && pi.CanWrite)
            {
                pi.SetValue(target, value, null);
            }
        }
    }
}
#endif
