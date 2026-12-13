using System.Collections.Generic;
using UnityEngine;

namespace Aetherforge.Settings
{
    /// <summary>Where preferences live. Adventures are stored elsewhere.</summary>
    public interface ISettingsStore
    {
        float GetNumber(string key, float fallback);
        void SetNumber(string key, float value);
        string GetText(string key);
        void SetText(string key, string value);
        void Save();
    }

    public sealed class PlayerPrefsStore : ISettingsStore
    {
        public float GetNumber(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetNumber(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public string GetText(string key) => PlayerPrefs.GetString(key, string.Empty);
        public void SetText(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Volatile preferences for automated tests.</summary>
    public sealed class MemoryStore : ISettingsStore
    {
        private readonly Dictionary<string, float> _numbers = new Dictionary<string, float>();
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        public float GetNumber(string key, float fallback) => _numbers.TryGetValue(key, out float value) ? value : fallback;
        public void SetNumber(string key, float value) => _numbers[key] = value;
        public string GetText(string key) => _texts.TryGetValue(key, out string value) ? value : string.Empty;
        public void SetText(string key, string value) => _texts[key] = value;
        public void Save() { }
    }
}
