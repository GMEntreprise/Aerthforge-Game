using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Life
{
    /// <summary>
    /// People who share a home (phase 1.7E): one identity each, one door, beds of their own. In the evening they meet
    /// for the meal: it starts when everyone is home, or after a bounded wait if someone is late; at night each sleeps
    /// in their own bed, held as a reservation like any seat.
    /// </summary>
    public sealed class Household
    {
        public const float LongestWait = 300f;

        private readonly HashSet<string> _members;
        private readonly string[] _beds;
        private readonly Reservations _places;
        private readonly Dictionary<string, float> _home = new Dictionary<string, float>(StringComparer.Ordinal);

        public Household(string id, string door, IEnumerable<string> members, IEnumerable<string> beds, Reservations places)
        {
            Id = id;
            Door = door;
            _members = new HashSet<string>(members, StringComparer.Ordinal);
            _beds = beds.ToArray();
            _places = places;
        }

        public string Id { get; }
        public string Door { get; }
        public IEnumerable<string> Members => _members;
        public bool IsHome(string member) => _home.ContainsKey(member);

        public void Arrive(string member, float now)
        {
            if (_members.Contains(member) && !_home.ContainsKey(member)) _home[member] = now;
        }

        public void Leave(string member) => _home.Remove(member);

        /// <summary>Everyone at the table, or the first one home has waited long enough.</summary>
        public bool DinnerStarted(float now) =>
            _home.Count > 0 && (_home.Count == _members.Count || now - _home.Values.Min() >= LongestWait);

        /// <summary>The bed this member sleeps in: the one already held, else a free one of the house; null for a stranger.</summary>
        public string GoToBed(string member)
        {
            if (!_members.Contains(member)) return null;
            string held = _beds.FirstOrDefault(b => _places.OwnerOf(b) == member);
            if (held != null) return held;
            foreach (string bed in _beds)
                if (_places.TryReserve(bed, member)) return bed;
            return null;
        }

        public void WakeUp(string member)
        {
            foreach (string bed in _beds) _places.Release(bed, member);
        }
    }
}
