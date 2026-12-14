using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Domain.World
{
    public enum ResidentActivity { Work, Observe, Sit, Inside, Rest }

    public enum ResidentPhase { Idle, Walking, Performing, Leaving, Talking }

    /// <summary>One entry of a resident's day: go to a place, then do something there for a while.</summary>
    public sealed class RoutineStep
    {
        public RoutineStep(ResidentActivity activity, string spot, float seconds)
        {
            Activity = activity;
            Spot = spot;
            Seconds = seconds;
        }

        public ResidentActivity Activity { get; }
        /// <summary>Stable identifier of the place, or of the seat for <see cref="ResidentActivity.Sit"/>.</summary>
        public string Spot { get; }
        public float Seconds { get; }
        /// <summary>Hours when the step may start; -1 for any time. The range may wrap past midnight.</summary>
        public int From { get; set; } = -1;
        public int To { get; set; } = -1;

        public bool IsOpenAt(int hour) => From < 0 || To < 0 || (From <= To ? hour >= From && hour < To : hour >= From || hour < To);
    }

    /// <summary>What the scene reports to the routine on each decision.</summary>
    public struct ResidentPerception
    {
        public bool Arrived;
        /// <summary>The walker cannot reach the destination from where it stands.</summary>
        public bool Blocked;
        /// <summary>The body has finished standing up from a seat.</summary>
        public bool Stood;
        public bool Talking;
        public int Hour;
    }

    /// <summary>
    /// The day of one resident as a small state machine. It decides; the scene walks and animates.
    /// Every transition is bounded: unreachable places are given up, occupied seats are skipped.
    /// </summary>
    public sealed class ResidentRoutine
    {
        public const int Attempts = 3;
        public const float ShortestPause = 1.5f, LongestPause = 4f, RetryPause = 3f;

        private readonly string _id;
        private readonly RoutineStep[] _steps;
        private readonly Random _random;
        private int _next;
        private int _attempts;
        private float _remaining;
        private ResidentPhase _beforeTalk;

        public ResidentRoutine(string id, IReadOnlyList<RoutineStep> steps, Random random)
        {
            if (steps == null || steps.Count == 0) throw new ArgumentException("A routine needs at least one step.", nameof(steps));
            if (steps.Any(s => string.IsNullOrWhiteSpace(s.Spot) || !(s.Seconds > 0f))) throw new ArgumentException("Every step needs a place and a duration.", nameof(steps));
            _id = id;
            _steps = steps.ToArray();
            _random = random;
        }

        /// <summary>Seats are shared with the player and the other residents.</summary>
        public Reservations Places { get; set; }

        public ResidentPhase Phase { get; private set; }
        public RoutineStep Current { get; private set; }
        public ResidentActivity? Activity => Current?.Activity;
        public string Destination => Current?.Spot;
        public int GivenUp { get; private set; }

        public void Tick(float deltaTime, ResidentPerception perception)
        {
            if (perception.Talking)
            {
                if (Phase != ResidentPhase.Talking)
                {
                    _beforeTalk = Phase;
                    Phase = ResidentPhase.Talking;
                }
                return;
            }
            if (Phase == ResidentPhase.Talking)
            {
                Phase = _beforeTalk;
                if (Phase == ResidentPhase.Performing) _remaining -= deltaTime;
                return;
            }

            switch (Phase)
            {
                case ResidentPhase.Idle:
                    _remaining -= deltaTime;
                    if (_remaining <= 0f) Choose(perception.Hour);
                    break;
                case ResidentPhase.Walking:
                    if (perception.Arrived)
                    {
                        Phase = ResidentPhase.Performing;
                        _remaining = Current.Seconds;
                    }
                    else if (perception.Blocked && ++_attempts >= Attempts)
                    {
                        GivenUp++;
                        Release();
                        Choose(perception.Hour);
                    }
                    break;
                case ResidentPhase.Performing:
                    _remaining -= deltaTime;
                    if (_remaining > 0f) break;
                    if (Current.Activity == ResidentActivity.Sit) Phase = ResidentPhase.Leaving;
                    else Rest();
                    break;
                case ResidentPhase.Leaving:
                    if (!perception.Stood) break;
                    Release();
                    Rest();
                    break;
            }
        }

        /// <summary>The next step that is open at this hour and possible now; otherwise a short rest before trying again.</summary>
        private void Choose(int hour)
        {
            for (int tried = 0; tried < _steps.Length; tried++)
            {
                RoutineStep step = _steps[_next];
                _next = (_next + 1) % _steps.Length;
                if (!step.IsOpenAt(hour)) continue;
                if (step.Activity == ResidentActivity.Sit && Places != null && !Places.TryReserve(step.Spot, _id)) continue;
                Current = step;
                _attempts = 0;
                Phase = ResidentPhase.Walking;
                return;
            }
            Current = null;
            Phase = ResidentPhase.Idle;
            _remaining = RetryPause;
        }

        private void Rest()
        {
            Phase = ResidentPhase.Idle;
            _remaining = ShortestPause + (float)_random.NextDouble() * (LongestPause - ShortestPause);
        }

        private void Release()
        {
            if (Current?.Activity == ResidentActivity.Sit) Places?.Release(Current.Spot, _id);
        }
    }
}
