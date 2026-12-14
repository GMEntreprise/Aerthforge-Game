using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.World
{
    public enum PlaceKind { Region, Settlement, Landmark, Building, Fishing, Viewpoint }

    /// <summary>A point on the ground, in metres, or a position on the map in 0..1.</summary>
    public readonly struct MapPoint : IEquatable<MapPoint>
    {
        public readonly float X, Z;

        public MapPoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(MapPoint other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is MapPoint other && Equals(other);
        public override int GetHashCode() => (X, Z).GetHashCode();
        public override string ToString() => $"({X}, {Z})";
    }

    /// <summary>A named place. The identifier never changes; only its text does, through its localisation key.</summary>
    public sealed class PlaceDefinition
    {
        public PlaceDefinition(string id, string region, float x, float z, float radius, PlaceKind kind, bool hidden = false)
        {
            if (string.IsNullOrWhiteSpace(id) || !(radius > 0f)) throw new ArgumentException("A place needs an identifier and a size.");
            Id = id;
            Region = region;
            Centre = new MapPoint(x, z);
            Radius = radius;
            Kind = kind;
            Hidden = hidden;
        }

        public string Id { get; }
        public string Region { get; }
        public MapPoint Centre { get; }
        public float Radius { get; }
        public PlaceKind Kind { get; }
        /// <summary>Not shown on the map until found.</summary>
        public bool Hidden { get; }
        public string NameKey => Id + ".name";

        public bool Contains(float x, float z)
        {
            float dx = x - Centre.X, dz = z - Centre.Z;
            return dx * dx + dz * dz <= Radius * Radius;
        }
    }

    /// <summary>Every place of the world, which ones are known, where the player is, and the player's waypoint.</summary>
    public sealed class PlaceRegistry
    {
        private readonly Dictionary<string, PlaceDefinition> _places = new Dictionary<string, PlaceDefinition>(StringComparer.Ordinal);
        private readonly HashSet<string> _discovered = new HashSet<string>(StringComparer.Ordinal);

        public event Action<PlaceDefinition> Discovered;
        public event Action WaypointChanged;

        public IEnumerable<PlaceDefinition> All => _places.Values;
        public IEnumerable<PlaceDefinition> Visible => _places.Values.Where(p => !p.Hidden || _discovered.Contains(p.Id));
        public string Current { get; private set; }

        private MapPoint? _waypoint;

        public MapPoint? Waypoint
        {
            get => _waypoint;
            set
            {
                _waypoint = value;
                WaypointChanged?.Invoke();
            }
        }

        public void Add(PlaceDefinition place)
        {
            if (!_places.ContainsKey(place.Id)) _places[place.Id] = place;
        }

        public PlaceDefinition this[string id] => _places.TryGetValue(id, out PlaceDefinition place) ? place : null;
        public bool IsDiscovered(string id) => _discovered.Contains(id);

        /// <summary>The player stands here: returns the place discovered by this step, or null.</summary>
        public string Enter(float x, float z)
        {
            PlaceDefinition inside = null;
            foreach (PlaceDefinition place in _places.Values)
                if (place.Contains(x, z) && (inside == null || place.Radius < inside.Radius)) inside = place;
            Current = inside?.Id;
            if (inside == null || !_discovered.Add(inside.Id)) return null;
            Discovered?.Invoke(inside);
            return inside.Id;
        }

        public void WriteTo(SaveData data)
        {
            data.Discovered = _discovered.OrderBy(d => d, StringComparer.Ordinal).ToArray();
            data.HasWaypoint = _waypoint.HasValue;
            data.WaypointX = _waypoint?.X ?? 0f;
            data.WaypointZ = _waypoint?.Z ?? 0f;
        }

        public void ReadFrom(SaveData data)
        {
            _discovered.Clear();
            foreach (string id in data.Discovered ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(id)) _discovered.Add(id);
            _waypoint = data.HasWaypoint && !float.IsNaN(data.WaypointX) && !float.IsNaN(data.WaypointZ) ? new MapPoint(data.WaypointX, data.WaypointZ) : (MapPoint?)null;
            WaypointChanged?.Invoke();
        }
    }

    /// <summary>The one conversion between the ground and the map, shared by the minimap and the full map.</summary>
    public sealed class MapProjection
    {
        public MapProjection(float minX, float minZ, float size)
        {
            if (!(size > 0f)) throw new ArgumentException("A map needs a size.", nameof(size));
            MinX = minX;
            MinZ = minZ;
            Size = size;
        }

        public float MinX { get; }
        public float MinZ { get; }
        public float Size { get; }

        /// <summary>0..1 across the map, x to the east, z to the north.</summary>
        public MapPoint ToMap(float x, float z) => new MapPoint((x - MinX) / Size, (z - MinZ) / Size);

        public MapPoint ToWorld(MapPoint map) => new MapPoint(MinX + map.X * Size, MinZ + map.Z * Size);

        /// <summary>
        /// Where a target appears on a round minimap centred on the player, in -1..1 (1 is the rim). When the map turns
        /// with the player, the player's heading points up. Targets beyond the radius are pinned to the rim.
        /// </summary>
        public MapPoint Relative(float playerX, float playerZ, float targetX, float targetZ, float headingDegrees, bool rotate, float radiusMetres, out bool clipped)
        {
            float dx = targetX - playerX, dz = targetZ - playerZ;
            if (rotate)
            {
                double h = headingDegrees * Math.PI / 180.0;
                float sin = (float)Math.Sin(h), cos = (float)Math.Cos(h);
                float right = dx * cos - dz * sin, forward = dx * sin + dz * cos;
                dx = right;
                dz = forward;
            }
            float x = dx / radiusMetres, z = dz / radiusMetres;
            float length = (float)Math.Sqrt(x * x + z * z);
            clipped = length > 1f;
            if (clipped)
            {
                x /= length;
                z /= length;
            }
            return new MapPoint(x, z);
        }
    }
}
