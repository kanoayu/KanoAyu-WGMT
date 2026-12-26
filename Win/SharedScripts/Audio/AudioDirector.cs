using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.Vehicle;

namespace KanoAyuWGMT.Audio
{
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        private AudioSource _bgmSource;
        private AudioSource _idleSource;
        private AudioSource _revSource;
        private AudioSource _screechSource;
        private AudioSource _scrapeSource;
        private AudioSource _sfxSource;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private EngineAudioProfile _activeProfile = EngineAudioProfile.Inline6;
        private float _chimeCooldown;

        private void Awake()
        {
            Instance = this;
            SetupSources();
            LoadAllClips();
        }

        public void PlayBgm(string clipName)
        {
            if (!_clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
            {
                return;
            }

            if (_bgmSource.clip == clip && _bgmSource.isPlaying)
            {
                return;
            }

            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            _bgmSource.volume = SaveDataManager.Data.settings.bgmVolume;
            _bgmSource.Play();
        }

        public void SetEngineProfile(EngineAudioProfile profile)
        {
            _activeProfile = profile;
            string revName = GetEngineClipName(profile);

            if (_clips.TryGetValue("Engine_Idle", out AudioClip idleClip))
            {
                _idleSource.clip = idleClip;
                _idleSource.loop = true;
                if (!_idleSource.isPlaying)
                {
                    _idleSource.Play();
                }
            }

            if (_clips.TryGetValue(revName, out AudioClip revClip))
            {
                _revSource.clip = revClip;
                _revSource.loop = true;
                if (!_revSource.isPlaying)
                {
                    _revSource.Play();
                }
            }
        }

        public void StopEngine()
        {
            if (_idleSource != null)
            {
                _idleSource.volume = 0f;
            }

            if (_revSource != null)
            {
                _revSource.volume = 0f;
            }

            if (_screechSource != null)
            {
                _screechSource.volume = 0f;
            }

            if (_scrapeSource != null)
            {
                _scrapeSource.volume = 0f;
            }
        }

        public void UpdateVehicleAudio(ArcadeVehiclePhysics vehicle, float dt)
        {
            if (vehicle == null)
            {
                StopEngine();
                return;
            }

            float sfxVol = SaveDataManager.Data.settings.sfxVolume;
            _bgmSource.volume = SaveDataManager.Data.settings.bgmVolume;

            float rpmNorm = Mathf.Clamp01(vehicle.Rpm / Mathf.Max(4000f, vehicle.RedlineRpm));
            _idleSource.pitch = Mathf.Lerp(0.88f, 1.38f, rpmNorm);
            _idleSource.volume = Mathf.Lerp(0.28f, 0.04f, rpmNorm) * sfxVol;

            _revSource.pitch = Mathf.Lerp(0.62f, _activeProfile == EngineAudioProfile.Rotary13B ? 2.15f : 1.88f, rpmNorm);
            _revSource.volume = Mathf.Lerp(0.08f, 0.44f, rpmNorm) * sfxVol;

            _screechSource.volume = Mathf.Lerp(_screechSource.volume, vehicle.SlipAmount > 0.35f ? (vehicle.SlipAmount - 0.3f) * 0.48f * sfxVol : 0f, dt * 10f);
            _scrapeSource.volume = Mathf.Lerp(_scrapeSource.volume, vehicle.IsScrapingWall ? 0.55f * sfxVol : 0f, dt * 14f);

            if (vehicle.JustShiftedUp)
            {
                PlaySfx("Gear_Shift", 0.65f);
                PlaySfx("Exhaust_Afterfire", 0.55f);
            }

            if (vehicle.JustBlowOff)
            {
                PlaySfx("Turbo_BOV", 0.55f);
            }

            _chimeCooldown = Mathf.Max(0f, _chimeCooldown - dt);

            if (_activeProfile == EngineAudioProfile.Rotary13B && rpmNorm > 0.94f && _chimeCooldown <= 0f)
            {
                PlaySfx("Redline_Chime", 0.42f);
                _chimeCooldown = 0.38f;
            }
        }

        public void PlaySfx(string clipName, float scale = 1.0f)
        {
            if (!_clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
            {
                return;
            }

            float vol = Mathf.Clamp01(SaveDataManager.Data.settings.sfxVolume * scale);
            _sfxSource.PlayOneShot(clip, vol);
        }

        private void SetupSources()
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;

            _idleSource = CreateLoopSource();
            _revSource = CreateLoopSource();
            _screechSource = CreateLoopSource();
            _scrapeSource = CreateLoopSource();

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.spatialBlend = 0f;
        }

        private AudioSource CreateLoopSource()
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void LoadAllClips()
        {
            AudioClip[] loaded = Resources.LoadAll<AudioClip>("Audio");

            foreach (AudioClip clip in loaded)
            {
                _clips[clip.name] = clip;
            }

            if (_clips.TryGetValue("Tire_Screech", out AudioClip sc))
            {
                _screechSource.clip = sc;
                _screechSource.Play();
            }

            if (_clips.TryGetValue("Wall_Scrape", out AudioClip sp))
            {
                _scrapeSource.clip = sp;
                _scrapeSource.Play();
            }
        }

        private static string GetEngineClipName(EngineAudioProfile profile)
        {
            switch (profile)
            {
                case EngineAudioProfile.Boxer4: return "Engine_Boxer4";
                case EngineAudioProfile.Rotary13B: return "Engine_Rotary13B";
                case EngineAudioProfile.Inline4: return "Engine_Inline4_DOHC";
                case EngineAudioProfile.Exotic: return "Engine_Exotic_V8_V12";
                default: return "Engine_Inline6_Turbo";
            }
        }
    }
}
