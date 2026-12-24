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

        public void ApplyDisplay(int resIndex, FullscreenState fs, VSyncState vsync, int targetFps)
        {
            QualitySettings.vSyncCount = vsync == VSyncState.On ? 1 : 0;
            Application.targetFrameRate = targetFps <= 0 ? -1 : targetFps;

            if (Application.isBatchMode)
            {
                return;
            }

            Resolution[] available = Screen.resolutions;
            FullScreenMode mode = fs == FullscreenState.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

            if (available != null && available.Length > 0)
            {
                int clamped = Mathf.Clamp(resIndex, 0, available.Length - 1);
                Resolution chosen = available[available.Length - 1 - clamped];
                Screen.SetResolution(chosen.width, chosen.height, mode);
                return;
            }

            Screen.fullScreenMode = mode;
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
