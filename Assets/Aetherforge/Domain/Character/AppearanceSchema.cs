using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Aetherforge.Domain.Character
{
    public enum AppearanceCategory { Identity, Skin, Face, Hair, Eyes, Silhouette, Outfit, Accessories }

    /// <summary>One customisable property: either a closed list of option identifiers or a quantised range.</summary>
    public sealed class AppearanceField
    {
        private AppearanceField(string id, AppearanceCategory category, string defaultValue)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An appearance field needs an identifier.", nameof(id));
            Id = id;
            Category = category;
            Default = defaultValue;
        }

        public string Id { get; }
        public AppearanceCategory Category { get; }
        public string Default { get; private set; }
        public IReadOnlyList<string> Options { get; private set; } = Array.Empty<string>();
        public float Min { get; private set; }
        public float Max { get; private set; }
        public float Step { get; private set; }
        public bool IsRange => Step > 0f;

        public static AppearanceField Choice(string id, AppearanceCategory category, string defaultValue, params string[] options)
        {
            var field = new AppearanceField(id, category, defaultValue) { Options = Array.AsReadOnly((string[])options.Clone()) };
            if (options.Any(string.IsNullOrWhiteSpace) || options.Distinct().Count() != options.Length) throw new ArgumentException(id + " has empty or duplicated options.");
            if (!options.Contains(defaultValue)) throw new ArgumentException(id + " has a default that is not an option.");
            return field;
        }

        public static AppearanceField Range(string id, AppearanceCategory category, float min, float max, float step, float defaultValue)
        {
            if (!(min < max) || !(step > 0f) || !(defaultValue >= min && defaultValue <= max)) throw new ArgumentException(id + " has an invalid range.");
            var field = new AppearanceField(id, category, null) { Min = min, Max = max, Step = step };
            field.Default = field.Quantise(defaultValue);
            return field;
        }

        /// <summary>Returns the stored form of a value, or false when the value means nothing for this field.</summary>
        public bool TryNormalize(string raw, out string value)
        {
            value = raw;
            if (!IsRange) return raw != null && Options.Contains(raw);
            if (!float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) || float.IsNaN(number)) return false;
            value = Quantise(number);
            return true;
        }

        internal string RandomValue(Random random) =>
            IsRange ? Quantise(Min + (Max - Min) * (float)random.NextDouble()) : Options[random.Next(Options.Count)];

        private string Quantise(float number)
        {
            float clamped = Math.Max(Min, Math.Min(Max, number));
            double steps = Math.Round((clamped - Min) / Step, MidpointRounding.AwayFromZero);
            return Math.Min(Max, Min + steps * Step).ToString("0.###", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Every customisable field of a character. The only place where option validity is decided.</summary>
    public sealed class AppearanceSchema
    {
        private readonly Dictionary<string, AppearanceField> _byId;

        public AppearanceSchema(IEnumerable<AppearanceField> fields)
        {
            Fields = fields.ToArray();
            if (Fields.Select(f => f.Id).Distinct().Count() != Fields.Count) throw new ArgumentException("Duplicate appearance field.");
            _byId = Fields.ToDictionary(f => f.Id, StringComparer.Ordinal);
            Default = Create(new Dictionary<string, string>());
        }

        public IReadOnlyList<AppearanceField> Fields { get; }
        public Appearance Default { get; }

        public AppearanceField Field(string id) =>
            _byId.TryGetValue(id, out AppearanceField field) ? field : throw new ArgumentException("Unknown appearance field: " + id);

        /// <summary>Builds a complete appearance. Unusable values fall back to defaults and are listed in <paramref name="replaced"/>.</summary>
        public Appearance Create(IEnumerable<KeyValuePair<string, string>> values, ICollection<string> replaced = null)
        {
            var result = Fields == null ? new Dictionary<string, string>() : Fields.ToDictionary(f => f.Id, f => f.Default, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in values)
            {
                if (!_byId.TryGetValue(entry.Key, out AppearanceField field)) continue;
                if (field.TryNormalize(entry.Value, out string value)) result[entry.Key] = value;
                else replaced?.Add(entry.Key);
            }
            return new Appearance(this, result);
        }
    }

    /// <summary>Immutable, always valid set of choices.</summary>
    public sealed class Appearance : IEquatable<Appearance>
    {
        private readonly AppearanceSchema _schema;
        private readonly Dictionary<string, string> _values;

        internal Appearance(AppearanceSchema schema, Dictionary<string, string> values)
        {
            _schema = schema;
            _values = values;
        }

        public string this[string field] => _values.TryGetValue(field, out string value) ? value : throw new ArgumentException("Unknown appearance field: " + field);
        public IEnumerable<KeyValuePair<string, string>> Entries => _values;
        public float Amount(string field) => float.Parse(this[field], CultureInfo.InvariantCulture);

        public Appearance With(string field, string raw)
        {
            if (!_schema.Field(field).TryNormalize(raw, out string value)) throw new ArgumentException("'" + raw + "' is not a valid " + field);
            return new Appearance(_schema, new Dictionary<string, string>(_values, StringComparer.Ordinal) { [field] = value });
        }

        public bool Equals(Appearance other) => other != null && _values.Count == other._values.Count &&
            _values.All(e => other._values.TryGetValue(e.Key, out string value) && value == e.Value);

        public override bool Equals(object obj) => Equals(obj as Appearance);

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (KeyValuePair<string, string> entry in _values)
                hash ^= (StringComparer.Ordinal.GetHashCode(entry.Key) * 397) ^ StringComparer.Ordinal.GetHashCode(entry.Value);
            return hash;
        }
    }
}
