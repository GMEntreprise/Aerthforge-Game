using System;
using System.Globalization;
using System.Text;

namespace Aetherforge.Domain.Character
{
    public enum NameError { None, Empty, TooLong, UnsupportedCharacter }

    /// <summary>Displayed name. Never used as an identifier.</summary>
    public readonly struct CharacterName
    {
        public const int MaxLength = 24;
        public readonly string Value;

        private CharacterName(string value) => Value = value;
        public override string ToString() => Value ?? string.Empty;

        public static NameError TryParse(string raw, out CharacterName name)
        {
            name = default;
            if (string.IsNullOrWhiteSpace(raw)) return NameError.Empty;
            var text = new StringBuilder();
            bool readable = false;
            foreach (char c in raw.Trim().Normalize(NormalizationForm.FormC))
            {
                UnicodeCategory category = char.GetUnicodeCategory(c);
                if (category == UnicodeCategory.Control || category == UnicodeCategory.Format || category == UnicodeCategory.LineSeparator ||
                    category == UnicodeCategory.ParagraphSeparator || category == UnicodeCategory.PrivateUse) return NameError.UnsupportedCharacter;
                bool space = char.IsWhiteSpace(c);
                if (space && text[text.Length - 1] == ' ') continue;
                text.Append(space ? ' ' : c);
                readable |= char.IsLetterOrDigit(c) || char.IsSurrogate(c);
            }
            if (!readable) return NameError.Empty;
            string value = text.ToString();
            if (new StringInfo(value).LengthInTextElements > MaxLength) return NameError.TooLong;
            name = new CharacterName(value);
            return NameError.None;
        }
    }

    public sealed class PlayerProfile
    {
        public PlayerProfile(string id, CharacterName name)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A profile needs an identifier.", nameof(id));
            if (name.Value == null) throw new ArgumentException("A profile needs a name.", nameof(name));
            Id = id;
            Name = name;
        }

        public string Id { get; }
        public CharacterName Name { get; }

        public static PlayerProfile Create(CharacterName name) => new PlayerProfile(Guid.NewGuid().ToString("N"), name);
        public PlayerProfile Rename(CharacterName name) => new PlayerProfile(Id, name);
    }
}
