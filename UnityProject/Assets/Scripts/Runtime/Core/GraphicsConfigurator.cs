using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.Core
{
    public class GraphicsConfigurator : MonoBehaviour
    {
        public static GraphicsConfigurator Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void ApplyAll()
        {
            GameSettingsData s = SaveDataManager.Data.settings;
            ApplyQuality((QualityTier)Mathf.Clamp(s.qualityTier, 0, 2), s.renderScale);
            ApplyDisplay(s.resolutionIndex, (FullscreenState)s.fullscreen, (VSyncState)s.vsync, s.targetFps);
            ApplyPostProcess((AssistState)s.bloom, (AssistState)s.motionBlur);
            AudioListener.volume = Mathf.Clamp01(s.masterVolume);
        }

        public void ApplyQuality(QualityTier tier, float renderScale)
        {
            int idx = Mathf.Clamp((int)tier, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(idx, true);

            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            if (urp == null)
            {
                return;
            }

            float scale = Mathf.Clamp(renderScale, 0.7f, 1.25f);

            switch (tier)
            {
                case QualityTier.Performance:
                    urp.renderScale = Mathf.Min(scale, 0.85f);
                    urp.msaaSampleCount = 1;
                    break;
                case QualityTier.Balanced:
                    urp.renderScale = scale;
                    urp.msaaSampleCount = 2;
                    break;
                default:
                    urp.renderScale = scale;
                    urp.msaaSampleCount = 4;
                    break;
            }
        }

        public FullscreenState ToggleFullscreen()
        {
            GameSettingsData s = SaveDataManager.Data.settings;
            FullscreenState next = s.fullscreen == (int)FullscreenState.Fullscreen
                ? FullscreenState.Windowed
                : FullscreenState.Fullscreen;
            s.fullscreen = (int)next;
            ApplyDisplay(s.resolutionIndex, next, (VSyncState)s.vsync, s.targetFps);
            SaveDataManager.Save();
            return next;
        }

        public void ApplyDisplay(int resIndex, FullscreenState fs, VSyncState vsync, int targetFps)
        {
            QualitySettings.vSyncCount = vsync == VSyncState.On ? 1 : 0;
            Application.targetFrameRate = targetFps <= 0 ? -1 : targetFps;

            if (Application.isBatchMode)
            {
                return;
            }

            if (fs == FullscreenState.Fullscreen)
            {
                Resolution[] available = Screen.resolutions;
                if (available != null && available.Length > 0)
                {
                    Resolution maxRes = available[available.Length - 1];
                    Screen.SetResolution(maxRes.width, maxRes.height, FullScreenMode.FullScreenWindow);
                    return;
                }

                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                return;
            }

            int sysW = Display.main != null ? Display.main.systemWidth : 1280;
            int winW = sysW >= 2200 ? 1600 : 1280;
            int winH = sysW >= 2200 ? 900 : 720;
            Screen.SetResolution(winW, winH, FullScreenMode.Windowed);
        }

        public void ApplyPostProcess(AssistState bloomState, AssistState blurState)
        {
            Volume volume = PhysicsCompat.FindFirst<Volume>();

            if (volume == null || volume.sharedProfile == null)
            {
                return;
            }

            VolumeProfile activeProfile = volume.sharedProfile;

            foreach (VolumeComponent comp in activeProfile.components)
            {
                if (comp == null)
                {
                    return;
                }
            }

            if (activeProfile.TryGet(out Bloom bloom))
            {
                bloom.active = bloomState == AssistState.On;
            }

            if (activeProfile.TryGet(out MotionBlur blur))
            {
                blur.active = blurState == AssistState.On;
            }
        }

        public string GetApiSummary()
        {
            string api = SystemInfo.graphicsDeviceType.ToString();
            string gpu = SystemInfo.graphicsDeviceName;
            return $"{api}  |  {gpu}";
        }
    }
}
