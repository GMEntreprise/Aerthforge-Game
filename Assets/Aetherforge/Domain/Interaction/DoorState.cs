using System;

namespace Aetherforge.Domain.Interaction
{
    public enum DoorPhase { Closed, Opening, Open, Closing, Locked }
    public enum DoorResult { Opening, Closing, Busy, Locked }

    /// <summary>Door movement. Never pushes: a blocked leaf waits while opening and reopens while closing.</summary>
    public sealed class DoorState
    {
        private readonly float _duration;

        public DoorState(float duration, bool open = false, bool locked = false)
        {
            if (!(duration > 0f)) throw new ArgumentException("A door needs a positive duration.", nameof(duration));
            _duration = duration;
            Phase = open ? DoorPhase.Open : locked ? DoorPhase.Locked : DoorPhase.Closed;
            Progress = open ? 1f : 0f;
        }

        public DoorPhase Phase { get; private set; }

        /// <summary>0 closed, 1 fully open.</summary>
        public float Progress { get; private set; }

        public bool IsMoving => Phase == DoorPhase.Opening || Phase == DoorPhase.Closing;

        public DoorResult Interact()
        {
            switch (Phase)
            {
                case DoorPhase.Locked: return DoorResult.Locked;
                case DoorPhase.Closed: Phase = DoorPhase.Opening; return DoorResult.Opening;
                case DoorPhase.Open: Phase = DoorPhase.Closing; return DoorResult.Closing;
                default: return DoorResult.Busy;
            }
        }

        public void Unlock()
        {
            if (Phase == DoorPhase.Locked) Phase = DoorPhase.Closed;
        }

        public void Step(float deltaTime, bool obstructed)
        {
            if (!IsMoving) return;
            if (obstructed)
            {
                if (Phase == DoorPhase.Closing) Phase = DoorPhase.Opening;
                return;
            }
            float change = deltaTime / _duration;
            Progress = Math.Max(0f, Math.Min(1f, Progress + (Phase == DoorPhase.Opening ? change : -change)));
            if (Progress >= 1f) Phase = DoorPhase.Open;
            else if (Progress <= 0f) Phase = DoorPhase.Closed;
        }
    }
}
