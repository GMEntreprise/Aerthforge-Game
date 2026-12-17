using System;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    public enum GatePhase { Closed, Opening, Open, Closing, Held }

    public enum GateCommand { Open, Close }

    public enum GateReply { Opening, Closing, Busy, StepBack, Locked, Nothing }

    /// <summary>
    /// The town gate's two leaves (phase 1.6B): one state drives both leaves, their collision and the prompt. A press
    /// is one request; a leaf that meets someone holds its angle and resumes from there once clear, never pushing nor
    /// springing back; someone standing in the sweep is asked to step back before closing starts. Saved by id.
    /// </summary>
    public sealed class GateState
    {
        private readonly float _duration;
        private GatePhase _heldFrom;

        public GateState(float duration, bool open = false)
        {
            if (!(duration > 0f)) throw new ArgumentException("A gate needs a positive duration.", nameof(duration));
            _duration = duration;
            Phase = open ? GatePhase.Open : GatePhase.Closed;
            Progress = open ? 1f : 0f;
        }

        public GatePhase Phase { get; private set; }
        /// <summary>0 closed, 1 fully open: both leaves turn by this fraction of their opening angle.</summary>
        public float Progress { get; private set; }
        public bool Locked { get; set; }
        public bool IsMoving => Phase == GatePhase.Opening || Phase == GatePhase.Closing;
        /// <summary>+1 towards open, -1 towards closed, also while held; 0 at rest.</summary>
        public int Heading => Phase == GatePhase.Opening || Phase == GatePhase.Held && _heldFrom == GatePhase.Opening ? 1
            : Phase == GatePhase.Closing || Phase == GatePhase.Held ? -1 : 0;
        /// <summary>Passage blocked: closed, or not open enough to walk through.</summary>
        public bool BlocksPassage => Progress < 0.45f;

        public string PromptKey
        {
            get
            {
                switch (Phase)
                {
                    case GatePhase.Closed: return Locked ? "gate.locked" : "gate.open";
                    case GatePhase.Open: return "gate.close";
                    case GatePhase.Held: return "gate.wait";
                    default: return null;
                }
            }
        }

        public GateReply Request(GateCommand command, bool sweepClear)
        {
            if (IsMoving) return GateReply.Busy;
            if (command == GateCommand.Open)
            {
                if (Phase == GatePhase.Open) return GateReply.Nothing;
                if (Locked && Phase == GatePhase.Closed) return GateReply.Locked;
                Phase = GatePhase.Opening;
                return GateReply.Opening;
            }
            if (Phase == GatePhase.Closed) return GateReply.Nothing;
            if (!sweepClear) return GateReply.StepBack;
            Phase = GatePhase.Closing;
            return GateReply.Closing;
        }

        /// <summary>Moves the leaves; <paramref name="blockedAhead"/>: the volume they are about to sweep holds someone.</summary>
        public void Step(float deltaTime, bool blockedAhead)
        {
            if (Phase == GatePhase.Held)
            {
                if (blockedAhead) return;
                Phase = _heldFrom;
            }
            if (!IsMoving) return;
            if (blockedAhead)
            {
                _heldFrom = Phase;
                Phase = GatePhase.Held;
                return;
            }
            float change = deltaTime / _duration * (Phase == GatePhase.Opening ? 1f : -1f);
            Progress = Math.Max(0f, Math.Min(1f, Progress + change));
            if (Progress >= 1f) Phase = GatePhase.Open;
            else if (Progress <= 0f) Phase = GatePhase.Closed;
        }

        public void WriteTo(SaveData data, string id)
        {
            GatePhase saved = Phase == GatePhase.Held ? _heldFrom : Phase;
            string value = (int)saved + "|" + Progress.ToString("0.###", CultureInfo.InvariantCulture) + "|" + (Locked ? 1 : 0);
            data.Gates = (data.Gates ?? Array.Empty<SavedEntry>()).Where(e => e.Key != id).Append(new SavedEntry { Key = id, Value = value })
                .OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
        }

        public void ReadFrom(SaveData data, string id)
        {
            SavedEntry entry = (data.Gates ?? Array.Empty<SavedEntry>()).FirstOrDefault(e => e.Key == id);
            string[] p = entry?.Value?.Split('|');
            if (p == null || p.Length != 3 || !int.TryParse(p[0], out int phase) || !Enum.IsDefined(typeof(GatePhase), phase)) return;
            Phase = (GatePhase)phase;
            Progress = float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? Math.Max(0f, Math.Min(1f, v)) : 0f;
            Locked = p[2] == "1";
        }
    }
}
