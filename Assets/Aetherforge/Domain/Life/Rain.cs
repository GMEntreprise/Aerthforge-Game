using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    public enum ClothPart { Head, Torso, Hands, Legs, Feet, Back }

    public enum Exposure { Sheltered, Rain, Wading, Swimming }

    public struct DryingWeather
    {
        /// <summary>0..1 each: sunshine, wind, warmth of the air or of a hearth nearby.</summary>
        public float Sun, Wind, Warmth;
    }

    /// <summary>
    /// How wet each garment is, 0 to 1, by garment instance (phase 1.4F): it follows the piece, not the body, so a
    /// piece taken off and put on again keeps its water. Rain wets the exposed parts, wading the feet and legs,
    /// swimming everything; drying depends on shelter, sun, wind and warmth. Saved.
    /// </summary>
    public sealed class Wetness
    {
        public const float RainSeconds = 180f, WadingSeconds = 4f, BaseDryingSeconds = 1800f;

        private readonly Dictionary<string, float> _wet = new Dictionary<string, float>(StringComparer.Ordinal);

        public float this[string instance] => _wet.TryGetValue(instance, out float w) ? w : 0f;
        public IEnumerable<KeyValuePair<string, float>> All => _wet;

        public void Set(string instance, float wetness) => _wet[instance] = Math.Max(0f, Math.Min(1f, wetness));

        public void Expose(string instance, ClothPart part, Exposure exposure, float seconds)
        {
            switch (exposure)
            {
                case Exposure.Swimming:
                    Set(instance, 1f);
                    break;
                case Exposure.Wading:
                    if (part == ClothPart.Feet || part == ClothPart.Legs) Set(instance, this[instance] + seconds / WadingSeconds * (part == ClothPart.Feet ? 1f : 0.6f));
                    break;
                case Exposure.Rain:
                    // The head and shoulders take the rain first; boots last.
                    float share = part == ClothPart.Head || part == ClothPart.Torso || part == ClothPart.Back ? 1f : part == ClothPart.Feet ? 0.4f : 0.7f;
                    Set(instance, this[instance] + share * seconds / RainSeconds);
                    break;
                case Exposure.Sheltered:
                    Dry(instance, seconds, new DryingWeather());
                    break;
            }
        }

        public void Dry(string instance, float seconds, DryingWeather weather)
        {
            float rate = (1f + 2f * weather.Sun + 1.5f * weather.Wind + 2f * weather.Warmth) / BaseDryingSeconds;
            Set(instance, this[instance] - rate * seconds);
            if (this[instance] <= 0f) _wet.Remove(instance);
        }

        /// <summary>How much darker wet fabric looks: noticeable, never black.</summary>
        public static float Darken(float wetness) => 0.35f * Math.Max(0f, Math.Min(1f, wetness));

        /// <summary>Wet cloth is a little smoother, never glossy like plastic.</summary>
        public static float Smoothness(float wetness, float dry) => dry + (0.5f - dry) * Math.Max(0f, Math.Min(1f, wetness)) * 0.6f;

        public void WriteTo(SaveData data) =>
            data.Wetness = _wet.Where(w => w.Value > 0f).OrderBy(w => w.Key, StringComparer.Ordinal)
                .Select(w => new SavedEntry { Key = w.Key, Value = w.Value.ToString("0.###", CultureInfo.InvariantCulture) }).ToArray();

        public void ReadFrom(SaveData data)
        {
            _wet.Clear();
            foreach (SavedEntry e in data.Wetness ?? Array.Empty<SavedEntry>())
                if (!string.IsNullOrWhiteSpace(e?.Key) && float.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float w)) Set(e.Key, w);
        }
    }

    /// <summary>
    /// Shelters from the rain with a real capacity (phase 1.4F): an awning, a porch, the inn. A resident books a place
    /// before walking there; a full shelter sends them to the next one; nobody queues in a doorway.
    /// </summary>
    public sealed class Shelters
    {
        private sealed class Shelter
        {
            public string Id;
            public int Capacity;
            public float X, Z;
            public readonly HashSet<string> Guests = new HashSet<string>(StringComparer.Ordinal);
        }

        private readonly List<Shelter> _shelters = new List<Shelter>();

        public void Add(string id, int capacity, float x, float z) => _shelters.Add(new Shelter { Id = id, Capacity = capacity, X = x, Z = z });

        public int Occupancy(string id) => _shelters.First(s => s.Id == id).Guests.Count;
        public string Of(string resident) => _shelters.FirstOrDefault(s => s.Guests.Contains(resident))?.Id;

        /// <summary>The nearest shelter with room that the resident can reach, booked for them; null when none is left.</summary>
        public string Book(string resident, float x, float z, Func<string, bool> reachable = null)
        {
            string held = Of(resident);
            if (held != null) return held;
            Shelter chosen = _shelters.Where(s => s.Guests.Count < s.Capacity && (reachable == null || reachable(s.Id)))
                .OrderBy(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)).FirstOrDefault();
            chosen?.Guests.Add(resident);
            return chosen?.Id;
        }

        public void Release(string resident)
        {
            foreach (Shelter s in _shelters) s.Guests.Remove(resident);
        }
    }

    /// <summary>Waits for a dry spell long enough before people leave their shelter (phase 1.4F).</summary>
    public sealed class Lull
    {
        private readonly float _needed;
        private float _dry;

        public Lull(float seconds) => _needed = seconds;

        /// <summary>True once it has been dry for long enough.</summary>
        public bool Update(bool raining, float seconds)
        {
            _dry = raining ? 0f : _dry + seconds;
            return _dry >= _needed;
        }
    }

    public enum Ground { Stone, Wood, Grass, Dirt, Mud, Sand, Snow }

    public enum PrintKind { None, Wet, Mud, Sand, Snow }

    public enum Walker { Boots, Hooves, Paws, Wheels }

    /// <summary>
    /// Footprints from validated foot contacts (phase 1.4F): soft ground always keeps a print, stone only while the
    /// soles are still wet from the river; nothing in deep water.
    /// </summary>
    public sealed class Footprints
    {
        public const int WetSteps = 12;

        private int _wetSteps;

        public PrintKind Step(Ground ground, bool inWater, bool deepWater)
        {
            if (deepWater) return PrintKind.None;
            if (inWater)
            {
                _wetSteps = WetSteps;
                return PrintKind.None;
            }
            bool wet = _wetSteps > 0;
            if (_wetSteps > 0) _wetSteps--;
            switch (ground)
            {
                case Ground.Mud: return PrintKind.Mud;
                case Ground.Sand: return PrintKind.Sand;
                case Ground.Snow: return PrintKind.Snow;
                case Ground.Stone:
                case Ground.Wood: return wet ? PrintKind.Wet : PrintKind.None;
                default: return PrintKind.None;
            }
        }

        public static string Shape(Walker walker)
        {
            switch (walker)
            {
                case Walker.Hooves: return "print.hoof";
                case Walker.Paws: return "print.paw";
                case Walker.Wheels: return "print.wheel";
                default: return "print.boot";
            }
        }
    }

    /// <summary>A bounded set of prints: the oldest are reused, and they fade sooner in the rain.</summary>
    public sealed class Trail
    {
        private readonly int _capacity;
        private readonly Queue<(float x, float z, float at)> _prints = new Queue<(float, float, float)>();

        public Trail(int capacity) => _capacity = capacity;

        public int Count => _prints.Count;
        public static float Life(bool raining) => raining ? 20f : 90f;

        /// <summary>Adds a print; returns true when an old one was reused.</summary>
        public bool Add(float x, float z, float now)
        {
            bool reused = _prints.Count >= _capacity;
            if (reused) _prints.Dequeue();
            _prints.Enqueue((x, z, now));
            return reused;
        }

        public void Expire(float now, bool raining)
        {
            while (_prints.Count > 0 && now - _prints.Peek().at > Life(raining)) _prints.Dequeue();
        }
    }
}
