using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Activities
{
    public enum TutorialAction { Moved, TurnedCamera, Zoomed, Interacted, Greeted, OpenedDoor, Sat, PickedUp, OpenedMap, TrackedObjective, Fished, OpenedJournal }

    public sealed class TutorialStep
    {
        public TutorialStep(string id, TutorialAction action, string after = null, string context = null)
        {
            Id = id;
            Action = action;
            After = after;
            Context = context;
        }

        public string Id { get; }
        public TutorialAction Action { get; }
        /// <summary>Shown only once this other step is done.</summary>
        public string After { get; }
        /// <summary>
        /// A place or situation the lesson belongs to (for example "fishing-spot"): it is shown only there, and while
        /// it waits it does not hold back the lessons after it. Null for lessons that apply anywhere.
        /// </summary>
        public string Context { get; }
    }

    /// <summary>
    /// Progressive tutorials: one at a time, in order, each completed by the action it teaches, never by being seen.
    /// Doing something before its tutorial comes up counts as well.
    /// </summary>
    public sealed class TutorialTracker
    {
        public static readonly TutorialStep[] Standard =
        {
            new TutorialStep("tutorial.move", TutorialAction.Moved),
            new TutorialStep("tutorial.camera", TutorialAction.TurnedCamera, "tutorial.move"),
            new TutorialStep("tutorial.zoom", TutorialAction.Zoomed, "tutorial.camera"),
            new TutorialStep("tutorial.interact", TutorialAction.Interacted, "tutorial.zoom"),
            new TutorialStep("tutorial.map", TutorialAction.OpenedMap, "tutorial.interact"),
            new TutorialStep("tutorial.greet", TutorialAction.Greeted, "tutorial.map"),
            new TutorialStep("tutorial.sit", TutorialAction.Sat, "tutorial.greet"),
            new TutorialStep("tutorial.carry", TutorialAction.PickedUp, "tutorial.sit"),
            new TutorialStep("tutorial.journal", TutorialAction.OpenedJournal, "tutorial.carry"),
            new TutorialStep("tutorial.fish", TutorialAction.Fished, "tutorial.journal", context: "fishing-spot")
        };

        private readonly TutorialStep[] _steps;
        private readonly HashSet<string> _done = new HashSet<string>(StringComparer.Ordinal);

        public TutorialTracker(IEnumerable<TutorialStep> steps) => _steps = steps.ToArray();

        public bool Enabled { get; set; } = true;
        public event Action Changed;

        public IEnumerable<TutorialStep> Steps => _steps;
        public bool IsDone(string id) => _done.Contains(id);

        /// <summary>The lesson to show anywhere: lessons tied to a place are left out.</summary>
        public TutorialStep Current => CurrentIn(Array.Empty<string>());

        /// <summary>The lesson to show in the given situations (places or activities the player is in right now).</summary>
        public TutorialStep CurrentIn(IReadOnlyCollection<string> contexts)
        {
            if (!Enabled) return null;
            return _steps.FirstOrDefault(s => !_done.Contains(s.Id) && Ready(s) && (s.Context == null || contexts.Contains(s.Context)));
        }

        /// <summary>Its prerequisite is done, or is a place-bound lesson that must not hold back the others.</summary>
        private bool Ready(TutorialStep step)
        {
            if (step.After == null || _done.Contains(step.After)) return true;
            TutorialStep before = _steps.FirstOrDefault(s => s.Id == step.After);
            return before != null && before.Context != null && Ready(before);
        }

        public void Report(TutorialAction action)
        {
            bool changed = false;
            foreach (TutorialStep step in _steps)
                if (step.Action == action) changed |= _done.Add(step.Id);
            if (changed) Changed?.Invoke();
        }

        public void Skip()
        {
            TutorialStep current = Current;
            if (current != null && _done.Add(current.Id)) Changed?.Invoke();
        }

        public void ReplayAll()
        {
            _done.Clear();
            Changed?.Invoke();
        }

        public void WriteTo(SaveData data)
        {
            data.Tutorials = _done.OrderBy(d => d, StringComparer.Ordinal).ToArray();
            data.TutorialsOff = !Enabled;
        }

        public void ReadFrom(SaveData data)
        {
            _done.Clear();
            foreach (string id in data.Tutorials ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(id)) _done.Add(id);
            Enabled = !data.TutorialsOff;
            Changed?.Invoke();
        }
    }
}
