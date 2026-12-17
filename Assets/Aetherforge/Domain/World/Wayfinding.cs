using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Aetherforge.Domain.World
{
    public enum Turn { None, Left, Right, Back }

    public enum Compass { North, NorthEast, East, SouthEast, South, SouthWest, West, NorthWest }

    /// <summary>One instruction: turn at a landmark, then follow a street to the next landmark where something changes.</summary>
    public sealed class WayStep
    {
        public WayStep(Turn turn, string at, string street, string to)
        {
            Turn = turn;
            At = at;
            Street = street;
            To = to;
        }

        public Turn Turn { get; }
        public string At { get; }
        public string Street { get; }
        public string To { get; }

        public override string ToString() =>
            (Turn == Turn.None ? "" : Turn.ToString().ToLowerInvariant() + " at " + At + ", ") + "follow " + Street + " to " + To;
    }

    public sealed class WaySteps
    {
        internal WaySteps(List<WayStep> steps, float metres, Compass compass)
        {
            Steps = steps;
            Metres = metres;
            Compass = compass;
        }

        public static readonly WaySteps None = new WaySteps(new List<WayStep>(), 0f, Compass.North);
        public IReadOnlyList<WayStep> Steps { get; }
        public float Metres { get; }
        public Compass Compass { get; }
        public bool Found => Steps.Count > 0;
    }

    /// <summary>
    /// The town as residents know it (3.1F): landmarks joined by named streets. Directions are generated from the
    /// landmarks actually passed: consecutive stretches of the same street are merged, and a turn is named only where
    /// the street changes. A street can be avoided to give the second way.
    /// </summary>
    public sealed class Wayfinder
    {
        private readonly Dictionary<string, (float x, float z)> _landmarks = new Dictionary<string, (float, float)>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<(string to, string street)>> _streets = new Dictionary<string, List<(string, string)>>(StringComparer.Ordinal);

        public IEnumerable<string> Landmarks => _landmarks.Keys;
        public (float x, float z) this[string id] => _landmarks[id];

        public void Landmark(string id, float x, float z)
        {
            _landmarks[id] = (x, z);
            if (!_streets.ContainsKey(id)) _streets[id] = new List<(string, string)>();
        }

        public void Street(string a, string b, string street)
        {
            _streets[a].Add((b, street));
            _streets[b].Add((a, street));
        }

        /// <summary>The landmark nearest to a point: where a resident standing there would start the explanation.</summary>
        public string Nearest(float x, float z) =>
            _landmarks.OrderBy(l => (l.Value.x - x) * (l.Value.x - x) + (l.Value.z - z) * (l.Value.z - z)).Select(l => l.Key).FirstOrDefault();

        public float Distance(string a, string b)
        {
            (float ax, float az) = _landmarks[a];
            (float bx, float bz) = _landmarks[b];
            return (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        }

        /// <summary>Shortest way by the streets, as landmarks with the street taken to reach each one.</summary>
        public List<(string landmark, string street)> Path(string from, string to, IEnumerable<string> avoid = null)
        {
            var blocked = new HashSet<string>(avoid ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            var best = new Dictionary<string, float>(StringComparer.Ordinal) { [from] = 0f };
            var previous = new Dictionary<string, (string node, string street)>(StringComparer.Ordinal);
            var open = new HashSet<string>(StringComparer.Ordinal) { from };
            while (open.Count > 0)
            {
                string node = open.OrderBy(n => best[n]).ThenBy(n => n, StringComparer.Ordinal).First();
                open.Remove(node);
                if (node == to) break;
                foreach ((string next, string street) in _streets[node])
                {
                    if (blocked.Contains(next) && next != to) continue;
                    float cost = best[node] + Distance(node, next);
                    if (best.TryGetValue(next, out float known) && known <= cost) continue;
                    best[next] = cost;
                    previous[next] = (node, street);
                    open.Add(next);
                }
            }
            if (!best.ContainsKey(to)) return null;
            var path = new List<(string, string)>();
            for (string n = to; n != from; n = previous[n].node) path.Add((n, previous[n].street));
            path.Add((from, null));
            path.Reverse();
            return path;
        }

        public WaySteps Directions(string from, string to, IEnumerable<string> avoid = null)
        {
            List<(string landmark, string street)> path = Path(from, to, avoid);
            if (path == null || path.Count < 2) return WaySteps.None;
            var steps = new List<WayStep>();
            float metres = 0f;
            int start = 0;
            for (int i = 1; i < path.Count; i++)
            {
                metres += Distance(path[i - 1].landmark, path[i].landmark);
                bool last = i == path.Count - 1;
                if (!last && path[i + 1].street == path[i].street) continue;
                Turn turn = start == 0 ? Turn.None : TurnAt(path[start - 1].landmark, path[start].landmark, path[start + 1].landmark);
                steps.Add(new WayStep(turn, path[start].landmark, path[i].street, path[i].landmark));
                start = i;
            }
            return new WaySteps(steps, metres, CompassTo(from, to));
        }

        /// <summary>A resident's tip towards a place the player does not know yet: the first steps and a direction.</summary>
        public WaySteps Hint(string from, string to, int steps)
        {
            WaySteps full = Directions(from, to);
            if (!full.Found) return full;
            return new WaySteps(full.Steps.Take(steps).ToList(), 0f, full.Compass);
        }

        private Turn TurnAt(string a, string b, string c)
        {
            (float ax, float az) = _landmarks[a];
            (float bx, float bz) = _landmarks[b];
            (float cx, float cz) = _landmarks[c];
            float ux = bx - ax, uz = bz - az, vx = cx - bx, vz = cz - bz;
            float cross = ux * vz - uz * vx, dot = ux * vx + uz * vz;
            double angle = Math.Atan2(cross, dot) * 180.0 / Math.PI;
            if (Math.Abs(angle) < 25.0) return Turn.None;
            if (Math.Abs(angle) > 150.0) return Turn.Back;
            // +Z is north and +X east: a positive cross product turns anticlockwise, to the left.
            return angle > 0 ? Turn.Left : Turn.Right;
        }

        public Compass CompassTo(string from, string to)
        {
            (float ax, float az) = _landmarks[from];
            (float bx, float bz) = _landmarks[to];
            double bearing = (Math.Atan2(bx - ax, bz - az) * 180.0 / Math.PI + 360.0) % 360.0;
            return (Compass)((int)Math.Round(bearing / 45.0) % 8);
        }
    }

    public enum DirectoryKind { Shop, Home, Service, Place }

    public sealed class DirectoryEntry
    {
        public DirectoryEntry(string id, DirectoryKind kind, string nameKey, string building, int floor, string landmark)
        {
            Id = id;
            Kind = kind;
            NameKey = nameKey;
            Building = building;
            Floor = floor;
            Landmark = landmark;
        }

        public string Id { get; }
        public DirectoryKind Kind { get; }
        public string NameKey { get; }
        public string Building { get; }
        /// <summary>0 for the ground floor: a shop below and the keeper's flat above are two entries of one building.</summary>
        public int Floor { get; }
        public string Landmark { get; }
    }

    /// <summary>Who and what is where in town, searchable by trade in plain words ("forgeron").</summary>
    public sealed class TownDirectory
    {
        private readonly Dictionary<string, DirectoryEntry> _entries = new Dictionary<string, DirectoryEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> _keywords = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        public IEnumerable<DirectoryEntry> All => _entries.Values;
        public DirectoryEntry this[string id] => _entries.TryGetValue(id, out DirectoryEntry e) ? e : null;

        public void Add(DirectoryEntry entry) => _entries[entry.Id] = entry;

        public void Keywords(string nameKey, params string[] words)
        {
            if (!_keywords.TryGetValue(nameKey, out HashSet<string> set)) _keywords[nameKey] = set = new HashSet<string>(StringComparer.Ordinal);
            foreach (string w in words) set.Add(Fold(w));
        }

        public IEnumerable<DirectoryEntry> Search(string term)
        {
            string t = Fold(term);
            return _entries.Values.Where(e => _keywords.TryGetValue(e.NameKey, out HashSet<string> set) && set.Contains(t)).OrderBy(e => e.Floor).ThenBy(e => e.Id, StringComparer.Ordinal);
        }

        public IEnumerable<DirectoryEntry> InBuilding(string building) => _entries.Values.Where(e => e.Building == building).OrderBy(e => e.Floor);

        /// <summary>Lower case without accents: "Forgéron" and "forgeron" are the same search.</summary>
        public static string Fold(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").Trim().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }
}
