using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.World
{
    /// <summary>Movable furniture is dragged and set down; portable objects are carried in the hands.</summary>
    public enum ObjectKind { Portable, Movable }

    public enum TakeResult { Taken, Unknown, AlreadyCarried, HandsFull, Occupied }

    /// <summary>A confirmed place in the world: position and heading in degrees.</summary>
    public readonly struct Pose : IEquatable<Pose>
    {
        public readonly float X, Y, Z, Yaw;

        public Pose(float x, float y, float z, float yaw)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
        }

        public bool Equals(Pose other) => X == other.X && Y == other.Y && Z == other.Z && Yaw == other.Yaw;
        public override bool Equals(object obj) => obj is Pose other && Equals(other);
        public override int GetHashCode() => (X, Y, Z, Yaw).GetHashCode();
        public override string ToString() => $"({X}, {Y}, {Z}) {Yaw}°";
    }

    public sealed class ObjectState
    {
        internal ObjectState(string id, ObjectKind kind, Pose pose)
        {
            Id = id;
            Kind = kind;
            Pose = pose;
        }

        public string Id { get; }
        public ObjectKind Kind { get; }
        /// <summary>Last confirmed place. While carried, the object returns here on cancel or reload.</summary>
        public Pose Pose { get; internal set; }
        /// <summary>The table or shelf it stands on, if any.</summary>
        public string Surface { get; internal set; }
        public string Holder { get; internal set; }
        public bool Moved { get; internal set; }
    }

    /// <summary>
    /// The single authority on where every portable or movable object is and who holds it.
    /// The scene only shows this state; it never decides it.
    /// </summary>
    public sealed class WorldObjects
    {
        private readonly Dictionary<string, ObjectState> _objects = new Dictionary<string, ObjectState>(StringComparer.Ordinal);
        // Read from a save before the scene declared its objects: applied on registration, kept on the next save.
        private readonly Dictionary<string, SavedObject> _pending = new Dictionary<string, SavedObject>(StringComparer.Ordinal);

        public event Action<ObjectState> Changed;

        public ObjectState this[string id] => _objects[id];
        public bool Contains(string id) => _objects.ContainsKey(id);
        public IEnumerable<ObjectState> All => _objects.Values;

        /// <summary>Declares an object of the scene at its authored place. Registering twice keeps the first.</summary>
        public void Register(string id, ObjectKind kind, Pose authored)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An object needs a stable identifier.", nameof(id));
            if (_objects.ContainsKey(id)) return;
            var state = new ObjectState(id, kind, authored);
            _objects[id] = state;
            if (_pending.TryGetValue(id, out SavedObject saved))
            {
                _pending.Remove(id);
                Apply(state, saved);
            }
        }

        public string CarriedBy(string actor) => _objects.Values.FirstOrDefault(o => o.Holder == actor)?.Id;

        public TakeResult TryTake(string id, string actor, Reservations places = null)
        {
            if (!_objects.TryGetValue(id, out ObjectState state)) return TakeResult.Unknown;
            if (state.Holder != null) return TakeResult.AlreadyCarried;
            if (CarriedBy(actor) != null) return TakeResult.HandsFull;
            if (places != null && !places.IsFree(id)) return TakeResult.Occupied;
            state.Holder = actor;
            Changed?.Invoke(state);
            return TakeResult.Taken;
        }

        /// <summary>Sets down what the actor holds. An invalid destination keeps it in hand.</summary>
        public bool TryPlace(string actor, Pose pose, bool placementIsValid, string surface = null)
        {
            string id = CarriedBy(actor);
            if (id == null || !placementIsValid) return false;
            ObjectState state = _objects[id];
            state.Holder = null;
            state.Pose = pose;
            state.Surface = surface;
            state.Moved = true;
            Changed?.Invoke(state);
            return true;
        }

        /// <summary>Gives the object back to its last confirmed place.</summary>
        public void Cancel(string actor)
        {
            string id = CarriedBy(actor);
            if (id == null) return;
            _objects[id].Holder = null;
            Changed?.Invoke(_objects[id]);
        }

        /// <summary>Only confirmed places are written: something carried is saved where it last stood.</summary>
        public void WriteTo(SaveData data) =>
            data.Objects = _objects.Values.Where(o => o.Moved)
                .Select(o => new SavedObject { Id = o.Id, X = o.Pose.X, Y = o.Pose.Y, Z = o.Pose.Z, Yaw = o.Pose.Yaw, Surface = o.Surface })
                .Concat(_pending.Values).OrderBy(o => o.Id, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (ObjectState state in _objects.Values) state.Holder = null;
            foreach (SavedObject saved in data.Objects ?? Array.Empty<SavedObject>())
            {
                if (string.IsNullOrWhiteSpace(saved?.Id) || !IsFinite(saved.X) || !IsFinite(saved.Y) || !IsFinite(saved.Z) || !IsFinite(saved.Yaw)) continue;
                if (_objects.TryGetValue(saved.Id, out ObjectState state)) Apply(state, saved);
                else _pending[saved.Id] = saved;
            }
            foreach (ObjectState state in _objects.Values) Changed?.Invoke(state);
        }

        private static void Apply(ObjectState state, SavedObject saved)
        {
            state.Pose = new Pose(saved.X, saved.Y, saved.Z, saved.Yaw);
            state.Surface = string.IsNullOrWhiteSpace(saved.Surface) ? null : saved.Surface;
            state.Moved = true;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
