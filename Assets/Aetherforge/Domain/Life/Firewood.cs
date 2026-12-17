using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Life
{
    public enum BranchSize { Small, Long }

    public enum TakeWood { Taken, Unknown, Gone, Reserved, Full }

    /// <summary>Wood held by places that use it: the inn's kitchen, a hearth. Credited once per delivery.</summary>
    public sealed class KitchenStock
    {
        private readonly Dictionary<string, int> _wood = new Dictionary<string, int>(StringComparer.Ordinal);

        public int Firewood(string place) => _wood.TryGetValue(place, out int n) ? n : 0;

        internal void Add(string place, int branches) => _wood[place] = Firewood(place) + branches;

        /// <summary>A hearth burns one branch; false when the stock is empty.</summary>
        public bool Burn(string place)
        {
            if (Firewood(place) <= 0) return false;
            _wood[place]--;
            return true;
        }
    }

    /// <summary>
    /// Branches that can be gathered (phase 1.4C), apart from the decorative twigs of the ground. Each has a stable
    /// identity, is held by one actor at a time, leaves the ground only once the bag accepts it, can be tied into a
    /// bundle with others, gets wet in the rain unless sheltered, and falls again at its place after a delay in days.
    /// A delivered bundle is credited once: never both in the bag and in the kitchen.
    /// </summary>
    public sealed class Firewood
    {
        public const int RegrowDays = 2;
        /// <summary>Rain this long soaks a branch in the open; dry weather this long dries it.</summary>
        public const float SoakSeconds = 60f, DryingSeconds = 600f;

        private sealed class Branch
        {
            public string Id;
            public BranchSize Size;
            public bool Sheltered;
            public string Holder;
            public string Bundle;
            public bool Delivered;
            public int TakenOnDay = -1;
            public float Wetness;
        }

        private readonly Reservations _places;
        private readonly int _capacity;
        private readonly Dictionary<string, Branch> _branches = new Dictionary<string, Branch>(StringComparer.Ordinal);
        private readonly HashSet<string> _deliveredBundles = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, SavedEntry> _pending = new Dictionary<string, SavedEntry>(StringComparer.Ordinal);
        private int _bundles;
        private int _day = 1;

        public Firewood(Reservations places, int capacity)
        {
            _places = places ?? throw new ArgumentNullException(nameof(places));
            _capacity = capacity;
        }

        public event Action<string> Changed;

        /// <summary>Declares a branch of the scene. Registering twice keeps the first; a saved state is applied.</summary>
        public void Register(string id, BranchSize size, bool sheltered = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A branch needs a stable identifier.", nameof(id));
            if (_branches.ContainsKey(id)) return;
            var branch = new Branch { Id = id, Size = size, Sheltered = sheltered };
            _branches[id] = branch;
            if (_pending.TryGetValue(id, out SavedEntry saved))
            {
                _pending.Remove(id);
                Apply(branch, saved.Value);
            }
        }

        public IEnumerable<string> All => _branches.Keys;
        public bool IsOnGround(string id) => _branches.TryGetValue(id, out Branch b) && b.Holder == null && !b.Delivered && b.TakenOnDay < 0;
        public bool IsWet(string id) => _branches.TryGetValue(id, out Branch b) && b.Wetness >= 1f;

        /// <summary>Weight of what the actor carries, a long branch counting twice.</summary>
        public int HeldBy(string actor) => _branches.Values.Where(b => b.Holder == actor && !b.Delivered).Sum(b => b.Size == BranchSize.Long ? 2 : 1);

        public bool Reserve(string id, string actor) => IsOnGround(id) && _places.TryReserve(id, actor);

        /// <summary>The hand closes on the branch: it moves to the bag only if the bag accepts it.</summary>
        public TakeWood Take(string id, string actor)
        {
            if (!_branches.TryGetValue(id, out Branch branch)) return TakeWood.Unknown;
            if (!IsOnGround(id)) return TakeWood.Gone;
            string owner = _places.OwnerOf(id);
            if (owner != null && owner != actor) return TakeWood.Reserved;
            if (HeldBy(actor) + (branch.Size == BranchSize.Long ? 2 : 1) > _capacity) return TakeWood.Full;
            branch.Holder = actor;
            branch.TakenOnDay = _day;
            _places.Release(id, actor);
            Changed?.Invoke(id);
            return TakeWood.Taken;
        }

        /// <summary>Ties every loose branch the actor holds into one bundle; null when there is nothing to tie.</summary>
        public string Bundle(string actor)
        {
            Branch[] loose = _branches.Values.Where(b => b.Holder == actor && !b.Delivered && b.Bundle == null).ToArray();
            if (loose.Length == 0) return _branches.Values.FirstOrDefault(b => b.Holder == actor && !b.Delivered)?.Bundle;
            string id = actor + ".bundle." + (++_bundles) + "." + _day;
            foreach (Branch b in loose) b.Bundle = id;
            return id;
        }

        public string[] BranchesIn(string bundle) =>
            _branches.Values.Where(b => b.Bundle == bundle && !b.Delivered).Select(b => b.Id).OrderBy(i => i, StringComparer.Ordinal).ToArray();

        public void Split(string bundle)
        {
            foreach (Branch b in _branches.Values.Where(b => b.Bundle == bundle && !b.Delivered)) b.Bundle = null;
        }

        /// <summary>Hands a bundle over to a place's stock. Returns the branches credited: zero for a bundle already delivered.</summary>
        public int Deliver(string actor, string bundle, KitchenStock stock, string place)
        {
            if (bundle == null || _deliveredBundles.Contains(bundle)) return 0;
            Branch[] inBundle = _branches.Values.Where(b => b.Bundle == bundle && b.Holder == actor && !b.Delivered).ToArray();
            if (inBundle.Length == 0) return 0;
            foreach (Branch b in inBundle)
            {
                b.Delivered = true;
                b.Holder = null;
            }
            _deliveredBundles.Add(bundle);
            stock.Add(place, inBundle.Length);
            foreach (Branch b in inBundle) Changed?.Invoke(b.Id);
            return inBundle.Length;
        }

        /// <summary>Rain soaks branches in the open; dry weather dries them slowly. Sheltered ones stay dry.</summary>
        public void Weather(bool raining, float seconds)
        {
            foreach (Branch b in _branches.Values)
            {
                if (b.Sheltered) continue;
                b.Wetness = raining ? Math.Min(1f, b.Wetness + seconds / SoakSeconds) : Math.Max(0f, b.Wetness - seconds / DryingSeconds);
            }
        }

        /// <summary>A branch used up or delivered falls again at its place after <see cref="RegrowDays"/> days.</summary>
        public void Regrow(int day)
        {
            _day = day;
            foreach (Branch b in _branches.Values)
            {
                if (b.Holder != null || b.TakenOnDay < 0 || day - b.TakenOnDay < RegrowDays) continue;
                b.TakenOnDay = -1;
                b.Delivered = false;
                b.Bundle = null;
                b.Wetness = 0f;
                Changed?.Invoke(b.Id);
            }
        }

        // ------------------------------------------------------------ saving

        public void WriteTo(SaveData data, int day)
        {
            _day = day;
            data.Firewood = _branches.Values.Where(b => b.TakenOnDay >= 0 || b.Wetness > 0f)
                .Select(b => new SavedEntry { Key = b.Id, Value = string.Join("|", b.Holder ?? "", b.Bundle ?? "", b.Delivered ? "1" : "0", b.TakenOnDay, b.Wetness.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)) })
                .Concat(_pending.Values).OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
            data.DeliveredBundles = _deliveredBundles.OrderBy(b => b, StringComparer.Ordinal).ToArray();
        }

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            _deliveredBundles.Clear();
            foreach (string b in data.DeliveredBundles ?? Array.Empty<string>()) _deliveredBundles.Add(b);
            _bundles = _deliveredBundles.Count + (data.Firewood?.Length ?? 0);
            foreach (SavedEntry entry in data.Firewood ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(entry?.Key) || entry.Value == null) continue;
                if (_branches.TryGetValue(entry.Key, out Branch branch)) Apply(branch, entry.Value);
                else _pending[entry.Key] = entry;
            }
        }

        private static void Apply(Branch b, string value)
        {
            string[] parts = value.Split('|');
            if (parts.Length != 5) return;
            b.Holder = parts[0].Length == 0 ? null : parts[0];
            b.Bundle = parts[1].Length == 0 ? null : parts[1];
            b.Delivered = parts[2] == "1";
            b.TakenOnDay = int.TryParse(parts[3], out int d) ? d : -1;
            b.Wetness = float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float w) ? Math.Max(0f, Math.Min(1f, w)) : 0f;
        }
    }
}
