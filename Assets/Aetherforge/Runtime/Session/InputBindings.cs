using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Settings;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Aetherforge.Session
{
    /// <summary>One line of the controls screen: an action, or one direction of a composite, for one device family.</summary>
    public readonly struct BindingSlot : IEquatable<BindingSlot>
    {
        public readonly InputAction Action;
        public readonly int Index;
        public readonly string Group;

        public BindingSlot(InputAction action, int index, string group)
        {
            Action = action;
            Index = index;
            Group = group;
        }

        public string Path => Action.bindings[Index].effectivePath;
        public string Part => Action.bindings[Index].isPartOfComposite ? Action.bindings[Index].name : null;
        public string Display => Action.GetBindingDisplayString(Index, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        public bool Equals(BindingSlot other) => Action == other.Action && Index == other.Index;
        public override bool Equals(object obj) => obj is BindingSlot other && Equals(other);
        public override int GetHashCode() => Action.GetHashCode() ^ Index;
    }

    /// <summary>
    /// Runtime copy of the controls with the player's changes. The authored asset is never modified,
    /// and the UI map cannot be rebound, so menus always stay reachable.
    /// </summary>
    public sealed class InputBindings : IDisposable
    {
        public const string Keyboard = "KeyboardMouse", Gamepad = "Gamepad";
        private const string StoreKey = "settings.bindings";
        private static readonly string[] Fixed = { "Look", "Zoom", "Pause" };

        private readonly ISettingsStore _store;
        private InputActionRebindingExtensions.RebindingOperation _operation;

        public InputBindings(InputActionAsset authored, ISettingsStore store)
        {
            _store = store;
            Actions = Object.Instantiate(authored);
            Actions.name = authored.name;
            string saved = store.GetText(StoreKey);
            if (!string.IsNullOrEmpty(saved)) Actions.LoadBindingOverridesFromJson(saved);
        }

        public event Action Changed;

        public InputActionAsset Actions { get; }
        public bool IsListening => _operation != null;

        public IEnumerable<BindingSlot> Slots(string group)
        {
            foreach (InputAction action in Actions.FindActionMap("Gameplay", true).actions)
            {
                if (Fixed.Contains(action.name)) continue;
                int shown = 0;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite || binding.groups == null || !binding.groups.Contains(group)) continue;
                    if (!binding.isPartOfComposite && binding.path.EndsWith("Stick", StringComparison.Ordinal)) continue;
                    // The arrow keys stay available as a fixed alternative to the main directions.
                    if (binding.isPartOfComposite && ++shown > 4) continue;
                    yield return new BindingSlot(action, i, group);
                }
            }
        }

        /// <summary>The other command already using this control, if any.</summary>
        public BindingSlot? ConflictOf(BindingSlot slot, string path)
        {
            foreach (BindingSlot other in Slots(slot.Group))
                if (!other.Equals(slot) && string.Equals(other.Path, path, StringComparison.OrdinalIgnoreCase) && !TapAndHold(slot, other)) return other;
            foreach (string name in Fixed.Where(n => n != "Look"))
            {
                InputAction action = Actions.FindAction("Gameplay/" + name, true);
                for (int i = 0; i < action.bindings.Count; i++)
                    if (string.Equals(action.bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase)) return new BindingSlot(action, i, slot.Group);
            }
            return null;
        }

        public static bool IsFixed(BindingSlot slot) => Fixed.Contains(slot.Action.name);

        /// <summary>
        /// A short press and a long press of one button are two commands (phase 2.8.3: greet with a tap of the left
        /// trigger, hold it for the gesture wheel). Any other sharing, a plain press included, is a conflict.
        /// </summary>
        private static bool TapAndHold(BindingSlot a, BindingSlot b)
        {
            string first = a.Action.bindings[a.Index].effectiveInteractions ?? string.Empty;
            string second = b.Action.bindings[b.Index].effectiveInteractions ?? string.Empty;
            bool firstTap = first.Contains("Tap"), firstHold = first.Contains("Hold");
            bool secondTap = second.Contains("Tap"), secondHold = second.Contains("Hold");
            return (firstTap && secondHold) || (firstHold && secondTap);
        }

        public void Set(BindingSlot slot, string path)
        {
            slot.Action.ApplyBindingOverride(slot.Index, path);
            Persist();
        }

        /// <summary>Gives each command the other's control, so that neither is left without one.</summary>
        public void Swap(BindingSlot slot, BindingSlot other, string path)
        {
            string previous = slot.Path;
            slot.Action.ApplyBindingOverride(slot.Index, path);
            other.Action.ApplyBindingOverride(other.Index, previous);
            Persist();
        }

        public void Restore(BindingSlot slot)
        {
            slot.Action.RemoveBindingOverride(slot.Index);
            Persist();
        }

        public void RestoreAll(string group)
        {
            foreach (BindingSlot slot in Slots(group).ToArray()) slot.Action.RemoveBindingOverride(slot.Index);
            Persist();
        }

        /// <summary>Waits for one control. The binding is left untouched; the caller decides what to do with the result (null when cancelled).</summary>
        public void Listen(BindingSlot slot, Action<string> completed)
        {
            CancelListening();
            bool wasEnabled = slot.Action.enabled;
            slot.Action.Disable();
            string device = slot.Group == Gamepad ? "<Gamepad>" : null;
            _operation = new InputActionRebindingExtensions.RebindingOperation()
                .WithAction(slot.Action).WithTargetBinding(slot.Index)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Mouse>/scroll").WithControlsExcluding("<Pointer>/press")
                .WithExpectedControlType("Button").OnMatchWaitForAnother(0.05f)
                .OnApplyBinding((_, path) => Finish(path)).OnCancel(_ => Finish(null));
            if (device != null) _operation.WithControlsHavingToMatchPath(device);
            else _operation.WithControlsExcluding("<Gamepad>");
            _operation.Start();

            void Finish(string path)
            {
                InputActionRebindingExtensions.RebindingOperation finished = _operation;
                if (finished == null) return;
                _operation = null;
                if (wasEnabled) slot.Action.Enable();
                completed(path);
                finished.Dispose();
            }
        }

        public void CancelListening() => _operation?.Cancel();

        public void Dispose()
        {
            _operation?.Dispose();
            _operation = null;
            if (Actions == null) return;
            Actions.Disable();
            if (UnityEngine.Application.isPlaying) Object.Destroy(Actions);
            else Object.DestroyImmediate(Actions);
        }

        private void Persist()
        {
            _store.SetText(StoreKey, Actions.SaveBindingOverridesAsJson());
            _store.Save();
            Changed?.Invoke();
        }
    }
}
