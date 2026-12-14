using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherforge.Localization
{
    /// <summary>One language. Adding a language means adding one asset, not touching the UI.</summary>
    [CreateAssetMenu(menuName = "Aetherforge/Text Table")]
    public sealed class TextTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Key;
            [TextArea] public string Text;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        public TextTable Fallback;
        private Dictionary<string, string> _lookup;

        public bool TryGet(string key, out string text)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (Entry entry in _entries) _lookup.Add(entry.Key, entry.Text);
            }
            return _lookup.TryGetValue(key, out text) || Fallback && Fallback.TryGet(key, out text);
        }

        public string Get(string key)
        {
            if (TryGet(key, out string text)) return text;
            Debug.LogError("Missing text '" + key + "' in " + name, this);
            return key;
        }
    }
}
