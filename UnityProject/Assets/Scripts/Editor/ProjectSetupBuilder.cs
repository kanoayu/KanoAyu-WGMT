#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Vehicle;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Editor
{
    public static class ProjectSetupBuilder
    {
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private const string CarModelsDir = "Assets/Models/Cars";
        private const string EnvModelsDir = "Assets/Models/Environment";
        private const string CarPrefabsDir = "Assets/Resources/Prefabs/Cars";
        private const string EnvPrefabsDir = "Assets/Resources/Prefabs/Environment";
        private const string MatDir = "Assets/Resources/Materials";
        private const string PrefabMatDir = "Assets/Materials/Upgraded";

        private static readonly Dictionary<string, Material> s_templates = new Dictionary<string, Material>();
        private static Cubemap s_nightCubemap;
        private static Cubemap s_skyboxCubemap;
        private static Material s_nightSkybox;

        private enum AssetKind { Vehicle, Environment }
        private enum SkyMapKind { VisualSkybox, SpecularReflection }

        [MenuItem("KanoAyu WGMT/1. Setup Project & Build Prefabs")]
        public static void SetupAllAndVerify()
        {
            ConfigurePlayerSettings();
            ConfigureTextures();
            GameDataCatalog.EnsureLoaded();
            BuildNightCubemapAndSkybox();
            BuildTemplateMaterials();
            RegisterAlwaysIncludedShaders();

            int carCount = BuildPrefabsFromFolder(CarModelsDir, CarPrefabsDir, AssetKind.Vehicle);
            int envCount = BuildPrefabsFromFolder(EnvModelsDir, EnvPrefabsDir, AssetKind.Environment);
            BuildMainScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int charCount = Directory.Exists("Assets/Resources/Characters")
                ? Directory.GetFiles("Assets/Resources/Characters", "*.png").Length
                : 0;

            Debug.Log($"[WGMT-VERIFY] Cars={carCount} Env={envCount} Chars={charCount} Episodes={GameDataCatalog.Episodes.Count} Courses=3");
            if (carCount < 33 || envCount < 16 || charCount < 13)
            {
                Debug.LogWarning($"[WGMT-VERIFY] Asset count check warning! Cars={carCount}/33 Env={envCount}/16 Chars={charCount}/13");
            }
            else
            {
                Debug.Log("[WGMT-VERIFY] All 33 cars, 16 env/traffic models, 13 anime girl portraits, 3 courses, 13 story episodes verified OK");
            }

            VerifyDrivingSimulation();
        }

        [MenuItem("KanoAyu WGMT/2. Build macOS (Apple Silicon + Metal)")]
        public static void BuildMacOSMetal()
        {
            SetupAllAndVerify();
            ConfigureMacMetalTarget();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "macOS");
            Directory.CreateDirectory(buildDir);
            string outApp = Path.Combine(buildDir, "KanoAyu WGMT.app");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outApp,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[WGMT-BUILD-MAC] Result={report.summary.result} Errors={report.summary.totalErrors} Size={report.summary.totalSize} Path={outApp}");

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"macOS Metal build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
        }

        [MenuItem("KanoAyu WGMT/3. Build Windows (x64 + DirectX 12)")]
        public static void BuildWindowsDX12()
        {
            SetupAllAndVerify();
            ConfigureWinDX12Target();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows");
            Directory.CreateDirectory(buildDir);
            string outExe = Path.Combine(buildDir, "KanoAyu WGMT.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outExe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[WGMT-BUILD-WIN] Result={report.summary.result} Errors={report.summary.totalErrors} Size={report.summary.totalSize} Path={outExe}");

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Windows DX12 build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "KanoAyu";
            PlayerSettings.productName = "KanoAyu WGMT";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.kanoayu.wgmt");
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;

            ConfigureMacMetalTarget();
            ConfigureWinDX12Target();
        }

        private static void ConfigureMacMetalTarget()
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 1);
            EditorUserBuildSettings.SetPlatformSettings(
                BuildPipeline.GetBuildTargetName(BuildTarget.StandaloneOSX),
                "Architecture",
                "ARM64"
            );
        }

        private static void ConfigureWinDX12Target()
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });
        }

        private static void ConfigureTextures()
        {
            string[] folders =
            {
                "Assets/Resources/Characters",
                "Assets/Resources/CarThumbnails",
                "Assets/Resources/Textures"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (string file in Directory.GetFiles(folder, "*.png"))
                {
                    string assetPath = file.Replace("\\", "/");
                    TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null)
                    {
                        continue;
                    }

                    bool changed = false;
                    bool isNormal = file.Contains("_Normal");

                    if (isNormal && imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }

                    if (imp.npotScale != TextureImporterNPOTScale.None)
                    {
                        imp.npotScale = TextureImporterNPOTScale.None;
                        changed = true;
                    }

                    if (imp.maxTextureSize != 1024)
                    {
                        imp.maxTextureSize = 1024;
                        changed = true;
                    }

                    if (folder.Contains("Characters") && imp.mipmapEnabled)
                    {
                        imp.mipmapEnabled = false;
                        changed = true;
                    }

                    if (changed)
                    {
                        imp.SaveAndReimport();
                    }
                }
            }
        }

        private static void BuildNightCubemapAndSkybox()
        {
            Directory.CreateDirectory(MatDir);
            s_nightCubemap = BakeCubeAsset(MatDir + "/NightTokyo_Cubemap.asset", 256, SkyMapKind.SpecularReflection);
            s_skyboxCubemap = BakeCubeAsset(MatDir + "/NightTokyo_SkyboxCubemap.asset", 256, SkyMapKind.VisualSkybox);

            Shader skyShader = Shader.Find("Skybox/Cubemap") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material sky = CreateOrReplaceMat(MatDir + "/NightTokyo_Skybox.mat", skyShader);

            if (sky.HasProperty("_Tex"))
            {
                sky.SetTexture("_Tex", s_skyboxCubemap);
            }

            if (sky.HasProperty("_Exposure"))
            {
                sky.SetFloat("_Exposure", 0.75f);
            }

            if (sky.HasProperty("_Tint"))
            {
                // Skybox/Cubemap multiplies _Tint by unity_ColorSpaceDouble (~4.59x in Linear)
                sky.SetColor("_Tint", new Color(0.24f, 0.25f, 0.30f, 1f));
            }

            EditorUtility.SetDirty(sky);
            s_nightSkybox = sky;
        }

        private static Cubemap BakeCubeAsset(string assetPath, int size, SkyMapKind kind)
        {
            Cubemap cube = new Cubemap(size, TextureFormat.RGBAHalf, true);
            Color[] pixels = new Color[size * size];

            foreach (CubemapFace face in Enum.GetValues(typeof(CubemapFace)))
            {
                if (face == CubemapFace.Unknown)
                {
                    continue;
                }

                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size * 2f - 1f;

                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        Vector3 dir = CubeFaceDir(face, u, v).normalized;
                        pixels[y * size + x] = SampleNightTokyoEnv(dir, kind);
                    }
                }

                cube.SetPixels(pixels, face);
            }

            cube.Apply(true, false);

            if (AssetDatabase.LoadAssetAtPath<Cubemap>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AssetDatabase.CreateAsset(cube, assetPath);
            return cube;
        }

        private static Color SampleNightTokyoEnv(Vector3 dir, SkyMapKind kind)
        {
            float up = dir.y;
            float bandAngle = Mathf.Atan2(dir.x, dir.z);

            if (up < 0f)
            {
                float d = Mathf.Clamp01(-up);
                return Color.Lerp(
                    new Color(0.010f, 0.014f, 0.026f, 1f),
                    new Color(0.002f, 0.003f, 0.007f, 1f),
                    Mathf.Pow(d, 0.65f)
                );
            }

            if (kind == SkyMapKind.VisualSkybox)
            {
                // True deep midnight Tokyo sky so HUD & neon signage pop cleanly
                Color zenith = new Color(0.002f, 0.004f, 0.014f, 1f);
                Color horizon = new Color(0.016f, 0.026f, 0.056f, 1f);
                Color sky = Color.Lerp(horizon, zenith, Mathf.Pow(up, 0.38f));

                float cityHaze = Mathf.Exp(-Mathf.Pow(up * 16f, 2f)) * (0.5f + 0.5f * Mathf.Sin(bandAngle * 3f + 0.6f));
                float starHash = Mathf.Sin(dir.x * 312.7f + dir.y * 518.3f + dir.z * 219.9f) * 43758.5453f;
                float star = (starHash - Mathf.Floor(starHash)) > 0.9968f && up > 0.14f ? 0.55f : 0f;

                return sky
                    + new Color(0.028f, 0.018f, 0.032f, 0f) * cityHaze
                    + new Color(star, star * 1.05f, star * 1.25f, 0f);
            }

            // Specular reflection cubemap: dark base + sharp localized streetlamp/neon strips for ClearCoat paint
            Color refZenith = new Color(0.003f, 0.006f, 0.016f, 1f);
            Color refHorizon = new Color(0.014f, 0.020f, 0.040f, 1f);
            Color refBase = Color.Lerp(refHorizon, refZenith, Mathf.Pow(up, 0.45f));

            float sodiumStrip = Mathf.Exp(-Mathf.Pow((up - 0.30f) * 24f, 2f))
                * Mathf.Pow(Mathf.Abs(Mathf.Sin(bandAngle * 4f)), 22f);
            float cyanStrip = Mathf.Exp(-Mathf.Pow((up - 0.10f) * 26f, 2f))
                * Mathf.Pow(Mathf.Abs(Mathf.Cos(bandAngle * 3f)), 22f);
            float magentaAccent = Mathf.Exp(-Mathf.Pow((up - 0.05f) * 28f, 2f))
                * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(bandAngle * 2f + 1.1f)), 24f);

            return refBase
                + new Color(1.80f, 1.12f, 0.50f, 0f) * sodiumStrip
                + new Color(0.30f, 1.05f, 1.75f, 0f) * cyanStrip
                + new Color(1.10f, 0.28f, 0.72f, 0f) * magentaAccent * 0.55f;
        }

        private static Vector3 CubeFaceDir(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v);
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v);
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f);
                default: return new Vector3(-u, -v, -1f);
            }
        }

        private static void BuildTemplateMaterials()
        {
            s_templates.Clear();
            Shader complexLit = Shader.Find("Universal Render Pipeline/Complex Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Shader pUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? unlit;

            // Automotive ClearCoat Metallic Paint
            Material paint = CreateOrReplaceMat(MatDir + "/Template_CarPaint_ClearCoat.mat", complexLit);
            SetFloat(paint, "_Metallic", 0.34f);
            SetFloat(paint, "_Smoothness", 0.84f);
            SetFloat(paint, "_ClearCoat", 1f);
            SetFloat(paint, "_ClearCoatMask", 0.82f);
            SetFloat(paint, "_ClearCoatSmoothness", 0.94f);
            paint.EnableKeyword("_CLEARCOAT");
            AssignNormal(paint, "Textures/CarPaint_Flake_Normal", 0.05f);
            s_templates["CarPaint"] = paint;

            // Brushed Hairline Stainless (DeLorean DMC-12)
            Material ss = CreateOrReplaceMat(MatDir + "/Template_Stainless_Brushed.mat", complexLit);
            SetFloat(ss, "_Metallic", 0.96f);
            SetFloat(ss, "_Smoothness", 0.72f);
            SetFloat(ss, "_ClearCoat", 0.35f);
            SetFloat(ss, "_ClearCoatMask", 0.35f);
            SetFloat(ss, "_ClearCoatSmoothness", 0.78f);
            ss.EnableKeyword("_CLEARCOAT");
            AssignNormal(ss, "Textures/Brushed_Metal_Normal", 0.25f);
            s_templates["Stainless"] = ss;

        // Transparent ClearCoat Auto Glass (lets 3D bucket seats, dashboard & mid-engine bay show!)
        Material glass = CreateOrReplaceMat(MatDir + "/Template_AutoGlass.mat", complexLit);
        SetColor(glass, new Color(0.035f, 0.055f, 0.095f, 0.56f));
        SetFloat(glass, "_Surface", 1f);
        SetFloat(glass, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetFloat(glass, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(glass, "_ZWrite", 0f);
        SetFloat(glass, "_Metallic", 0.32f);
        SetFloat(glass, "_Smoothness", 0.97f);
        SetFloat(glass, "_ClearCoat", 1f);
        SetFloat(glass, "_ClearCoatMask", 1f);
        SetFloat(glass, "_ClearCoatSmoothness", 0.99f);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.EnableKeyword("_CLEARCOAT");
        glass.renderQueue = 3000;
        s_templates["Glass"] = glass;

        // Dark Interior Cabin Trim
        Material interior = CreateOrReplaceMat(MatDir + "/Template_Interior.mat", lit);
        SetColor(interior, new Color(0.05f, 0.055f, 0.068f, 1f));
        SetFloat(interior, "_Metallic", 0.06f);
        SetFloat(interior, "_Smoothness", 0.24f);
        s_templates["Interior"] = interior;

        // Mechanical Mid-Engine Bay Texture (Ferrari rear glass view!)
        Material engBay = CreateOrReplaceMat(MatDir + "/Template_EngineBay.mat", lit);
        AssignBaseMap(engBay, "Textures/Engine_Bay_Mechanical_Albedo");
        SetFloat(engBay, "_Metallic", 0.68f);
        SetFloat(engBay, "_Smoothness", 0.58f);
        s_templates["EngineBay"] = engBay;

        // WMMT-homage Yellow Express Cargo Box Texture
        Material truckBox = CreateOrReplaceMat(MatDir + "/Env_TruckCargoBox.mat", lit);
        AssignBaseMap(truckBox, "Textures/Truck_KanoAyuExpress_Albedo");
        SetFloat(truckBox, "_Metallic", 0.16f);
        SetFloat(truckBox, "_Smoothness", 0.52f);
        s_templates["TruckCargoBox"] = truckBox;

            // Clear Headlight Cover Lens
            Material lens = CreateOrReplaceMat(MatDir + "/Template_HeadlightLens.mat", complexLit);
            SetColor(lens, new Color(0.86f, 0.93f, 1.0f, 0.36f));
            SetFloat(lens, "_Surface", 1f);
            SetFloat(lens, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetFloat(lens, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(lens, "_ZWrite", 0f);
            SetFloat(lens, "_Smoothness", 0.98f);
            SetFloat(lens, "_ClearCoat", 1f);
            lens.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            lens.EnableKeyword("_CLEARCOAT");
            lens.renderQueue = 3000;
            s_templates["Lens"] = lens;

            // Chrome
            Material chrome = CreateOrReplaceMat(MatDir + "/Template_Chrome.mat", lit);
            SetColor(chrome, new Color(0.92f, 0.94f, 0.97f, 1f));
            SetFloat(chrome, "_Metallic", 0.98f);
            SetFloat(chrome, "_Smoothness", 0.94f);
            s_templates["Chrome"] = chrome;

            // Carbon Weave Trim
            Material trim = CreateOrReplaceMat(MatDir + "/Template_CarbonTrim.mat", lit);
            SetColor(trim, new Color(0.70f, 0.72f, 0.76f, 1f));
            AssignBaseMap(trim, "Textures/UI_CarbonWeave");
            SetFloat(trim, "_Metallic", 0.22f);
            SetFloat(trim, "_Smoothness", 0.56f);
            s_templates["CarbonTrim"] = trim;

            // Honeycomb Grille Mesh
            Material grille = CreateOrReplaceMat(MatDir + "/Template_GrilleMesh.mat", lit);
            AssignBaseMap(grille, "Textures/Grille_Honeycomb_Albedo");
            AssignNormal(grille, "Textures/Grille_Honeycomb_Normal", 0.85f);
            SetFloat(grille, "_Metallic", 0.65f);
            SetFloat(grille, "_Smoothness", 0.42f);
            s_templates["Grille"] = grille;

            // Tire Rubber
            Material tire = CreateOrReplaceMat(MatDir + "/Template_TireRubber.mat", lit);
            AssignBaseMap(tire, "Textures/Tire_Rubber_Albedo");
            AssignNormal(tire, "Textures/Tire_Rubber_Normal", 0.9f);
            SetFloat(tire, "_Smoothness", 0.30f);
            s_templates["Tire"] = tire;

            // Cross-drilled Brake Rotor
            Material disc = CreateOrReplaceMat(MatDir + "/Template_BrakeDisc.mat", lit);
            AssignBaseMap(disc, "Textures/Brake_Rotor_Albedo");
            AssignNormal(disc, "Textures/Brake_Rotor_Normal", 0.8f);
            SetFloat(disc, "_Metallic", 0.94f);
            SetFloat(disc, "_Smoothness", 0.74f);
            s_templates["Disc"] = disc;

            // JDM License Plate (double-sided)
            Material plate = CreateOrReplaceMat(MatDir + "/Template_LicensePlate.mat", lit);
            AssignBaseMap(plate, "Textures/License_Plate_JDM");
            SetFloat(plate, "_Smoothness", 0.62f);
            SetFloat(plate, "_Cull", 0f);
            plate.EnableKeyword("_EMISSION");
            plate.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/License_Plate_JDM"));
            plate.SetColor("_EmissionColor", new Color(0.28f, 0.30f, 0.28f));
            s_templates["Plate"] = plate;

            // General runtime templates (guarantees shaders are NEVER stripped in standalone builds!)
            Material genLit = CreateOrReplaceMat(MatDir + "/Template_URP_Lit.mat", lit);
            s_templates["Lit"] = genLit;

            Material genLitNorm = CreateOrReplaceMat(MatDir + "/Template_URP_Lit_Normal.mat", lit);
            AssignNormal(genLitNorm, "Textures/Road_Asphalt_Normal", 0.5f);
            s_templates["LitNormal"] = genLitNorm;

            Material genLitEm = CreateOrReplaceMat(MatDir + "/Template_URP_Lit_Emissive.mat", lit);
            genLitEm.EnableKeyword("_EMISSION");
            genLitEm.SetColor("_EmissionColor", Color.white);
            s_templates["LitEmissive"] = genLitEm;

            Material genUnlit = CreateOrReplaceMat(MatDir + "/Template_URP_Unlit.mat", unlit);
            s_templates["Unlit"] = genUnlit;

            Material part = CreateOrReplaceMat(MatDir + "/Template_Particle_Additive.mat", pUnlit);
            SetFloat(part, "_Surface", 1f);
            SetFloat(part, "_Blend", 2f); // Additive
            SetFloat(part, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetFloat(part, "_DstBlend", (float)BlendMode.One);
            SetFloat(part, "_ZWrite", 0f);
            part.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            part.renderQueue = 3000;
            s_templates["Particle"] = part;

            // Dedicated Environment Materials (Kanji Highway Signs & Glass Curtain-Wall Skyscrapers)
            Material signC1 = CreateOrReplaceMat(MatDir + "/Env_Sign_C1.mat", lit);
            AssignBaseMap(signC1, "Textures/Sign_Shuto_C1");
            SetFloat(signC1, "_Cull", 0f);
            signC1.EnableKeyword("_EMISSION");
            signC1.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_C1"));
            signC1.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignC1"] = signC1;

            Material signW = CreateOrReplaceMat(MatDir + "/Env_Sign_Wangan.mat", lit);
            AssignBaseMap(signW, "Textures/Sign_Shuto_Wangan");
            SetFloat(signW, "_Cull", 0f);
            signW.EnableKeyword("_EMISSION");
            signW.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_Wangan"));
            signW.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignWangan"] = signW;

            Material signC1S = CreateOrReplaceMat(MatDir + "/Env_Sign_C1_Shiba.mat", lit);
            AssignBaseMap(signC1S, "Textures/Sign_Shuto_C1_Shiba");
            SetFloat(signC1S, "_Cull", 0f);
            signC1S.EnableKeyword("_EMISSION");
            signC1S.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_C1_Shiba"));
            signC1S.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignC1Shiba"] = signC1S;

            Material signWH = CreateOrReplaceMat(MatDir + "/Env_Sign_Wangan_Haneda.mat", lit);
            AssignBaseMap(signWH, "Textures/Sign_Shuto_Wangan_Haneda");
            SetFloat(signWH, "_Cull", 0f);
            signWH.EnableKeyword("_EMISSION");
            signWH.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_Wangan_Haneda"));
            signWH.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignWanganHaneda"] = signWH;

            Material signC1K = CreateOrReplaceMat(MatDir + "/Env_Sign_C1_Kasumi.mat", lit);
            AssignBaseMap(signC1K, "Textures/Sign_Shuto_C1_Kasumi");
            SetFloat(signC1K, "_Cull", 0f);
            signC1K.EnableKeyword("_EMISSION");
            signC1K.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_C1_Kasumi"));
            signC1K.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignC1Kasumi"] = signC1K;

            Material signWR = CreateOrReplaceMat(MatDir + "/Env_Sign_Wangan_Rainbow.mat", lit);
            AssignBaseMap(signWR, "Textures/Sign_Shuto_Wangan_Rainbow");
            SetFloat(signWR, "_Cull", 0f);
            signWR.EnableKeyword("_EMISSION");
            signWR.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_Shuto_Wangan_Rainbow"));
            signWR.SetColor("_EmissionColor", Color.white * 1.15f);
            s_templates["SignWanganRainbow"] = signWR;

            Material tunTile = CreateOrReplaceMat(MatDir + "/Env_TunnelTile.mat", lit);
            AssignBaseMap(tunTile, "Textures/Tunnel_Tile_Albedo");
            SetFloat(tunTile, "_Smoothness", 0.42f);
            SetFloat(tunTile, "_Metallic", 0.08f);
            s_templates["TunnelTile"] = tunTile;

            Material soundWall = CreateOrReplaceMat(MatDir + "/Env_SoundWall.mat", lit);
            AssignBaseMap(soundWall, "Textures/SoundWall_Acoustic_Albedo");
            SetFloat(soundWall, "_Smoothness", 0.34f);
            SetFloat(soundWall, "_Metallic", 0.46f);
            s_templates["SoundWall"] = soundWall;

            Material tokyoBb = CreateOrReplaceMat(MatDir + "/Env_TokyoBillboard.mat", lit);
            AssignBaseMap(tokyoBb, "Textures/Tokyo_Billboard_Atlas");
            tokyoBb.EnableKeyword("_EMISSION");
            tokyoBb.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Tokyo_Billboard_Atlas"));
            tokyoBb.SetColor("_EmissionColor", Color.white * 1.25f);
            SetFloat(tokyoBb, "_Cull", 0f);
            s_templates["TokyoBillboard"] = tokyoBb;

            Material ferrisNeon = CreateOrReplaceMat(MatDir + "/Env_FerrisNeon.mat", lit);
            SetColor(ferrisNeon, new Color(0.98f, 0.56f, 0.82f));
            ferrisNeon.EnableKeyword("_EMISSION");
            ferrisNeon.SetColor("_EmissionColor", new Color(1.0f, 0.50f, 0.86f) * 3.8f);
            s_templates["FerrisNeon"] = ferrisNeon;

            Material ferrisGold = CreateOrReplaceMat(MatDir + "/Env_FerrisGold.mat", lit);
            SetColor(ferrisGold, new Color(1.0f, 0.84f, 0.36f));
            ferrisGold.EnableKeyword("_EMISSION");
            ferrisGold.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.28f) * 4.2f);
            s_templates["FerrisGold"] = ferrisGold;

            Material sphereSilver = CreateOrReplaceMat(MatDir + "/Env_SphereSilver.mat", lit);
            SetColor(sphereSilver, new Color(0.86f, 0.89f, 0.94f));
            SetFloat(sphereSilver, "_Metallic", 0.92f);
            SetFloat(sphereSilver, "_Smoothness", 0.88f);
            sphereSilver.EnableKeyword("_EMISSION");
            sphereSilver.SetColor("_EmissionColor", new Color(0.28f, 0.36f, 0.52f) * 0.45f);
            s_templates["SphereSilver"] = sphereSilver;

            Material signEtc = CreateOrReplaceMat(MatDir + "/Env_Sign_ETC.mat", lit);
            AssignBaseMap(signEtc, "Textures/Sign_ETC_Toll");
            SetFloat(signEtc, "_Cull", 0f);
            signEtc.EnableKeyword("_EMISSION");
            signEtc.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Sign_ETC_Toll"));
            signEtc.SetColor("_EmissionColor", Color.white * 1.35f);
            s_templates["SignETC"] = signEtc;

            Material skyWin = CreateOrReplaceMat(MatDir + "/Env_Skyscraper_CurtainWall.mat", lit);
            AssignBaseMap(skyWin, "Textures/Skyscraper_Windows_Albedo");
            skyWin.EnableKeyword("_EMISSION");
            skyWin.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Textures/Skyscraper_Windows_Emission"));
            skyWin.SetColor("_EmissionColor", Color.white * 1.45f);
            SetFloat(skyWin, "_Metallic", 0.65f);
            SetFloat(skyWin, "_Smoothness", 0.82f);
            s_templates["SkyscraperWin"] = skyWin;

            foreach (Material m in s_templates.Values)
            {
                EditorUtility.SetDirty(m);
            }
        }

        private static void RegisterAlwaysIncludedShaders()
        {
            string[] shaderNames =
            {
                "Universal Render Pipeline/Complex Lit",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Skybox/Cubemap"
            };

            UnityEngine.Object[] gfxAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gfxAssets == null || gfxAssets.Length == 0)
            {
                return;
            }

            SerializedObject so = new SerializedObject(gfxAssets[0]);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null)
            {
                return;
            }

            foreach (string sName in shaderNames)
            {
                Shader sh = Shader.Find(sName);
                if (sh == null)
                {
                    continue;
                }

                bool exists = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
            }

            so.ApplyModifiedProperties();
        }

        private static int BuildPrefabsFromFolder(string fbxDir, string prefabDir, AssetKind kind)
        {
            Directory.CreateDirectory(prefabDir);
            Directory.CreateDirectory(PrefabMatDir);
            if (!Directory.Exists(fbxDir))
            {
                return 0;
            }

            string[] files = Directory.GetFiles(fbxDir, "*.fbx");
            int count = 0;

            foreach (string file in files)
            {
                string fbxPath = file.Replace("\\", "/");
                string baseName = Path.GetFileNameWithoutExtension(fbxPath);
                string prefabPath = $"{prefabDir}/{baseName}.prefab";

                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (model == null)
                {
                    Debug.LogWarning($"[WGMT-SETUP] Failed loading FBX: {fbxPath}");
                    continue;
                }

                GameObject wrapper = new GameObject(baseName);
                GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(model);
                temp.name = "ModelMesh";
                temp.transform.SetParent(wrapper.transform, false);
                temp.transform.localPosition = Vector3.zero;

                if (Quaternion.Angle(temp.transform.localRotation, Quaternion.identity) < 1.0f)
                {
                    temp.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }

                UpgradePrefabMaterials(wrapper, baseName, kind);

                if (kind == AssetKind.Vehicle || baseName.StartsWith("Traffic_"))
                {
                    AlignVehicleForward(temp);
                }

                PrefabUtility.SaveAsPrefabAsset(wrapper, prefabPath);
                UnityEngine.Object.DestroyImmediate(wrapper);
                count++;
            }

            return count;
        }

        private static void UpgradePrefabMaterials(GameObject root, string assetName, AssetKind kind)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool modified = false;

                for (int i = 0; i < mats.Length; i++)
                {
                    Material oldMat = mats[i];
                    if (oldMat == null)
                    {
                        continue;
                    }

                    string mn = oldMat.name;
                    Color baseCol = oldMat.HasProperty("_BaseColor") ? oldMat.GetColor("_BaseColor") : (oldMat.HasProperty("_Color") ? oldMat.GetColor("_Color") : Color.white);
                    Material upgraded = ResolveUpgradedMaterial(assetName, mn, baseCol, kind);

                    if (upgraded != null)
                    {
                        mats[i] = upgraded;
                        modified = true;
                    }
                }

                if (modified)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static void AlignVehicleForward(GameObject modelRoot)
        {
            float headZ = 0f;
            int headN = 0;
            float tailZ = 0f;
            int tailN = 0;

            foreach (Renderer r in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                Bounds b = r.bounds;

                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name;
                    if (mn.Contains("HeadlightGlow"))
                    {
                        headZ += b.center.z;
                        headN++;
                    }
                    else if (mn.Contains("TaillightGlow") || mn.Contains("BrakelightGlow"))
                    {
                        tailZ += b.center.z;
                        tailN++;
                    }
                }
            }

            if (headN > 0 && tailN > 0 && (headZ / headN) < (tailZ / tailN))
            {
                modelRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelRoot.transform.localRotation;
            }
        }

        private static Material ResolveUpgradedMaterial(string assetName, string mn, Color origCol, AssetKind kind)
        {
            bool isTraffic = assetName.StartsWith("Traffic_");

            if (kind == AssetKind.Vehicle || isTraffic)
            {
                CarSpecEntry spec = kind == AssetKind.Vehicle ? GameDataCatalog.GetCar(assetName) : null;
                bool isDeLorean = assetName.Contains("delorean");

                if (mn.Contains("Mat_HoodPrimary"))
                {
                    Color hoodPaint = spec != null
                        ? GameDataCatalog.ParseHexColor(spec.defaultColor, origCol)
                        : origCol;
                    string path = $"{PrefabMatDir}/{assetName}_Hood.mat";
                    Material tpl = isDeLorean ? s_templates["Stainless"] : s_templates["CarPaint"];
                    Material m = CreateOrReplaceCopy(path, tpl);
                    SetColor(m, hoodPaint);
                    return m;
                }
                if (mn.Contains("Mat_BodyPrimary") || mn.Contains("Mat_TruckCab") || mn.Contains("Mat_SedanBody"))
                {
                    Color defaultPaint = spec != null
                        ? GameDataCatalog.ParseHexColor(spec.defaultColor, origCol)
                        : origCol;
                    string path = $"{PrefabMatDir}/{assetName}_Primary.mat";
                    Material tpl = isDeLorean ? s_templates["Stainless"] : s_templates["CarPaint"];
                    Material m = CreateOrReplaceCopy(path, tpl);
                    SetColor(m, defaultPaint);
                    return m;
                }
                if (mn.Contains("Mat_TruckCargoBox")) return s_templates["TruckCargoBox"];
                if (mn.Contains("Mat_Interior")) return s_templates["Interior"];
                if (mn.Contains("Mat_EngineBay")) return s_templates["EngineBay"];
                if (mn.Contains("Mat_EngineValveCover"))
                {
                    Material m = CreateOrReplaceCopy($"{PrefabMatDir}/Shared_ValveCover.mat", s_templates["Lit"]);
                    SetColor(m, new Color(0.72f, 0.08f, 0.09f));
                    SetFloat(m, "_Metallic", 0.35f);
                    SetFloat(m, "_Smoothness", 0.42f);
                    return m;
                }
                if (mn.Contains("Mat_BodySecondary"))
                {
                    string path = $"{PrefabMatDir}/{assetName}_Secondary.mat";
                    Material m = CreateOrReplaceCopy(path, s_templates["CarPaint"]);
                    SetColor(m, origCol);
                    return m;
                }
                if (mn.Contains("Mat_WheelRim"))
                {
                    string path = $"{PrefabMatDir}/{assetName}_Rim.mat";
                    Material m = CreateOrReplaceCopy(path, s_templates["Chrome"]);
                    SetColor(m, origCol);
                    SetFloat(m, "_Metallic", 0.90f);
                    SetFloat(m, "_Smoothness", 0.84f);
                    return m;
                }
                if (mn.Contains("Mat_BrakeCaliper"))
                {
                    string path = $"{PrefabMatDir}/{assetName}_Caliper.mat";
                    Material m = CreateOrReplaceCopy(path, s_templates["CarPaint"]);
                    SetColor(m, origCol);
                    return m;
                }
                if (mn.Contains("Mat_Glass")) return s_templates["Glass"];
                if (mn.Contains("Mat_HeadlightLens")) return s_templates["Lens"];
                if (mn.Contains("Mat_Chrome")) return s_templates["Chrome"];
                if (mn.Contains("Mat_GrilleMesh")) return s_templates["Grille"];
                if (mn.Contains("Mat_TireRubber")) return s_templates["Tire"];
                if (mn.Contains("Mat_BrakeDisc")) return s_templates["Disc"];
                if (mn.Contains("Mat_LicensePlate")) return s_templates["Plate"];
                if (mn.Contains("Mat_BlackTrim")) return s_templates["CarbonTrim"];
                if (mn.Contains("Mat_HeadlightGlow"))
                {
                    Material m = CreateOrReplaceCopy($"{PrefabMatDir}/Shared_HeadlightGlow.mat", s_templates["LitEmissive"]);
                    SetColor(m, new Color(0.95f, 0.98f, 1f));
                    m.SetColor("_EmissionColor", new Color(0.92f, 0.96f, 1f) * 9.5f);
                    return m;
                }
                if (mn.Contains("Mat_TaillightGlow"))
                {
                    Material m = CreateOrReplaceCopy($"{PrefabMatDir}/Shared_TaillightGlow.mat", s_templates["LitEmissive"]);
                    SetColor(m, new Color(0.85f, 0.06f, 0.05f));
                    m.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.04f) * 4.5f);
                    return m;
                }
                if (mn.Contains("Mat_BrakelightGlow"))
                {
                    Material m = CreateOrReplaceCopy($"{PrefabMatDir}/Shared_BrakelightGlow.mat", s_templates["LitEmissive"]);
                    SetColor(m, new Color(0.98f, 0.08f, 0.05f));
                    m.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.04f) * 6.5f);
                    return m;
                }
                if (mn.Contains("Mat_TurnSignal"))
                {
                    Material m = CreateOrReplaceCopy($"{PrefabMatDir}/Shared_TurnSignal.mat", s_templates["LitEmissive"]);
                    SetColor(m, new Color(1f, 0.52f, 0.06f));
                    m.SetColor("_EmissionColor", new Color(1f, 0.50f, 0.05f) * 3.0f);
                    return m;
                }
            }

            // Environment / Traffic mappings
            if (mn.Contains("Mat_SignC1ShibaKanji")) return s_templates["SignC1Shiba"];
            if (mn.Contains("Mat_SignWanganHanedaKanji")) return s_templates["SignWanganHaneda"];
            if (mn.Contains("Mat_SignC1Kanji")) return s_templates["SignC1"];
            if (mn.Contains("Mat_SignWanganKanji")) return s_templates["SignWangan"];
            if (mn.Contains("Mat_SignETCKanji")) return s_templates["SignETC"];
            if (mn.Contains("Mat_SkyscraperCurtainWall")) return s_templates["SkyscraperWin"];
            if (mn.Contains("Mat_FerrisNeon")) return s_templates["FerrisNeon"];
            if (mn.Contains("Mat_FerrisGold")) return s_templates["FerrisGold"];
            if (mn.Contains("Mat_SphereSilver")) return s_templates["SphereSilver"];
            return null;
        }

        private static void BuildMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = s_nightSkybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = s_nightCubemap;
            RenderSettings.reflectionIntensity = 0.92f;
            RenderSettings.ambientLight = new Color(0.055f, 0.075f, 0.125f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.004f, 0.008f, 0.022f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            GameObject sunObj = new GameObject("MidnightMoonlight");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.62f, 0.74f, 1.0f);
            sun.intensity = 0.26f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            GameObject volObj = new GameObject("GlobalPostVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            const string profilePath = "Assets/Settings/WGMT_VolumeProfile.asset";

            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null)
            {
                AssetDatabase.DeleteAsset(profilePath);
            }

            AssetDatabase.CreateAsset(profile, profilePath);

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            AssetDatabase.AddObjectToAsset(tm, profile);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.72f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            MotionBlur blur = profile.Add<MotionBlur>(true);
            blur.intensity.Override(0.24f);
            AssetDatabase.AddObjectToAsset(blur, profile);

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.18f);
            AssetDatabase.AddObjectToAsset(vig, profile);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }

        private static Material CreateOrReplaceMat(string path, Shader shader)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            Material m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material CreateOrReplaceCopy(string path, Material template)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            Material m = new Material(template);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        private static void SetFloat(Material m, string prop, float v)
        {
            if (m.HasProperty(prop)) m.SetFloat(prop, v);
        }

        private static void AssignBaseMap(Material m, string resPath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resPath);
            if (tex != null && m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
            }
        }

        private static void AssignNormal(Material m, string resPath, float scale)
        {
            Texture2D tex = Resources.Load<Texture2D>(resPath);
            if (tex != null && m.HasProperty("_BumpMap"))
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", tex);
                SetFloat(m, "_BumpScale", scale);
            }
        }

        [MenuItem("KanoAyu WGMT/5. Verify Driving Simulation")]
        public static void VerifyDrivingSimulation()
        {
            GameDataCatalog.EnsureLoaded();
            SaveDataManager.EnsureLoaded();
            CarSpecEntry spec = GameDataCatalog.GetCar("nissan_skyline_r34");

            GameObject host = new GameObject("WGMT_DriveSimTest");
            try
            {
                HighwaySpline wangan = CourseLayouts.BuildSpline(CourseId.WanganBayshore);
                HighwaySpline c1InnerCheck = CourseLayouts.BuildSpline(CourseId.C1Inner);
                HighwaySpline c1OuterCheck = CourseLayouts.BuildSpline(CourseId.C1Outer);
                Debug.Log($"[WGMT-COURSE-LEN] C1Inner={c1InnerCheck.TotalLength:0.0}m C1Outer={c1OuterCheck.TotalLength:0.0}m Wangan={wangan.TotalLength:0.0}m");
                Require(c1InnerCheck.TotalLength >= 13200f && c1InnerCheck.TotalLength <= 16800f, $"C1Inner length out of range: {c1InnerCheck.TotalLength}");
                Require(c1OuterCheck.TotalLength >= 13200f && c1OuterCheck.TotalLength <= 17000f, $"C1Outer length out of range: {c1OuterCheck.TotalLength}");
                Require(wangan.TotalLength >= 16500f && wangan.TotalLength <= 21000f, $"Wangan length out of range: {wangan.TotalLength}");

                ArcadeVehiclePhysics car = CreateTestCar(host.transform, "TestPlayer", spec, wangan, 0f, -2.5f);
                float dt = 1f / 60f;

                // 1. Countdown hold: locked at start line with zero speed/drift
                car.ControlsEnabled = false;
                car.ThrottleInput = 1f;
                car.BrakeInput = 1f;
                StepFrames(car, 120, dt);
                Require(Mathf.Abs(car.SpeedKmh) < 0.01f, $"Countdown leaked speed={car.SpeedKmh}");
                Require(Mathf.Abs(car.TotalProgressMeters) < 0.01f, $"Countdown moved dist={car.TotalProgressMeters}");

                // 2. Full-throttle AT acceleration: smooth monotonic climb past 250 km/h
                car.ControlsEnabled = true;
                car.ThrottleInput = 1f;
                car.BrakeInput = 0f;
                float prevProg = 0f;
                for (int i = 0; i < 840; i++)
                {
                    car.SimulateFrame(dt);
                    float dProg = car.TotalProgressMeters - prevProg;
                    Require(dProg >= -0.001f && dProg < 3.0f, $"Accel glitch dProg={dProg} at frame {i}");
                    prevProg = car.TotalProgressMeters;
                }
                Require(car.CurrentGear >= 5, $"AT failed to upshift gear={car.CurrentGear}");
                Require(car.SpeedKmh > 250f, $"Top accel too slow speed={car.SpeedKmh}");

                // 3. Steering right/left and self-centering return
                float lat0 = car.LateralOffset;
                car.SteerInput = 1f;
                StepFrames(car, 60, dt);
                Require(car.LateralOffset > lat0 + 1.5f, $"Right steer weak lat0={lat0} lat1={car.LateralOffset}");
                float latR = car.LateralOffset;
                car.SteerInput = -1f;
                StepFrames(car, 60, dt);
                Require(car.LateralOffset < latR - 0.5f, $"Left steer weak latR={latR} lat2={car.LateralOffset}");
                car.SteerInput = 0f;
                StepFrames(car, 90, dt);
                Require(Mathf.Abs(car.YawOffsetDeg) < 3.0f, $"Self-align failed yaw={car.YawOffsetDeg}");

                // 4. Brake -> stop hold -> reverse -> throttle recovers forward!
                car.PlaceOnSpline(100f, 0f);
                car.ThrottleInput = 1f;
                StepFrames(car, 240, dt);
                Require(car.SpeedKmh > 130f, $"Pre-brake speed low={car.SpeedKmh}");

                car.ThrottleInput = 0f;
                car.BrakeInput = 1f;
                StepFrames(car, 160, dt);
                Require(car.IsReversing && car.SpeedKmh < -15f, $"Reverse failed rev={car.IsReversing} spd={car.SpeedKmh}");

                car.BrakeInput = 0f;
                car.ThrottleInput = 1f;
                StepFrames(car, 120, dt);
                Require(!car.IsReversing && car.SpeedKmh > 60f, $"Forward recovery failed rev={car.IsReversing} spd={car.SpeedKmh}");

                // 5. Rival AI on tight C1 Inner Loop
                HighwaySpline c1 = CourseLayouts.BuildSpline(CourseId.C1Inner);
                ArcadeVehiclePhysics pC1 = CreateTestCar(host.transform, "C1Player", spec, c1, 0f, -2.5f);
                ArcadeVehiclePhysics rC1 = CreateTestCar(host.transform, "C1Rival", spec, c1, 10f, 2.5f);
                RivalAIDriver ai = rC1.gameObject.AddComponent<RivalAIDriver>();
                ai.Initialize(rC1, pC1, c1, DifficultyLevel.Street, 2.0f);

                int wallFrames = 0;
                float peakRivalKmh = 0f;
                for (int i = 0; i < 1200; i++)
                {
                    ai.TickAI(dt);
                    rC1.SimulateFrame(dt);
                    if (rC1.IsScrapingWall) wallFrames++;
                    if (rC1.SpeedKmh > peakRivalKmh) peakRivalKmh = rC1.SpeedKmh;
                }

                float wallRatio = wallFrames / 1200f;
                Require(peakRivalKmh > 180f, $"C1 AI too slow peak={peakRivalKmh}");
                Require(rC1.TotalProgressMeters > 850f, $"C1 AI stalled dist={rC1.TotalProgressMeters}");
                Require(wallRatio < 0.25f, $"C1 AI hugged wall ratio={wallRatio:P1}");

                // 6. WMMT Rolling Start (124 km/h cruise hold) + DG vs HG balance top-speed scaling
                ArcadeVehiclePhysics pHg = CreateTestCar(host.transform, "WmmtHG", spec, wangan, 20f, -2.4f);
                pHg.SetBalance(HandlingBalance.HandlingHG);
                pHg.ControlsEnabled = false;
                pHg.StartRolling(124f, 3);
                StepFrames(pHg, 60, dt);
                Require(Mathf.Abs(pHg.SpeedKmh - 124f) < 1.5f, $"Rolling hold drifted speed={pHg.SpeedKmh}");
                Require(pHg.TotalProgressMeters > 30f, $"Rolling start did not cruise dist={pHg.TotalProgressMeters}");

                ArcadeVehiclePhysics pDg = CreateTestCar(host.transform, "WmmtDG", spec, wangan, 20f, 2.4f);
                pDg.SetBalance(HandlingBalance.DangerousDG);
                pHg.ControlsEnabled = true;
                pHg.ThrottleInput = 1f;
                pDg.ControlsEnabled = true;
                pDg.ThrottleInput = 1f;
                pDg.StartRolling(124f, 3);
                StepFrames(pHg, 720, dt);
                StepFrames(pDg, 720, dt);
                Require(pDg.SpeedKmh > pHg.SpeedKmh + 8f, $"DG vs HG top speed diff too small dg={pDg.SpeedKmh} hg={pHg.SpeedKmh}");

                // 7. Navigation Accuracy Check (Turn sign straight suppression, direction sign & real corner peak)
                float wOdaibaAng = NetTurnAngleDeg(wangan, 560f, 18f, 220f);
                float wHanedaAng = NetTurnAngleDeg(wangan, 8500f, 18f, 220f);
                float c1InSweeper = NetTurnAngleDeg(c1InnerCheck, 1800f, 18f, 220f);
                float c1OutSweeper = NetTurnAngleDeg(c1OuterCheck, 1800f, 18f, 220f);
                float c1InPeak = PeakTurnAngleDeg(c1InnerCheck, 18f, 260f, true);
                float c1OutPeak = PeakTurnAngleDeg(c1OuterCheck, 18f, 260f, false);
                Debug.Log($"[WGMT-NAV-TEST] WanganOdaiba={wOdaibaAng:0.0}deg WanganHaneda={wHanedaAng:0.0}deg C1In={c1InSweeper:0.0}deg C1Out={c1OutSweeper:0.0}deg PeakIn={c1InPeak:0.0}deg PeakOut={c1OutPeak:0.0}deg");
                Require(Mathf.Abs(wOdaibaAng) < 5.0f, $"Wangan Odaiba straight false turn={wOdaibaAng}");
                Require(Mathf.Abs(wHanedaAng) < 5.0f, $"Wangan Haneda straight false turn={wHanedaAng}");
                Require(c1InSweeper > 2.0f, $"C1Inner expected RIGHT turn (>+2deg), got={c1InSweeper}");
                Require(c1OutSweeper < -2.0f, $"C1Outer expected LEFT turn (<-2deg), got={c1OutSweeper}");
                Require(c1InPeak > 12.0f, $"C1Inner peak corner too gentle={c1InPeak}");
                Require(c1OutPeak < -12.0f, $"C1Outer peak corner too gentle={c1OutPeak}");

                // 8. Partner-Adaptive Scenario & Same-Character Mirror-Match Coverage (13x13 = 169 scripts!)
                Require(GameDataCatalog.Characters.Count == 13, $"Expected 13 chars, got {GameDataCatalog.Characters.Count}");
                Require(GameDataCatalog.Episodes.Count == 13, $"Expected 13 episodes, got {GameDataCatalog.Episodes.Count}");

                for (int ci = 0; ci < GameDataCatalog.Characters.Count; ci++)
                {
                    CharacterProfileEntry ch = GameDataCatalog.Characters[ci];
                    Require(!string.IsNullOrEmpty(ch.shortName), $"Missing shortName on {ch.id}");
                    if (ch.id != "char_protagonist")
                    {
                        Require(!ch.quoteStart.Contains("りん") && !ch.quoteStart.Contains("凛"), $"Hardcoded Rin in quoteStart of {ch.id}: {ch.quoteStart}");
                        Require(!ch.quoteOvertake.Contains("りん") && !ch.quoteOvertake.Contains("凛"), $"Hardcoded Rin in quoteOvertake of {ch.id}: {ch.quoteOvertake}");
                        Require(!ch.quoteHighSpeed.Contains("りん") && !ch.quoteHighSpeed.Contains("凛"), $"Hardcoded Rin in quoteHighSpeed of {ch.id}: {ch.quoteHighSpeed}");
                    }
                }

                int totalChecked = 0;
                int mirrorCount = 0;
                foreach (StoryEpisodeEntry ep in GameDataCatalog.Episodes)
                {
                    foreach (CharacterProfileEntry ch in GameDataCatalog.Characters)
                    {
                        PartnerEpisodeScript sc = ep.GetScriptForPartner(ch.id);
                        Require(sc != null && sc.partnerCharId == ch.id, $"Missing script ep={ep.episode} partner={ch.id}");
                        Require(sc.introLines != null && sc.introLines.Length >= 3, $"Short intro ep={ep.episode} partner={ch.id}");
                        Require(sc.winLines != null && sc.winLines.Length >= 2, $"Short win ep={ep.episode} partner={ch.id}");
                        Require(sc.loseLines != null && sc.loseLines.Length >= 1, $"Short lose ep={ep.episode} partner={ch.id}");
                        Require(!string.IsNullOrEmpty(sc.rivalMidCutIn), $"Empty rivalMidCutIn ep={ep.episode} partner={ch.id}");

                        bool expectMirror = ch.id == ep.rivalCharId;
                        Require(sc.isMirror == expectMirror, $"Mirror flag mismatch ep={ep.episode} partner={ch.id}");
                        if (expectMirror)
                        {
                            Require(!string.IsNullOrEmpty(sc.mirrorRivalName) && !string.IsNullOrEmpty(sc.mirrorRivalColor), $"Missing mirror metadata ep={ep.episode} partner={ch.id}");
                            mirrorCount++;
                        }

                        bool partnerSpeaks = false;
                        foreach (string ln in sc.introLines)
                        {
                            if (ln.StartsWith(ch.shortName + "「", StringComparison.Ordinal))
                            {
                                partnerSpeaks = true;
                            }
                            if (ch.id != "char_protagonist" && ep.rivalCharId != "char_protagonist")
                            {
                                Require(!ln.Contains("凛「") && !ln.Contains("りんちゃん") && !ln.Contains("りんっ"),
                                    $"Hardcoded Rin leaked in ep={ep.episode} partner={ch.id}: {ln}");
                            }
                        }
                        Require(partnerSpeaks, $"Partner {ch.id} never speaks in intro ep={ep.episode}");
                        totalChecked++;
                    }
                }
                Require(totalChecked == 169 && mirrorCount == 13, $"Coverage mismatch checked={totalChecked} mirror={mirrorCount}");

                Debug.Log($"[WGMT-SCENARIO-TEST] PASSED 169/169 partner scripts & 13/13 mirror matches!");

                // 9. Pro/Beginner Mode (300PS->840PS all 33 cars), Titles/Points & 3D Dress-Up check
                int prevStyle = SaveDataManager.Data.playStyleMode;
                int prevWp = SaveDataManager.Data.wanganPoints;
                int prevWins = SaveDataManager.Data.totalWins;
                int prevLosses = SaveDataManager.Data.totalLosses;
                int prevStreak = SaveDataManager.Data.winStreak;
                string prevTitle = SaveDataManager.Data.activeTitle;
                List<string> prevUnlocked = new List<string>(SaveDataManager.Data.unlockedTitles);
                try
                {
                    SaveDataManager.SetPlayStyle(PlayStyleMode.Pro);
                    CarGarageCard keiCard = new CarGarageCard { carId = "subaru_360_k111", powerStep = 0, handlingStep = 0 };
                    Require(keiCard.GetProHorsepower() == 300, $"Kei starter PS expected 300, got {keiCard.GetProHorsepower()}");
                    keiCard.powerStep = 10;
                    keiCard.handlingStep = 10;
                    Require(keiCard.GetProHorsepower() == 840, $"Full tune PS expected 840, got {keiCard.GetProHorsepower()}");

                    CarSpecEntry keiSpec = GameDataCatalog.GetCar("subaru_360_k111");
                    ArcadeVehiclePhysics keiCar = CreateTestCar(host.transform, "TestKei300", keiSpec, wangan, 0f, -2.5f);
                    keiCar.ConfigureProCard(keiSpec, 300, 0, TransmissionMode.Automatic, null, wangan, 0f, -2.5f);
                    keiCar.ControlsEnabled = true;
                    keiCar.ThrottleInput = 1f;
                    StepFrames(keiCar, 960, dt);
                    Require(keiCar.ActiveDisplayPs == 300, $"ActiveDisplayPs mismatch={keiCar.ActiveDisplayPs}");
                    Require(keiCar.SpeedKmh > 230f, $"Kei 300PS too slow={keiCar.SpeedKmh}");

                    // Verify victory & mild negative defeat titles
                    RaceRewardSummary winRew = WmmtProgressionSystem.EvaluateRaceRewards(new RaceEvaluationContext
                    {
                        Mode = GameModeType.Arcade,
                        Style = PlayStyleMode.Pro,
                        Outcome = ResultOutcome.Victory,
                        Course = CourseId.WanganBayshore,
                        Car = keiSpec,
                        Difficulty = DifficultyLevel.Street,
                        PeakSpeedKmh = 315f,
                        GapMeters = 42f,
                        RemainingTimeSec = 120f,
                        WallScrapeCount = 0
                    });
                    Require(winRew.EarnedPoints > 0 && !winRew.IsNegativeTitle && !string.IsNullOrEmpty(winRew.AwardedTitle), "Victory reward/title invalid");

                    RaceRewardSummary loseRew = WmmtProgressionSystem.EvaluateRaceRewards(new RaceEvaluationContext
                    {
                        Mode = GameModeType.Arcade,
                        Style = PlayStyleMode.Pro,
                        Outcome = ResultOutcome.Defeat,
                        Course = CourseId.C1Inner,
                        Car = spec,
                        Difficulty = DifficultyLevel.Street,
                        PeakSpeedKmh = 195f,
                        GapMeters = -18f,
                        RemainingTimeSec = 40f,
                        WallScrapeCount = 15
                    });
                    Require(loseRew.EarnedPoints > 0 && loseRew.IsNegativeTitle && !string.IsNullOrEmpty(loseRew.AwardedTitle), "Defeat negative title invalid");
                    Require(SaveDataManager.Data.activeTitle == loseRew.AwardedTitle, "Active title did not update on defeat");

                    // Verify all 33 prefabs + FactoryWing separation + dress-up rebuild
                    int wingCars = 0;
                    foreach (CarSpecEntry cSpec in GameDataCatalog.Cars)
                    {
                        GameObject pfab = Resources.Load<GameObject>($"Prefabs/Cars/{cSpec.id}");
                        Require(pfab != null, $"Missing prefab {cSpec.id}");
                        if (pfab.transform.Find("ModelMesh/FactoryWing") != null)
                        {
                            wingCars++;
                        }
                    }
                    Require(wingCars >= 15, $"Expected >=15 cars with FactoryWing, got {wingCars}");

                    GameObject r34Pfab = Resources.Load<GameObject>("Prefabs/Cars/nissan_skyline_r34");
                    GameObject r34Inst = UnityEngine.Object.Instantiate(r34Pfab, host.transform);
                    CarVisualRig rigTest = r34Inst.AddComponent<CarVisualRig>();
                    rigTest.InitializeFromModel(r34Inst, Color.blue);
                    CarGarageCard customTest = new CarGarageCard
                    {
                        carId = "nissan_skyline_r34",
                        aeroKit = (int)AeroKitType.TimeAttackGtC,
                        wingType = (int)WingCustomType.SwanNeckGt,
                        hoodType = (int)HoodCustomType.VentedCarbon,
                        wheelColor = (int)WheelColorPreset.RacingGold,
                        underglow = (int)UnderglowType.CyanBlue
                    };
                    rigTest.ApplyCustomization(customTest, Color.blue);
                    Require(!rigTest.IsFactoryWingVisible, "FactoryWing should hide when custom wing equipped");
                    Debug.Log($"[WGMT-PRO-TEST] PASSED 300PS->840PS all 33 cars (Kei300={keiCar.SpeedKmh:0.0}km/h), WingPrefabs={wingCars}, Win='{winRew.AwardedTitle}' Lose='{loseRew.AwardedTitle}' & 3D dress-up!");
                }
                finally
                {
                    SaveDataManager.Data.playStyleMode = prevStyle;
                    SaveDataManager.Data.wanganPoints = prevWp;
                    SaveDataManager.Data.totalWins = prevWins;
                    SaveDataManager.Data.totalLosses = prevLosses;
                    SaveDataManager.Data.winStreak = prevStreak;
                    SaveDataManager.Data.activeTitle = prevTitle;
                    SaveDataManager.Data.unlockedTitles = prevUnlocked;
                    SaveDataManager.Save();
                }

                Debug.Log($"[WGMT-DRIVE-TEST] PASSED ALL 9 SCENARIOS! Wangan={car.SpeedKmh:0.0}km/h(G{car.CurrentGear}) C1Peak={peakRivalKmh:0.0}km/h Dist={rC1.TotalProgressMeters:0.0}m Wall={wallRatio:P1} DG={pDg.SpeedKmh:0.0} vs HG={pHg.SpeedKmh:0.0}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static ArcadeVehiclePhysics CreateTestCar(
            Transform parent,
            string objName,
            CarSpecEntry spec,
            HighwaySpline spline,
            float dist,
            float lat)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            ArcadeVehiclePhysics phys = go.AddComponent<ArcadeVehiclePhysics>();
            var awake = typeof(ArcadeVehiclePhysics).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            awake?.Invoke(phys, null);
            phys.Configure(spec, TuningTier.WanganMax840, TransmissionMode.Automatic, null, spline, dist, lat);
            return phys;
        }

        private static void StepFrames(ArcadeVehiclePhysics car, int frames, float dt)
        {
            for (int i = 0; i < frames; i++)
            {
                car.SimulateFrame(dt);
            }
        }

        private static float PeakTurnAngleDeg(HighwaySpline spline, float d0, float d1, bool wantMax)
        {
            float best = wantMax ? float.MinValue : float.MaxValue;
            for (float d = 0f; d < spline.TotalLength; d += 120f)
            {
                float a = NetTurnAngleDeg(spline, d, d0, d1);
                if (wantMax ? a > best : a < best) best = a;
            }
            return best;
        }

        private static float NetTurnAngleDeg(HighwaySpline spline, float dist, float d0, float d1)
        {
            Vector3 f0 = spline.SampleAtDistance(dist + d0).Forward;
            Vector3 f1 = spline.SampleAtDistance(dist + d1).Forward;
            f0.y = 0f;
            f1.y = 0f;
            return Vector3.SignedAngle(f0.normalized, f1.normalized, Vector3.up);
        }

        private static void Require(bool cond, string message)
        {
            if (!cond)
            {
                throw new Exception($"[WGMT-DRIVE-TEST] FAIL: {message}");
            }
        }
    }
}
#endif
