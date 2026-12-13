using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Aetherforge.Settings
{
    /// <summary>User preferences. Sole owner of the PlayerPrefs keys; never stores gameplay state.</summary>
    public sealed class GameSettings
    {
        private const string VolumeKey = "settings.volume", MusicKey = "settings.music", SensitivityKey = "settings.sensitivity", QualityKey = "settings.quality";

        private readonly AudioMixer _mixer;

        public GameSettings(AudioMixer mixer)
        {
            _mixer = mixer;
            Volume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            Music = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            Sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
            Quality = PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel());
        }

        public event Action Changed;

        public float Volume { get; private set; }
        public float Music { get; private set; }
        public float Sensitivity { get; private set; }
        public int Quality { get; private set; }
        public bool Fullscreen => Screen.fullScreen;

        /// <summary>Mixer parameters can only be set once the scene has started.</summary>
        public void Apply()
        {
            _mixer.SetFloat("MasterVolume", Decibels(Volume));
            _mixer.SetFloat("MusicVolume", Decibels(Music));
            if (QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
            Changed?.Invoke();
        }

        public void SetVolume(float value) => Store(VolumeKey, Volume = Mathf.Clamp01(value));
        public void SetMusic(float value) => Store(MusicKey, Music = Mathf.Clamp01(value));
        public void SetSensitivity(float value) => Store(SensitivityKey, Sensitivity = Mathf.Clamp(value, 0.2f, 3f));

        public void SetQuality(int level)
        {
            Quality = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
            PlayerPrefs.SetInt(QualityKey, Quality);
            Apply();
        }

        public void SetFullscreen(bool value) => Screen.fullScreen = value;
        public void Save() => PlayerPrefs.Save();

        private void Store(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            Apply();
        }

        private static float Decibels(float linear) => linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
    }
}
