using UnityEngine;
using KanoAyuWGMT.Audio;
using KanoAyuWGMT.Input;
using KanoAyuWGMT.Race;
using KanoAyuWGMT.UI;
using KanoAyuWGMT.Vehicle;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Core
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeRuntime()
        {
            if (PhysicsCompat.FindFirst<RaceDirector>() != null)
            {
                return;
            }

            GameDataCatalog.EnsureLoaded();
            SaveDataManager.EnsureLoaded();

            GameObject root = new GameObject("WGMT_GameRoot");
            Object.DontDestroyOnLoad(root);

            GraphicsConfigurator gfx = root.AddComponent<GraphicsConfigurator>();
            gfx.ApplyAll();

            root.AddComponent<InputHub>();
            root.AddComponent<AudioDirector>();
            root.AddComponent<HighwayWorldBuilder>();
            root.AddComponent<TrafficSpawner>();
            root.AddComponent<RaceDirector>();
            root.AddComponent<ArcadeUIRoot>();

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            if (cam.GetComponent<RaceCameraRig>() == null)
            {
                cam.gameObject.AddComponent<RaceCameraRig>();
            }

            Debug.Log($"[WGMT] Booted OK | API={SystemInfo.graphicsDeviceType} | Cars={GameDataCatalog.Cars.Count} | Chars={GameDataCatalog.Characters.Count}");
        }
    }
}
