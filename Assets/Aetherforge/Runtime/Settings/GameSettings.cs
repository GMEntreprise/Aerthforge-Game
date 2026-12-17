using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

namespace Aetherforge.Settings
{
    /// <summary>
    /// User preferences. Changes are previewed at once, kept by <see cref="Save"/> and undone by <see cref="Revert"/>.
    /// Display changes wait for the confirmation of the settings screen. Never stores gameplay state.
    /// </summary>
    public sealed class GameSettings
    {
        private readonly AudioMixer _mixer;
        private readonly ISettingsStore _store;
        private readonly Dictionary<SettingId, float> _live = new Dictionary<SettingId, float>();
        private readonly Dictionary<SettingId, float> _saved = new Dictionary<SettingId, float>();

        /// <summary>A one-time fact kept on this machine, such as the welcome having been seen (phase 2.8.3).</summary>
        public bool HasFlag(string key) => _store.GetNumber(key, 0f) > 0.5f;

        public void SetFlag(string key)
        {
            _store.SetNumber(key, 1f);
            _store.Save();
        }

        public GameSettings(AudioMixer mixer, ISettingsStore store = null)
        {
            _mixer = mixer;
            _store = store ?? new PlayerPrefsStore();
            foreach (SettingDefinition definition in SettingsCatalog.All)
            {
                float initial = definition.Default;
                if (definition.Id == SettingId.Language)
                    initial = Application.systemLanguage == SystemLanguage.Spanish ? 2f : Application.systemLanguage == SystemLanguage.English ? 1f : 0f;
                _live[definition.Id] = _saved[definition.Id] = definition.Sanitize(_store.GetNumber(definition.StoreKey, initial));
            }
            MigrateFrameLimit();
        }

        /// <summary>
        /// 3.1G: before, every save wrote "unlimited" as the frame limit, so a 120 Hz Mac ran flat out.
        /// Once per machine, that stored value moves to the new default; a later choice is kept.
        /// </summary>
        private void MigrateFrameLimit()
        {
            const string flag = "settings.migrated.FramePacing31";
            if (HasFlag(flag)) return;
            SettingDefinition limit = SettingsCatalog.Of(SettingId.FrameLimit);
            if (Mathf.RoundToInt(_saved[SettingId.FrameLimit]) == 0)
            {
                _live[SettingId.FrameLimit] = _saved[SettingId.FrameLimit] = limit.Default;
                _store.SetNumber(limit.StoreKey, limit.Default);
            }
            SetFlag(flag);
        }

        public event Action Changed;

        public float this[SettingId id] => _live[id];
        public bool IsOn(SettingId id) => _live[id] > 0.5f;
        public int Index(SettingId id) => Mathf.RoundToInt(_live[id]);
        public bool IsDirty => _live.Any(v => !Mathf.Approximately(v.Value, _saved[v.Key]));

        public float Volume => this[SettingId.MasterVolume];
        public float Music => this[SettingId.MusicVolume];
        public float Sensitivity => this[SettingId.MouseX];

        public void Set(SettingId id, float value)
        {
            value = SettingsCatalog.Of(id).Sanitize(value);
            if (Mathf.Approximately(value, _live[id])) return;
            _live[id] = value;
            Apply();
        }

        public void SetVolume(float value) => Set(SettingId.MasterVolume, value);
        public void SetMusic(float value) => Set(SettingId.MusicVolume, value);
        public void SetSensitivity(float value) => Set(SettingId.MouseX, value);

        public void RestoreDefaults(SettingSection section)
        {
            foreach (SettingDefinition definition in SettingsCatalog.All.Where(d => d.Section == section)) _live[definition.Id] = definition.Default;
            Apply();
        }

        public void Save()
        {
            foreach (SettingDefinition definition in SettingsCatalog.All)
            {
                _saved[definition.Id] = _live[definition.Id];
                _store.SetNumber(definition.StoreKey, _live[definition.Id]);
            }
            _store.Save();
        }

        public void Revert()
        {
            foreach (SettingId id in _saved.Keys) _live[id] = _saved[id];
            Apply();
        }

        /// <summary>Mixer parameters can only be set once the scene has started.</summary>
        public void Apply()
        {
            _mixer.SetFloat("MasterVolume", Decibels(this[SettingId.MasterVolume]));
            _mixer.SetFloat("MusicVolume", Decibels(this[SettingId.MusicVolume]));
            _mixer.SetFloat("AmbienceVolume", Decibels(this[SettingId.AmbienceVolume]));
            _mixer.SetFloat("EffectsVolume", Decibels(this[SettingId.EffectsVolume]));
            _mixer.SetFloat("UIVolume", Decibels(this[SettingId.InterfaceVolume]));
            _mixer.SetFloat("VoicesVolume", Decibels(this[SettingId.VoiceVolume]));
            Changed?.Invoke();
        }

        private static float Decibels(float linear) => linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
    }
}
