using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    public enum Drink { None, Water, Ale, Cider, Milk }

    /// <summary>Where a tankard is: on a table of its owner, in someone's hand (borrowed or owned), or stowed in a bag.</summary>
    public enum TankardStatus { OnTable, Borrowed, Held, Stowed }

    public enum TankardRefusal { None, Unknown, Empty, Busy, Mixed, Full, Taken, NotYours, NotHeld }

    /// <summary>A sip reserved at the start of the gesture, debited once at the swallow.</summary>
    public readonly struct SipToken
    {
        internal SipToken(string tankard, int number)
        {
            Tankard = tankard;
            Number = number;
        }

        public string Tankard { get; }
        internal int Number { get; }
    }

    public sealed class Tankard
    {
        internal Tankard(string id, string owner, TankardStatus status, int capacity)
        {
            Id = id;
            Owner = owner;
            Status = status;
            CapacityMl = capacity;
        }

        public string Id { get; }
        /// <summary>The inn, until the tankard is sold: a borrowed tankard is put down, never pocketed.</summary>
        public string Owner { get; internal set; }
        public string Holder { get; internal set; }
        public string Place { get; internal set; }
        public TankardStatus Status { get; internal set; }
        public int CapacityMl { get; }
        public int VolumeMl { get; internal set; }
        public Drink Content { get; internal set; }
        public bool Sipping => _sip > 0;
        public float Level => CapacityMl == 0 ? 0f : (float)VolumeMl / CapacityMl;
        internal int _sip, _sipAmount, _sipCounter;
    }

    /// <summary>
    /// Every tankard of the world by stable id (3.1E). The identity, owner and volume of a tankard live here only;
    /// the gesture reserves a sip at its start and the swallow debits it once, with its effect, even if the animation
    /// sends the event twice. A cancelled or interrupted sip gives everything back.
    /// </summary>
    public sealed class Tankards
    {
        public const int SipMl = 100;

        private readonly Dictionary<string, Tankard> _all = new Dictionary<string, Tankard>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pending = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Raised once per swallowed sip: the tankard and the millilitres drunk.</summary>
        public event Action<Tankard, int> Swallowed;

        public Tankard this[string id] => _all.TryGetValue(id, out Tankard t) ? t : null;
        public IEnumerable<Tankard> All => _all.Values;
        public Tankard HeldBy(string holder) => _all.Values.FirstOrDefault(t => t.Holder == holder && (t.Status == TankardStatus.Borrowed || t.Status == TankardStatus.Held));

        public Tankard Add(string id, string owner, TankardStatus status, int capacityMl)
        {
            if (_all.TryGetValue(id, out Tankard existing)) return existing;
            var tankard = new Tankard(id, owner, status, capacityMl);
            _all[id] = tankard;
            if (_pending.TryGetValue(id, out string saved))
            {
                _pending.Remove(id);
                Apply(tankard, saved);
            }
            return tankard;
        }

        public TankardRefusal Take(string id, string holder)
        {
            if (!_all.TryGetValue(id, out Tankard t)) return TankardRefusal.Unknown;
            if (t.Holder != null && t.Holder != holder) return TankardRefusal.Taken;
            t.Holder = holder;
            t.Place = null;
            t.Status = t.Owner == holder ? TankardStatus.Held : TankardStatus.Borrowed;
            return TankardRefusal.None;
        }

        /// <summary>The inn sells the tankard in hand: it changes owner, not identity.</summary>
        public void Sell(string id, string buyer)
        {
            Tankard t = _all[id];
            t.Owner = buyer;
            if (t.Holder == buyer) t.Status = TankardStatus.Held;
        }

        public TankardRefusal PutDown(string id, string place)
        {
            if (!_all.TryGetValue(id, out Tankard t)) return TankardRefusal.Unknown;
            if (t.Sipping) return TankardRefusal.Busy;
            t.Holder = null;
            t.Place = place;
            t.Status = TankardStatus.OnTable;
            return TankardRefusal.None;
        }

        public TankardRefusal Stow(string id)
        {
            if (!_all.TryGetValue(id, out Tankard t)) return TankardRefusal.Unknown;
            if (t.Holder == null) return TankardRefusal.NotHeld;
            if (t.Owner != t.Holder) return TankardRefusal.NotYours;
            if (t.Sipping) return TankardRefusal.Busy;
            t.Status = TankardStatus.Stowed;
            return TankardRefusal.None;
        }

        /// <summary>Pours up to the brim. A tankard holding another drink is refused rather than mixed.</summary>
        public TankardRefusal Fill(string id, Drink drink, int ml)
        {
            if (!_all.TryGetValue(id, out Tankard t)) return TankardRefusal.Unknown;
            if (t.Sipping) return TankardRefusal.Busy;
            if (t.VolumeMl > 0 && t.Content != drink) return TankardRefusal.Mixed;
            if (t.VolumeMl >= t.CapacityMl) return TankardRefusal.Full;
            t.VolumeMl = Math.Min(t.CapacityMl, t.VolumeMl + Math.Max(0, ml));
            t.Content = drink;
            return TankardRefusal.None;
        }

        public TankardRefusal BeginSip(string id, out SipToken sip)
        {
            sip = default;
            if (!_all.TryGetValue(id, out Tankard t)) return TankardRefusal.Unknown;
            if (t.Sipping) return TankardRefusal.Busy;
            if (t.VolumeMl <= 0) return TankardRefusal.Empty;
            t._sip = ++t._sipCounter;
            t._sipAmount = Math.Min(SipMl, t.VolumeMl);
            sip = new SipToken(id, t._sip);
            return TankardRefusal.None;
        }

        /// <summary>The swallow: debits the reserved sip and raises its effect, once. Returns the millilitres drunk.</summary>
        public int Swallow(SipToken sip)
        {
            if (sip.Tankard == null || !_all.TryGetValue(sip.Tankard, out Tankard t) || t._sip != sip.Number || sip.Number == 0) return 0;
            int ml = t._sipAmount;
            t.VolumeMl -= ml;
            if (t.VolumeMl <= 0)
            {
                t.VolumeMl = 0;
                t.Content = Drink.None;
            }
            t._sip = 0;
            t._sipAmount = 0;
            Swallowed?.Invoke(t, ml);
            return ml;
        }

        /// <summary>Interrupted before the swallow: nothing is drunk. After it: nothing to give back.</summary>
        public void Cancel(SipToken sip)
        {
            if (sip.Tankard == null || !_all.TryGetValue(sip.Tankard, out Tankard t) || t._sip != sip.Number) return;
            t._sip = 0;
            t._sipAmount = 0;
        }

        // A sip in progress is never saved: the volume written is the one before it, the reservation is dropped.
        public void WriteTo(SaveData data) =>
            data.Tankards = _all.Values.Select(t => new SavedEntry
                {
                    Key = t.Id,
                    Value = string.Join("|", t.Owner ?? "", t.Holder ?? "", t.Place ?? "", ((int)t.Status).ToString(CultureInfo.InvariantCulture),
                        t.VolumeMl.ToString(CultureInfo.InvariantCulture), ((int)t.Content).ToString(CultureInfo.InvariantCulture))
                })
                .Concat(_pending.Select(p => new SavedEntry { Key = p.Key, Value = p.Value }))
                .OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (SavedEntry entry in data.Tankards ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(entry?.Key) || entry.Value == null) continue;
                if (_all.TryGetValue(entry.Key, out Tankard t)) Apply(t, entry.Value);
                else _pending[entry.Key] = entry.Value;
            }
        }

        private static void Apply(Tankard t, string value)
        {
            string[] p = value.Split('|');
            if (p.Length != 6) return;
            t.Owner = p[0].Length > 0 ? p[0] : t.Owner;
            t.Holder = p[1].Length > 0 ? p[1] : null;
            t.Place = p[2].Length > 0 ? p[2] : null;
            if (int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int status) && Enum.IsDefined(typeof(TankardStatus), status)) t.Status = (TankardStatus)status;
            if (int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ml)) t.VolumeMl = Math.Max(0, Math.Min(t.CapacityMl, ml));
            if (int.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int drink) && Enum.IsDefined(typeof(Drink), drink)) t.Content = (Drink)drink;
            if (t.VolumeMl == 0) t.Content = Drink.None;
            t._sip = 0;
            t._sipAmount = 0;
        }
    }
}
