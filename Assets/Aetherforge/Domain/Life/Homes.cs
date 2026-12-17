using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    /// <summary>What the house knows of one of its residents when someone knocks.</summary>
    public struct Occupant
    {
        public string Id;
        public bool AtHome, Asleep, Busy, CanReachDoor, Hears;
    }

    public enum KnockReplyKind { Coming, InAMoment, AlreadyComing, Nobody }

    public readonly struct KnockReply
    {
        public KnockReply(KnockReplyKind kind, string responder, string lineKey)
        {
            Kind = kind;
            Responder = responder;
            LineKey = lineKey;
        }

        public KnockReplyKind Kind { get; }
        public string Responder { get; }
        /// <summary>What the responder says through the door; null when nobody heard.</summary>
        public string LineKey { get; }
    }

    public enum DoorCallEnd { None, Opened, TimedOut, VisitorLeft }

    /// <summary>
    /// Knocking (phase 1.4C): a knock is a request, one per door. One resident who is home, awake, heard it and can
    /// reach the door answers, a free one before a busy one; ten knocks still send only that one. The wait is bounded,
    /// and leaving ends it. Nobody appears behind the door: the responder walks there.
    /// </summary>
    public sealed class DoorCalls
    {
        public const float LongestWait = 25f;

        private sealed class Call
        {
            public string Door, Visitor, Responder;
            public float Deadline;
        }

        private readonly Dictionary<string, Call> _calls = new Dictionary<string, Call>(StringComparer.Ordinal);

        public IEnumerable<string> Active => _calls.Keys;
        public DoorCallEnd LastEnd { get; private set; }
        public string ResponderFor(string door) => _calls.TryGetValue(door, out Call call) ? call.Responder : null;

        public KnockReply Knock(string door, string visitor, float now, IEnumerable<Occupant> residents)
        {
            if (_calls.TryGetValue(door, out Call active)) return new KnockReply(KnockReplyKind.AlreadyComing, active.Responder, null);
            Occupant[] able = residents.Where(r => r.AtHome && !r.Asleep && r.Hears && r.CanReachDoor).ToArray();
            if (able.Length == 0) return new KnockReply(KnockReplyKind.Nobody, null, null);
            Occupant chosen = able.FirstOrDefault(r => !r.Busy);
            bool free = chosen.Id != null;
            if (!free) chosen = able[0];
            _calls[door] = new Call { Door = door, Visitor = visitor, Responder = chosen.Id, Deadline = now + LongestWait };
            return free
                ? new KnockReply(KnockReplyKind.Coming, chosen.Id, "npc.knock.answer")
                : new KnockReply(KnockReplyKind.InAMoment, chosen.Id, "npc.knock.moment");
        }

        /// <summary>The responder reached the door from inside. True when it was theirs to open.</summary>
        public bool Arrived(string door, string resident)
        {
            if (!_calls.TryGetValue(door, out Call call) || call.Responder != resident) return false;
            End(door, DoorCallEnd.Opened);
            return true;
        }

        public void Update(float now, Func<string, bool> visitorStillThere)
        {
            foreach (Call call in _calls.Values.ToArray())
            {
                if (!visitorStillThere(call.Door)) End(call.Door, DoorCallEnd.VisitorLeft);
                else if (now > call.Deadline) End(call.Door, DoorCallEnd.TimedOut);
            }
        }

        private void End(string door, DoorCallEnd how)
        {
            _calls.Remove(door);
            LastEnd = how;
        }
    }

    public readonly struct Witness
    {
        public Witness(string resident, bool perceives, bool friendly = false)
        {
            Resident = resident;
            Perceives = perceives;
            Friendly = friendly;
        }

        public string Resident { get; }
        /// <summary>Saw or heard the visitor come in: in the room, facing the door or hearing it.</summary>
        public bool Perceives { get; }
        public bool Friendly { get; }
    }

    public readonly struct Reaction
    {
        public Reaction(string resident, string lineKey)
        {
            Resident = resident;
            LineKey = lineKey;
        }

        public string Resident { get; }
        /// <summary>The one who speaks has a line; the others only look up and go back to what they were doing.</summary>
        public string LineKey { get; }
    }

    /// <summary>
    /// Entering a home (phase 1.4C): a private door that is not locked opens without invitation, but those who
    /// perceive the entry react: one speaks, the others look. Nobody reacts twice to the same visitor within a while.
    /// </summary>
    public sealed class Privacy
    {
        public const float Memory = 300f;

        private readonly Dictionary<(string, string), float> _reacted = new Dictionary<(string, string), float>();

        public Reaction[] Enter(string door, string visitor, bool invited, float now, IEnumerable<Witness> witnesses)
        {
            var reactions = new List<Reaction>();
            foreach (Witness w in witnesses)
            {
                if (!w.Perceives) continue;
                if (_reacted.TryGetValue((w.Resident, visitor), out float at) && now - at < Memory) continue;
                _reacted[(w.Resident, visitor)] = now;
                string line = null;
                if (reactions.All(r => r.LineKey == null))
                    line = invited || w.Friendly ? "npc.privacy.welcome" : "npc.privacy.surprised";
                reactions.Add(new Reaction(w.Resident, line));
            }
            return reactions.ToArray();
        }
    }

    public readonly struct WindowWish : IEquatable<WindowWish>
    {
        public WindowWish(float open, bool shutters)
        {
            Open = open;
            Shutters = shutters;
        }

        public float Open { get; }
        public bool Shutters { get; }
        public bool Equals(WindowWish other) => Open.Equals(other.Open) && Shutters == other.Shutters;
        public override bool Equals(object obj) => obj is WindowWish other && Equals(other);
        public override int GetHashCode() => (Open, Shutters).GetHashCode();
        public override string ToString() => "open " + Open + (Shutters ? ", shutters closed" : string.Empty);
    }

    /// <summary>When residents air their house, close against the rain and draw the shutters (phase 1.4C).</summary>
    public static class WindowHabits
    {
        public static WindowWish Wanted(int hour, bool raining)
        {
            bool night = hour >= 21 || hour < 6;
            if (night) return new WindowWish(0f, true);
            if (raining) return new WindowWish(0f, false);
            return new WindowWish(hour >= 7 && hour < 10 ? 1f : 0f, false);
        }
    }

    public sealed class WindowState
    {
        internal WindowState(string id) => Id = id;

        public string Id { get; }
        /// <summary>0 closed, 1 wide open. Shutters close only over a closed window, and open before it.</summary>
        public float Open { get => OpenRef; internal set => OpenRef = value; }
        public float Shutters { get => ShuttersRef; internal set => ShuttersRef = value; }
        internal float OpenRef, ShuttersRef;
        internal WindowWish Wish;
    }

    /// <summary>
    /// Every window and its shutters: one state per id, moving progressively towards what the household wants.
    /// Sound and air from outside follow the real opening. Saved by id.
    /// </summary>
    public sealed class Windows
    {
        public const float SwingSeconds = 2f;
        /// <summary>Share of the outside sound heard through a closed window.</summary>
        public const float ClosedSound = 0.25f;

        private readonly Dictionary<string, WindowState> _windows = new Dictionary<string, WindowState>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pending = new Dictionary<string, string>(StringComparer.Ordinal);

        public WindowState this[string id] => _windows[id];
        public IEnumerable<WindowState> All => _windows.Values;

        public void Register(string id)
        {
            if (_windows.ContainsKey(id)) return;
            var state = new WindowState(id);
            _windows[id] = state;
            if (_pending.TryGetValue(id, out string saved))
            {
                _pending.Remove(id);
                Apply(state, saved);
            }
        }

        public void Want(string id, WindowWish wish)
        {
            if (_windows.TryGetValue(id, out WindowState state)) state.Wish = wish;
        }

        public void Advance(float seconds)
        {
            float step = seconds / SwingSeconds;
            foreach (WindowState w in _windows.Values)
            {
                // One movement at a time, with the time left passed on: shutters open before the window, close after it.
                float left = step, open = w.Wish.Shutters ? 0f : w.Wish.Open;
                if (open > 0f) left = Move(ref w.ShuttersRef, 0f, left);
                left = Move(ref w.OpenRef, open, left);
                if (Math.Abs(w.Open - open) < 1e-4f) Move(ref w.ShuttersRef, w.Wish.Shutters ? 1f : 0f, left);
            }
        }

        /// <summary>Moves a value towards its target and returns the part of the step not used.</summary>
        private static float Move(ref float value, float target, float step)
        {
            float distance = Math.Abs(target - value);
            if (distance <= step)
            {
                value = target;
                return step - distance;
            }
            value += target > value ? step : -step;
            return 0f;
        }

        public float OutsideSound(string id)
        {
            WindowState w = _windows[id];
            return (ClosedSound + (1f - ClosedSound) * w.Open) * (1f - 0.5f * w.Shutters);
        }

        public void WriteTo(SaveData data) =>
            data.Windows = _windows.Values.Where(w => w.Open > 0f || w.Shutters > 0f)
                .Select(w => new SavedEntry { Key = w.Id, Value = w.Open.ToString("0.###", CultureInfo.InvariantCulture) + "|" + w.Shutters.ToString("0.###", CultureInfo.InvariantCulture) })
                .Concat(_pending.Select(p => new SavedEntry { Key = p.Key, Value = p.Value })).OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (SavedEntry entry in data.Windows ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(entry?.Key) || entry.Value == null) continue;
                if (_windows.TryGetValue(entry.Key, out WindowState state)) Apply(state, entry.Value);
                else _pending[entry.Key] = entry.Value;
            }
        }

        private static void Apply(WindowState w, string value)
        {
            string[] parts = value.Split('|');
            if (parts.Length != 2) return;
            w.Open = Clamp(parts[0]);
            w.Shutters = Clamp(parts[1]);
            w.Wish = new WindowWish(w.Open, w.Shutters > 0.5f);
        }

        private static float Clamp(string text) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? Math.Max(0f, Math.Min(1f, v)) : 0f;
    }
}
