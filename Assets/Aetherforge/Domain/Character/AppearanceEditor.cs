using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Character
{
    /// <summary>Draft of an appearance with history. The confirmed appearance is never touched.</summary>
    public sealed class AppearanceEditor
    {
        private const int HistoryLimit = 100;

        private readonly AppearanceSchema _schema;
        private readonly Appearance _confirmed;
        private readonly List<Appearance> _past = new List<Appearance>();
        private readonly Stack<Appearance> _future = new Stack<Appearance>();
        private string _continuousField;

        public AppearanceEditor(AppearanceSchema schema, Appearance confirmed)
        {
            _schema = schema;
            Current = _confirmed = confirmed;
        }

        public event Action Changed;

        public Appearance Current { get; private set; }
        public bool CanUndo => _past.Count > 0;
        public bool CanRedo => _future.Count > 0;
        public bool IsDirty => !Current.Equals(_confirmed);

        /// <param name="continuous">Part of one gesture, such as a slider drag: consecutive values form a single undo step.</param>
        public bool Set(string field, string value, bool continuous = false)
        {
            bool sameGesture = continuous && _continuousField == field;
            bool changed = Apply(Current.With(field, value), !sameGesture);
            _continuousField = continuous ? field : null;
            return changed;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            _future.Push(Current);
            Appearance previous = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            return Show(previous);
        }

        public bool Redo()
        {
            if (!CanRedo) return false;
            _past.Add(Current);
            return Show(_future.Pop());
        }

        public void Cancel()
        {
            _past.Clear();
            _future.Clear();
            Show(_confirmed);
        }

        /// <summary>Replaces the whole draft, for instance with a preset. One undo step.</summary>
        public void Replace(Appearance appearance)
        {
            _continuousField = null;
            Apply(appearance, true);
        }

        public void ResetCategory(AppearanceCategory category) => Rewrite(field => field.Category == category ? field.Default : null);
        public void ResetAll() => Rewrite(field => field.Default);

        public void Randomize(Random random, ICollection<AppearanceCategory> locked) =>
            Rewrite(field => locked != null && locked.Contains(field.Category) ? null : field.RandomValue(random));

        private void Rewrite(Func<AppearanceField, string> valueOf)
        {
            Appearance next = Current;
            foreach (AppearanceField field in _schema.Fields)
            {
                string value = valueOf(field);
                if (value != null) next = next.With(field.Id, value);
            }
            _continuousField = null;
            Apply(next, true);
        }

        private bool Apply(Appearance next, bool recorded)
        {
            if (next.Equals(Current)) return false;
            if (recorded)
            {
                _past.Add(Current);
                if (_past.Count > HistoryLimit) _past.RemoveAt(0);
            }
            _future.Clear();
            Current = next;
            Changed?.Invoke();
            return true;
        }

        private bool Show(Appearance appearance)
        {
            _continuousField = null;
            Current = appearance;
            Changed?.Invoke();
            return true;
        }
    }
}
