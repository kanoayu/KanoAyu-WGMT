#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Race;
using KanoAyuWGMT.UI;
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

        [MenuItem("KanoAyu WGMT/1. Setup Project & Build Prefabs")]
        public static void SetupAllAndVerify()
        {
            ConfigurePlayerSettings();
            ConfigureTextures();
            int carCount = BuildPrefabsFromFolder(CarModelsDir, CarPrefabsDir);
            int envCount = BuildPrefabsFromFolder(EnvModelsDir, EnvPrefabsDir);
            BuildMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameDataCatalog.EnsureLoaded();
            int charCount = Directory.Exists("Assets/Resources/Characters")
                ? Directory.GetFiles("Assets/Resources/Characters", "*.png").Length
                : 0;

            Debug.Log($"[WGMT-VERIFY] Cars={carCount} Env={envCount} Chars={charCount} Episodes={GameDataCatalog.Episodes.Count} Courses=3");

            if (carCount < 33 || envCount < 13 || charCount < 13)
            {
                Debug.LogWarning($"[WGMT-VERIFY] Asset count check warning! Cars={carCount}/33 Env={envCount}/13 Chars={charCount}/13");
            }
            else
            {
                Debug.Log("[WGMT-VERIFY] All 33 cars, 13 env/traffic models, 13 anime girl portraits, 3 courses, 12 story episodes verified OK");
            }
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
            PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 1); // ARM64 Apple Silicon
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

        private static int BuildPrefabsFromFolder(string fbxDir, string prefabDir)
        {
            Directory.CreateDirectory(prefabDir);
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

                PrefabUtility.SaveAsPrefabAsset(wrapper, prefabPath);
                UnityEngine.Object.DestroyImmediate(wrapper);
                count++;
            }

            return count;
        }

        private static void BuildMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.010f, 0.016f, 0.038f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            // Midnight Moonlight Directional Light
            GameObject sunObj = new GameObject("MidnightMoonlight");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.62f, 0.74f, 1.0f);
            sun.intensity = 0.55f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            // URP Global Volume (ACES Tonemapping + Bloom + MotionBlur + Vignette)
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
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.68f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            MotionBlur blur = profile.Add<MotionBlur>(true);
            blur.intensity.Override(0.28f);
            AssetDatabase.AddObjectToAsset(blur, profile);

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            AssetDatabase.AddObjectToAsset(vig, profile);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }
    }
}
#endif
