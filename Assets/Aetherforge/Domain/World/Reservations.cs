using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.World
{
    /// <summary>
    /// Who holds which place: a seat, a drinking spot, a door passage. One actor holds at most one place,
    /// and a place has at most one actor. Keys are stable identifiers, never Unity instance ids.
    /// </summary>
    public sealed class Reservations
    {
        private readonly Dictionary<string, string> _owners = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _held = new Dictionary<string, string>(StringComparer.Ordinal);

        public event Action<string> Changed;

        public bool IsFree(string place) => !_owners.ContainsKey(place);
        public string OwnerOf(string place) => _owners.TryGetValue(place, out string owner) ? owner : null;
        public string HeldBy(string actor) => _held.TryGetValue(actor, out string place) ? place : null;

        public bool TryReserve(string place, string actor)
        {
            if (string.IsNullOrWhiteSpace(place) || string.IsNullOrWhiteSpace(actor)) return false;
            if (_owners.TryGetValue(place, out string owner)) return owner == actor;
            if (_held.ContainsKey(actor)) return false;
            _owners[place] = actor;
            _held[actor] = place;
            Changed?.Invoke(place);
            return true;
        }

        public bool Release(string place, string actor)
        {
            if (place == null || !_owners.TryGetValue(place, out string owner) || owner != actor) return false;
            _owners.Remove(place);
            _held.Remove(actor);
            Changed?.Invoke(place);
            return true;
        }

        public void ReleaseAll(string actor)
        {
            string place = HeldBy(actor);
            if (place != null) Release(place, actor);
        }
    }
}
