using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    public enum HorseGait { Halt, Walk, Trot, Gallop }

    /// <summary>Which sides of the horse have room for a body to stand (from the scene's capsule checks).</summary>
    public enum MountRoom { None, Left, Right, Both }

    public enum MountCheck { Left, Right, NoRoom, HandsFull, Taken, Shying, Unknown }

    /// <summary>
    /// Trust, fear and familiarity of one horse towards the player (phase 1.7D). Calm care builds trust slowly and is
    /// capped when repeated; a fright raises fear without touching trust; fear enters and leaves at different
    /// thresholds so the horse never flickers between calm and shying.
    /// </summary>
    public sealed class HorseBond
    {
        public const float CareInterval = 20f, CareGain = 0.04f, ShyAbove = 0.6f, CalmBelow = 0.25f, CalmRate = 0.03f;

        private float _lastCare = float.NegativeInfinity;
        private bool _shy;

        public float Trust { get; private set; }
        public float Fear { get; private set; }
        public bool RefusesRider => _shy;

        /// <summary>A stroke of the neck: worth something only if the last one is a while ago.</summary>
        public void Pet(float now)
        {
            float rest = Math.Min(1f, (now - _lastCare) / CareInterval);
            if (float.IsInfinity(rest) || float.IsNaN(rest)) rest = 1f;
            _lastCare = now;
            Trust = Math.Min(1f, Trust + CareGain * rest);
            Fear = Math.Max(0f, Fear - 0.1f);
            Update();
        }

        /// <summary>A sudden noise, a cart, a storm: 0 an ear turns, 1 a real fright. Trust softens it.</summary>
        public void Startle(float strength)
        {
            Fear = Math.Min(1f, Math.Max(Fear, strength * (1f - 0.5f * Trust)));
            Update();
        }

        public void Calm(float seconds)
        {
            Fear = Math.Max(0f, Fear - CalmRate * seconds * (1f + Trust));
            Update();
        }

        private void Update()
        {
            if (!_shy && Fear > ShyAbove) _shy = true;
            else if (_shy && Fear < CalmBelow) _shy = false;
        }

        internal string Write() => Trust.ToString("0.###", CultureInfo.InvariantCulture) + "|" + Fear.ToString("0.###", CultureInfo.InvariantCulture);

        internal void Read(string trust, string fear)
        {
            Trust = Parse(trust);
            Fear = Parse(fear);
            Update();
        }

        private static float Parse(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && !float.IsNaN(v) ? Math.Max(0f, Math.Min(1f, v)) : 0f;
    }

    public sealed class HorseState
    {
        internal HorseState(string id, string box)
        {
            Id = id;
            Box = box;
        }

        public string Id { get; }
        /// <summary>Its own box at the stable, where it goes back and where it is safe.</summary>
        public string Box { get; }
        public float X { get; set; } = float.NaN;
        public float Z { get; set; } = float.NaN;
        public float Yaw { get; set; }
        public HorseBond Bond { get; } = new HorseBond();
        public string Rider { get; internal set; }
        /// <summary>No known place yet, or the known one was invalid: the horse is in its box.</summary>
        public bool AtBox => float.IsNaN(X) || float.IsNaN(Z);
    }

    /// <summary>Allowed gaits by circumstance (phase 1.7D): the courtyard and people nearby slow the horse.</summary>
    public static class Riding
    {
        public static HorseGait AllowedGait(HorseGait wanted, float nearestPerson, bool inCourtyard)
        {
            HorseGait limit = nearestPerson < 1.5f ? HorseGait.Halt : nearestPerson < 4f ? HorseGait.Walk : nearestPerson < 10f ? HorseGait.Trot : HorseGait.Gallop;
            if (inCourtyard && limit > HorseGait.Walk) limit = HorseGait.Walk;
            return wanted < limit ? wanted : limit;
        }

        public static float Speed(HorseGait gait) => gait == HorseGait.Gallop ? 8f : gait == HorseGait.Trot ? 4f : gait == HorseGait.Walk ? 1.7f : 0f;
    }

    /// <summary>
    /// The horses of a stable and their riders (phase 1.7D): one rider per horse and one horse per rider, mounting from
    /// a side with room and free hands, dismounting only where a side is safe, all saved with the horse's place and
    /// bond. Loading an old save never adds a second horse; an invalid place sends the horse back to its box.
    /// </summary>
    public sealed class Stable
    {
        private readonly string _id;
        private readonly Dictionary<string, HorseState> _horses = new Dictionary<string, HorseState>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pending = new Dictionary<string, string>(StringComparer.Ordinal);

        public Stable(string id) => _id = id;

        public int Count => _horses.Count;
        public IEnumerable<HorseState> Horses => _horses.Values;
        public HorseState this[string id] => _horses.TryGetValue(id, out HorseState h) ? h : null;
        public string RiderOf(string horse) => this[horse]?.Rider;
        public string MountOf(string rider) => _horses.Values.FirstOrDefault(h => h.Rider == rider)?.Id;

        /// <summary>Declares a horse of the scene; the saved one, if any, is restored. Declaring twice keeps the first.</summary>
        public HorseState Add(string id, string box)
        {
            if (_horses.TryGetValue(id, out HorseState existing)) return existing;
            var horse = new HorseState(id, box);
            _horses[id] = horse;
            if (_pending.TryGetValue(id, out string saved))
            {
                _pending.Remove(id);
                Apply(horse, saved);
            }
            return horse;
        }

        public MountCheck CanMount(string horse, string rider, bool handsFree, MountRoom room)
        {
            HorseState h = this[horse];
            if (h == null) return MountCheck.Unknown;
            if (h.Rider != null && h.Rider != rider || MountOf(rider) != null && MountOf(rider) != horse) return MountCheck.Taken;
            if (!handsFree) return MountCheck.HandsFull;
            if (h.Bond.RefusesRider) return MountCheck.Shying;
            return Side(room);
        }

        public bool Mount(string horse, string rider)
        {
            HorseState h = this[horse];
            if (h == null || h.Rider != null || MountOf(rider) != null) return false;
            h.Rider = rider;
            return true;
        }

        /// <summary>Gets off on a side with room; with none, the rider stays in the saddle.</summary>
        public MountCheck Dismount(string horse, string rider, MountRoom room)
        {
            HorseState h = this[horse];
            if (h == null || h.Rider != rider) return MountCheck.Unknown;
            MountCheck side = Side(room);
            if (side == MountCheck.NoRoom) return side;
            h.Rider = null;
            return side;
        }

        /// <summary>The left side is the usual one; the right when the left is blocked.</summary>
        private static MountCheck Side(MountRoom room) =>
            room == MountRoom.Both || room == MountRoom.Left ? MountCheck.Left : room == MountRoom.Right ? MountCheck.Right : MountCheck.NoRoom;

        public void WriteTo(SaveData data)
        {
            var entries = (data.Horses ?? Array.Empty<SavedEntry>()).Where(e => !_horses.ContainsKey(e.Key)).ToList();
            foreach (HorseState h in _horses.Values)
                entries.Add(new SavedEntry
                {
                    Key = h.Id,
                    Value = string.Join("|", F(h.X), F(h.Z), F(h.Yaw), h.Bond.Write(), h.Rider ?? "")
                });
            entries.AddRange(_pending.Select(p => new SavedEntry { Key = p.Key, Value = p.Value }));
            data.Horses = entries.GroupBy(e => e.Key).Select(g => g.Last()).OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
        }

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (SavedEntry e in data.Horses ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(e?.Key) || e.Value == null) continue;
                if (_horses.TryGetValue(e.Key, out HorseState h)) Apply(h, e.Value);
                else _pending[e.Key] = e.Value;
            }
        }

        private static void Apply(HorseState h, string value)
        {
            string[] p = value.Split('|');
            if (p.Length != 6) return;
            float x = Parse(p[0]), z = Parse(p[1]);
            bool valid = !float.IsNaN(x) && !float.IsNaN(z) && Math.Abs(x) < 1000f && Math.Abs(z) < 1000f;
            h.X = valid ? x : float.NaN;
            h.Z = valid ? z : float.NaN;
            h.Yaw = valid ? Parse(p[2]) : 0f;
            h.Bond.Read(p[3], p[4]);
            h.Rider = valid && p[5].Length > 0 ? p[5] : null;
        }

        private static string F(float v) => float.IsNaN(v) ? "nan" : v.ToString("0.###", CultureInfo.InvariantCulture);

        private static float Parse(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : float.NaN;
    }
}
