using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Activities
{
    public enum TutorialAction { Moved, TurnedCamera, Zoomed, Interacted, Greeted, OpenedDoor, Sat, PickedUp, OpenedMap, TrackedObjective, Fished, OpenedJournal }

    public sealed class TutorialStep
    {
        public TutorialStep(string id, TutorialAction action, string after = null)
        {
            Id = id;
            Action = action;
            After = after;
        }

        public string Id { get; }
        public TutorialAction Action { get; }
        /// <summary>Shown only once this other step is done.</summary>
        public string After { get; }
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
            new TutorialStep("tutorial.fish", TutorialAction.Fished, "tutorial.journal")
        };

        private readonly TutorialStep[] _steps;
        private readonly HashSet<string> _done = new HashSet<string>(StringComparer.Ordinal);

        public TutorialTracker(IEnumerable<TutorialStep> steps) => _steps = steps.ToArray();

        public bool Enabled { get; set; } = true;
        public event Action Changed;

        public IEnumerable<TutorialStep> Steps => _steps;
        public bool IsDone(string id) => _done.Contains(id);

        public TutorialStep Current => Enabled ? _steps.FirstOrDefault(s => !_done.Contains(s.Id) && (s.After == null || _done.Contains(s.After))) : null;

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
