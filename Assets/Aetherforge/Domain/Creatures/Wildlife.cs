using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Movement;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Creatures
{
    public enum Habitat { Town, Pasture, Meadow, Forest, River, Sky }

    public enum WildGait { Walk, Hop, Swim, Fly }

    /// <summary>Ordered by arousal: comparisons such as "at least Alert" are meaningful.</summary>
    public enum WildMood { Rest, Feed, Wander, Calming, Alert, Flee }

    public enum WildDetail { Full, Simple, Dormant }

    /// <summary>How loud the player is, 0 to 1, from the gait.</summary>
    public static class Noise
    {
        public const float Still = 0f, Crouch = 0.15f, Walk = 0.45f, Run = 0.75f, Sprint = 1f;
    }

    /// <summary>What an animal perceives of a threat this frame: distance, whether it is seen, and its noise.</summary>
    public readonly struct Stimulus
    {
        public Stimulus(float distance, bool visible, float noise)
        {
            Distance = distance;
            Visible = visible;
            Noise = noise;
        }

        public float Distance { get; }
        public bool Visible { get; }
        public float Noise { get; }
    }

    /// <summary>
    /// One species (3.2 §9). Every number is a design target, tuned in play. <see cref="Model"/> is the prefab id of an
    /// animated model in the project, or null while none exists: such a species is never shown as an animated animal.
    /// </summary>
    public sealed class SpeciesProfile
    {
        public string Id;
        public Habitat Habitat;
        public WildGait Gait;
        public int ActiveFrom = 0, ActiveTo = 24;
        public int GroupMin = 1, GroupMax = 1;
        public float WalkSpeed, FleeSpeed;
        public float SightRange, HearingRange;
        /// <summary>Threat level (0..1) that starts the alert, and the lower one under which it ends.</summary>
        public float AlertOn, AlertOff;
        /// <summary>Above this threat level, or closer than <see cref="SafeDistance"/>, the alert becomes flight.</summary>
        public float FleeOn = 0.8f;
        public float SafeDistance;
        public float ReactionDelay;
        public float CalmDelay, CalmSeconds;
        public string Model;
        public string Sound;
    }

    /// <summary>The planned species with their habitat and behaviour targets. Models are attached when a rig exists.</summary>
    public static class SpeciesBook
    {
        private static readonly SpeciesProfile[] Profiles =
        {
            P("dog", Habitat.Town, WildGait.Walk, 1.4f, 6f, 20f, 25f, 0.55f, 0.3f, 2f, 0.3f, model: "TownAnimal.Dog"),
            P("cat", Habitat.Town, WildGait.Walk, 0.9f, 5f, 12f, 14f, 0.5f, 0.25f, 2.5f, 0.2f, model: "TownAnimal.Cat"),
            P("hen", Habitat.Town, WildGait.Walk, 0.6f, 3f, 8f, 10f, 0.45f, 0.25f, 2f, 0.2f, 3, 8),
            P("horse", Habitat.Pasture, WildGait.Walk, 1.6f, 8f, 25f, 30f, 0.6f, 0.35f, 3f, 0.4f, 1, 4, model: "Horse"),
            P("donkey", Habitat.Pasture, WildGait.Walk, 1.2f, 4f, 15f, 20f, 0.65f, 0.4f, 2.5f, 0.6f),
            P("sheep", Habitat.Pasture, WildGait.Walk, 0.8f, 3.5f, 18f, 20f, 0.5f, 0.3f, 5f, 0.5f, 4, 12),
            P("rabbit", Habitat.Meadow, WildGait.Hop, 1f, 7f, 15f, 18f, 0.45f, 0.25f, 6f, 0.15f, 1, 3),
            P("deer", Habitat.Forest, WildGait.Walk, 1.3f, 10f, 40f, 45f, 0.45f, 0.25f, 12f, 0.4f, 2, 5),
            P("fox", Habitat.Forest, WildGait.Walk, 1.2f, 8f, 25f, 30f, 0.4f, 0.2f, 10f, 0.3f, active: (19, 7)),
            P("boar", Habitat.Forest, WildGait.Walk, 1.1f, 7f, 15f, 25f, 0.55f, 0.35f, 6f, 0.5f, 1, 4),
            P("frog", Habitat.River, WildGait.Hop, 0.4f, 2.5f, 6f, 8f, 0.4f, 0.2f, 2.5f, 0.15f, 1, 3),
            P("trout", Habitat.River, WildGait.Swim, 0.5f, 3f, 5f, 4f, 0.45f, 0.25f, 2.5f, 0.1f, 1, 4),
            P("pigeon", Habitat.Sky, WildGait.Fly, 0.5f, 8f, 10f, 12f, 0.45f, 0.25f, 4f, 0.2f, 2, 8)
        };

        private static SpeciesProfile P(string id, Habitat habitat, WildGait gait, float walk, float flee, float sight, float hearing, float on, float off,
            float safe, float reaction, int groupMin = 1, int groupMax = 1, string model = null, (int from, int to)? active = null) =>
            new SpeciesProfile
            {
                Id = id, Habitat = habitat, Gait = gait, WalkSpeed = walk, FleeSpeed = flee, SightRange = sight, HearingRange = hearing,
                AlertOn = on, AlertOff = off, SafeDistance = safe, ReactionDelay = reaction, CalmDelay = 4f, CalmSeconds = 6f,
                GroupMin = groupMin, GroupMax = groupMax, Model = model, Sound = "wild." + id,
                ActiveFrom = active?.from ?? 0, ActiveTo = active?.to ?? 24
            };

        public static IEnumerable<SpeciesProfile> All => Profiles;
        public static SpeciesProfile Get(string id) => Profiles.FirstOrDefault(p => p.Id == id);

        /// <summary>Active at this hour (a span such as 19 to 7 wraps round midnight).</summary>
        public static bool Active(SpeciesProfile p, int hour) =>
            p.ActiveFrom <= p.ActiveTo ? hour >= p.ActiveFrom && hour < p.ActiveTo : hour >= p.ActiveFrom || hour < p.ActiveTo;
    }

    /// <summary>
    /// The behaviour of one wild animal: rest, feed and wander when calm; alert after a reaction delay when the threat
    /// rises above its start threshold; flight when too close; back to calm only after the threat has stayed under a
    /// lower threshold for a while. Pure and deterministic for a seed.
    /// </summary>
    public sealed class WildBrain
    {
        private readonly Random _random;
        private float _pending, _quiet, _calming, _idleLeft;

        public WildBrain(SpeciesProfile profile, int seed)
        {
            Profile = profile;
            _random = new Random(seed);
            Mood = WildMood.Rest;
            _idleLeft = 2f + (float)_random.NextDouble() * 4f;
        }

        public SpeciesProfile Profile { get; }
        public WildMood Mood { get; private set; }
        public float LastThreat { get; private set; }
        public float Speed => Mood == WildMood.Flee ? Profile.FleeSpeed : Mood == WildMood.Wander ? Profile.WalkSpeed : 0f;

        /// <summary>
        /// Threat from 0 to 1. Seen: closer is worse, and a moving, noisy player more than a still one. Heard: the
        /// noise carries farther the louder it is. A sprint is heard from afar, a crouched step only very close.
        /// </summary>
        public static float Threat(SpeciesProfile p, Stimulus s)
        {
            float seen = s.Visible ? Clamp01(1f - s.Distance / p.SightRange) * (0.5f + 0.5f * s.Noise) : 0f;
            float heard = s.Noise > 0f ? Clamp01(1f - s.Distance / (p.HearingRange * s.Noise)) : 0f;
            return Math.Max(seen, heard);
        }

        public void Tick(float dt, Stimulus s)
        {
            float threat = Threat(Profile, s);
            LastThreat = threat;
            bool tooClose = s.Distance < Profile.SafeDistance && threat > Profile.AlertOff;

            switch (Mood)
            {
                case WildMood.Flee:
                    if (threat < Profile.AlertOn && s.Distance > Profile.SafeDistance * 1.5f) Mood = WildMood.Alert;
                    _quiet = 0f;
                    return;
                case WildMood.Alert:
                    if (tooClose || threat >= Profile.FleeOn)
                    {
                        Mood = WildMood.Flee;
                        return;
                    }
                    _quiet = threat <= Profile.AlertOff ? _quiet + dt : 0f;
                    if (_quiet >= Profile.CalmDelay)
                    {
                        Mood = WildMood.Calming;
                        _calming = Profile.CalmSeconds;
                    }
                    return;
            }

            // Calm moods: a threat must last its reaction delay before the animal reacts.
            _pending = threat >= Profile.AlertOn || tooClose ? _pending + dt : 0f;
            if (_pending >= Profile.ReactionDelay)
            {
                _pending = 0f;
                _quiet = 0f;
                Mood = tooClose || threat >= Profile.FleeOn ? WildMood.Flee : WildMood.Alert;
                return;
            }

            if (Mood == WildMood.Calming)
            {
                _calming -= dt;
                if (_calming <= 0f) NextIdle();
                return;
            }
            _idleLeft -= dt;
            if (_idleLeft <= 0f) NextIdle();
        }

        private void NextIdle()
        {
            double roll = _random.NextDouble();
            Mood = roll < 0.35 ? WildMood.Rest : roll < 0.75 ? WildMood.Feed : WildMood.Wander;
            _idleLeft = 3f + (float)_random.NextDouble() * 6f;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// Where to flee: a reachable point that increases the distance to the threat, straight away if possible, then
    /// turning progressively to the sides. Never towards the threat; null means stay still (cornered).
    /// </summary>
    public static class FleeRoute
    {
        private static readonly float[] Turns = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f };

        /// <param name="passable">Whether the straight move from a to b is free (no wall, cliff or deep water for this gait).</param>
        public static PlanarVector? Choose(PlanarVector me, PlanarVector threat, float distance, Func<PlanarVector, PlanarVector, bool> passable)
        {
            PlanarVector away = me - threat;
            float length = away.Magnitude;
            away = length > 1e-4f ? away * (1f / length) : new PlanarVector(0f, 1f);
            foreach (float turn in Turns)
            {
                double r = turn * Math.PI / 180.0;
                var dir = new PlanarVector((float)(away.X * Math.Cos(r) - away.Z * Math.Sin(r)), (float)(away.X * Math.Sin(r) + away.Z * Math.Cos(r)));
                PlanarVector target = me + dir * distance;
                if ((target - threat).Magnitude <= length + 0.5f) continue;
                if (passable(me, target)) return target;
            }
            return null;
        }
    }

    /// <summary>The player's view, to keep animals from appearing in front of the camera.</summary>
    public readonly struct Viewer
    {
        public Viewer(PlanarVector position, PlanarVector forward, float fieldOfViewDegrees, float sight)
        {
            Position = position;
            float m = forward.Magnitude;
            Forward = m > 1e-4f ? forward * (1f / m) : new PlanarVector(0f, 1f);
            HalfAngleCos = (float)Math.Cos(fieldOfViewDegrees * 0.5 * Math.PI / 180.0);
            Sight = sight;
        }

        public PlanarVector Position { get; }
        public PlanarVector Forward { get; }
        public float HalfAngleCos { get; }
        public float Sight { get; }

        public bool Sees(PlanarVector p)
        {
            PlanarVector to = p - Position;
            float d = to.Magnitude;
            if (d > Sight) return false;
            if (d < 1e-3f) return true;
            return (to.X * Forward.X + to.Z * Forward.Z) / d >= HalfAngleCos;
        }
    }

    public sealed class WildZone
    {
        public WildZone(string id, Habitat habitat, PlanarVector centre, float radius, int cap)
        {
            Id = id;
            Habitat = habitat;
            Centre = centre;
            Radius = radius;
            Cap = cap;
        }

        public string Id { get; }
        public Habitat Habitat { get; }
        public PlanarVector Centre { get; }
        public float Radius { get; }
        public int Cap { get; }
        internal string[] Species = Array.Empty<string>();
    }

    public sealed class WildAnimal
    {
        internal WildAnimal(string id, SpeciesProfile species, string zone, PlanarVector position, int seed)
        {
            Id = id;
            Species = species;
            Zone = zone;
            Position = position;
            Brain = new WildBrain(species, seed);
        }

        public string Id { get; }
        public SpeciesProfile Species { get; }
        public string Zone { get; }
        public PlanarVector Position { get; set; }
        public WildBrain Brain { get; }
        /// <summary>0 wild; above 0 the animal is known and kept with its identity across saves.</summary>
        public float Trust { get; set; }
        public bool Adopted { get; internal set; }
    }

    public readonly struct WildSpawn
    {
        public WildSpawn(WildAnimal animal) => Animal = animal;
        public WildAnimal Animal { get; }
        public PlanarVector Position => Animal.Position;
    }

    /// <summary>
    /// Populations per habitat zone: caps, valid places, appearances out of sight only, detail by distance, and tame
    /// animals kept by id. Wild ones are not saved: they come back as new animals, out of view.
    /// </summary>
    public sealed class WildPopulation
    {
        public const float FullDetail = 40f, SimpleDetail = 150f;

        private readonly Random _random;
        private readonly Dictionary<string, WildZone> _zones = new Dictionary<string, WildZone>(StringComparer.Ordinal);
        private readonly Dictionary<string, WildAnimal> _animals = new Dictionary<string, WildAnimal>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pending = new Dictionary<string, string>(StringComparer.Ordinal);
        private int _next = 1;

        public WildPopulation(int seed) => _random = new Random(seed);

        public IEnumerable<WildAnimal> Animals => _animals.Values;
        public IEnumerable<WildAnimal> Tame => _animals.Values.Where(a => a.Adopted);
        public IEnumerable<WildZone> Zones => _zones.Values;

        public static WildDetail DetailAt(float distance) =>
            distance <= FullDetail ? WildDetail.Full : distance <= SimpleDetail ? WildDetail.Simple : WildDetail.Dormant;

        public void Zone(WildZone zone, params string[] species)
        {
            zone.Species = species;
            _zones[zone.Id] = zone;
        }

        public int CountIn(string zone) => _animals.Values.Count(a => a.Zone == zone && !a.Adopted);

        /// <summary>
        /// Tries a few places in the zone: valid for the species (not in a wall, not on a roof) and out of the player's
        /// view. Returns false when the zone is full or no place qualifies this time.
        /// </summary>
        public bool TrySpawn(string zoneId, Viewer viewer, Func<PlanarVector, bool> valid, out WildSpawn spawn)
        {
            spawn = default;
            if (!_zones.TryGetValue(zoneId, out WildZone zone) || zone.Species.Length == 0 || CountIn(zoneId) >= zone.Cap) return false;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                double angle = _random.NextDouble() * Math.PI * 2.0, radius = Math.Sqrt(_random.NextDouble()) * zone.Radius;
                var p = new PlanarVector(zone.Centre.X + (float)(Math.Cos(angle) * radius), zone.Centre.Z + (float)(Math.Sin(angle) * radius));
                if (viewer.Sees(p) || !valid(p)) continue;
                SpeciesProfile species = SpeciesBook.Get(zone.Species[_random.Next(zone.Species.Length)]);
                if (species == null) return false;
                var animal = new WildAnimal(zone.Id + "." + _next++, species, zone.Id, p, _random.Next());
                _animals[animal.Id] = animal;
                spawn = new WildSpawn(animal);
                return true;
            }
            return false;
        }

        /// <summary>A wild animal that went out of range is forgotten; a tame one never is.</summary>
        public void Forget(string id)
        {
            if (_animals.TryGetValue(id, out WildAnimal a) && !a.Adopted) _animals.Remove(id);
        }

        /// <summary>A known animal (a hen of the town, a tamed fox): one identity, restored from the save if there is one.</summary>
        public WildAnimal Adopt(string id, string species, PlanarVector position)
        {
            if (_animals.TryGetValue(id, out WildAnimal existing)) return existing;
            var animal = new WildAnimal(id, SpeciesBook.Get(species), null, position, id.GetHashCode()) { Adopted = true };
            _animals[id] = animal;
            if (_pending.TryGetValue(id, out string saved))
            {
                _pending.Remove(id);
                Apply(animal, saved);
            }
            return animal;
        }

        public void WriteTo(SaveData data) =>
            data.Wildlife = Tame.Select(a => new SavedEntry
                {
                    Key = a.Id,
                    Value = string.Join("|", a.Position.X.ToString("0.###", CultureInfo.InvariantCulture), a.Position.Z.ToString("0.###", CultureInfo.InvariantCulture),
                        a.Trust.ToString("0.###", CultureInfo.InvariantCulture), a.Species?.Id ?? "")
                })
                .Concat(_pending.Select(p => new SavedEntry { Key = p.Key, Value = p.Value }))
                .OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (SavedEntry entry in data.Wildlife ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(entry?.Key) || entry.Value == null) continue;
                if (_animals.TryGetValue(entry.Key, out WildAnimal a)) Apply(a, entry.Value);
                else _pending[entry.Key] = entry.Value;
            }
        }

        private static void Apply(WildAnimal a, string value)
        {
            string[] p = value.Split('|');
            if (p.Length < 3) return;
            if (float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                a.Position = new PlanarVector(x, z);
            if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float trust)) a.Trust = Math.Max(0f, Math.Min(1f, trust));
        }
    }
}
