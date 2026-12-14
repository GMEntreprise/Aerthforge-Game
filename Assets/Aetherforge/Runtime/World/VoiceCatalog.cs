using System;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>
    /// Recorded lines by speaker, language and text key. A missing line is simply not played: the subtitle stays,
    /// and no other language is ever substituted.
    /// </summary>
    [CreateAssetMenu(menuName = "Aetherforge/Voice catalog")]
    public sealed class VoiceCatalog : ScriptableObject
    {
        [Serializable]
        public struct Line
        {
            public string Speaker;
            /// <summary>0 French, 1 English, 2 Spanish, as the language setting.</summary>
            public int Language;
            public string Key;
            public AudioClip Clip;
        }

        [SerializeField] private Line[] _lines = Array.Empty<Line>();

        public int Count => _lines.Length;

        public AudioClip Find(string speaker, int language, string key)
        {
            foreach (Line line in _lines)
                if (line.Language == language && line.Key == key && line.Speaker == speaker && line.Clip != null) return line.Clip;
            return null;
        }
    }
}
