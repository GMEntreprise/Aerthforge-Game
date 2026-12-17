using System;
using System.Collections.Generic;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Life
{
    public enum ActionPhase { Approaching, Engaged, Contacted, Done, Cancelled, Expired }

    /// <summary>
    /// One execution of an action (drink, take a branch, serve a dish) by the player or a resident. It holds its target
    /// from the start, applies its effect once at the contact, and ends by releasing the target.
    /// </summary>
    public sealed class ActionRun
    {
        internal ActionRun(long id, string actor, string action, string target, Action effect)
        {
            Id = id;
            Actor = actor;
            Action = action;
            Target = target;
            Effect = effect;
        }

        /// <summary>Unique for the session: a notify carries it, so that a late or repeated one is recognised.</summary>
        public long Id { get; }
        public string Actor { get; }
        public string Action { get; }
        public string Target { get; }
        public ActionPhase Phase { get; internal set; } = ActionPhase.Approaching;
        internal Action Effect { get; }
        internal float Idle { get; set; }
        public bool IsOver => Phase == ActionPhase.Done || Phase == ActionPhase.Cancelled || Phase == ActionPhase.Expired;

        /// <summary>The body reached its place and is aligned: the gesture may begin.</summary>
        public void Arrive()
        {
            if (Phase == ActionPhase.Approaching) Phase = ActionPhase.Engaged;
        }
    }

    /// <summary>
    /// The single path of interruptible actions, shared by the player and the residents (phase 1.4C): reserve the target,
    /// approach, engage, confirm the effect once at the contact, release. Before the contact, cancelling changes nothing;
    /// after it, the effect stays. Repeated or stale notifies are ignored; forgotten reservations expire.
    /// </summary>
    public sealed class ActionLedger
    {
        /// <summary>An action that neither progresses nor ends for this long is considered abandoned.</summary>
        public const float OrphanSeconds = 30f;

        private readonly Reservations _places;
        private readonly Dictionary<long, ActionRun> _runs = new Dictionary<long, ActionRun>();
        private long _next = 1;

        public ActionLedger(Reservations places) => _places = places ?? throw new ArgumentNullException(nameof(places));

        public event Action<ActionRun> Ended;

        public ActionRun Find(long id) => _runs.TryGetValue(id, out ActionRun run) ? run : null;

        /// <summary>Starts an action, or returns null when the target is held by someone else or the actor is busy.</summary>
        public ActionRun Begin(string actor, string action, string target, Action effect)
        {
            if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(target)) return null;
            foreach (ActionRun other in _runs.Values)
                if (other.Actor == actor && !other.IsOver) return null;
            if (!_places.TryReserve(target, actor)) return null;
            var run = new ActionRun(_next++, actor, action, target, effect);
            _runs[run.Id] = run;
            return run;
        }

        /// <summary>The moment of contact (the hand in the water, on the branch). True the one time the effect applies.</summary>
        public bool Contact(long id)
        {
            if (!_runs.TryGetValue(id, out ActionRun run) || run.Phase != ActionPhase.Engaged) return false;
            run.Phase = ActionPhase.Contacted;
            run.Idle = 0f;
            run.Effect?.Invoke();
            return true;
        }

        public void Finish(long id) => End(id, ActionPhase.Done);

        /// <summary>Interrupts: before the contact nothing happened; after it the effect is kept.</summary>
        public void Cancel(long id) => End(id, ActionPhase.Cancelled);

        /// <summary>Ages the actions in progress, so that a lost actor never keeps a place forever.</summary>
        public void Advance(float seconds)
        {
            if (!(seconds > 0f)) return;
            var expired = new List<long>();
            foreach (ActionRun run in _runs.Values)
            {
                if (run.IsOver) continue;
                run.Idle += seconds;
                if (run.Idle > OrphanSeconds) expired.Add(run.Id);
            }
            foreach (long id in expired) End(id, ActionPhase.Expired);
        }

        /// <summary>Marks progress (the walker moves, the gesture plays): keeps the action from expiring.</summary>
        public void Touch(long id)
        {
            if (_runs.TryGetValue(id, out ActionRun run)) run.Idle = 0f;
        }

        private void End(long id, ActionPhase phase)
        {
            if (!_runs.TryGetValue(id, out ActionRun run) || run.IsOver) return;
            run.Phase = phase;
            _places.Release(run.Target, run.Actor);
            _runs.Remove(id);
            Ended?.Invoke(run);
        }
    }
}
