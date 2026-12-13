using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Domain.World
{
    public enum WorldFact { Collected, ChestOpened, DoorOpen, Explored }

    /// <summary>Persistent facts about the valley, keyed by stable identifiers.</summary>
    public sealed class WorldState
    {
        private readonly HashSet<string>[] _facts = Enumerable.Range(0, Enum.GetValues(typeof(WorldFact)).Length).Select(_ => new HashSet<string>(StringComparer.Ordinal)).ToArray();

        public event Action<WorldFact, string> Changed;

        public bool Has(WorldFact fact, string id) => _facts[(int)fact].Contains(id);
        public string[] All(WorldFact fact) => _facts[(int)fact].OrderBy(id => id, StringComparer.Ordinal).ToArray();

        public bool Set(WorldFact fact, string id, bool value = true)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A world fact needs an identifier.", nameof(id));
            bool changed = value ? _facts[(int)fact].Add(id) : _facts[(int)fact].Remove(id);
            if (changed) Changed?.Invoke(fact, id);
            return changed;
        }

        internal void Restore(WorldFact fact, IEnumerable<string> ids)
        {
            _facts[(int)fact].Clear();
            foreach (string id in ids ?? Enumerable.Empty<string>())
                if (!string.IsNullOrWhiteSpace(id)) _facts[(int)fact].Add(id);
        }
    }
}
