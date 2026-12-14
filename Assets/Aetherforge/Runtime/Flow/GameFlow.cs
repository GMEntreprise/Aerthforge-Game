using System;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aetherforge.Flow
{
    /// <summary>Sole owner of the control context, time scale and cursor.</summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;

        private readonly ModeStack _modes = new ModeStack();
        private int _handledFrame = -1;

        /// <summary>Previous mode, then new mode.</summary>
        public event Action<GameMode, GameMode> ModeChanged;
        public GameMode Mode => _modes.Current;

        /// <summary>Lets a screen keep itself open, for instance to ask about unsaved changes.</summary>
        public Func<GameMode, bool> MayLeave { get; set; }

        /// <summary>Escape while exploring first stops what the player is doing (carrying, sitting, drinking). True when it did.</summary>
        public Func<bool> CancelActivity { get; set; }

        private void OnEnable()
        {
            _modes.Changed += Apply;
            _input.InventoryPressed += ToggleInventory;
            _input.CharacterPressed += ToggleCharacter;
            _input.JournalPressed += ToggleJournal;
            _input.MapPressed += ToggleMap;
            _input.PausePressed += OnPausePressed;
            _input.CancelPressed += OnCancel;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void Start() => Apply(Mode, Mode);

        private void OnDisable()
        {
            _modes.Changed -= Apply;
            _input.InventoryPressed -= ToggleInventory;
            _input.CharacterPressed -= ToggleCharacter;
            _input.JournalPressed -= ToggleJournal;
            _input.MapPressed -= ToggleMap;
            _input.PausePressed -= OnPausePressed;
            _input.CancelPressed -= OnCancel;
            InputSystem.onDeviceChange -= OnDeviceChange;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public bool Enter(GameMode mode) => _modes.Push(mode);

        /// <summary>Returns to the context underneath the current one.</summary>
        public bool Back()
        {
            if (MayLeave != null && !MayLeave(Mode)) return false;
            return _modes.Pop();
        }

        /// <summary>Leaves every screen, whatever was opened on top of what.</summary>
        public void Resume()
        {
            while (Mode != GameMode.Exploring && Back()) { }
        }

        public void ToggleInventory() => Toggle(GameMode.Inventory);
        public void ToggleCharacter() => Toggle(GameMode.Character);
        public void ToggleJournal() => Toggle(GameMode.Journal);
        public void ToggleMap() => Toggle(GameMode.Map);

        private void Toggle(GameMode panel)
        {
            if (!Claim()) return;
            if (Mode == panel) Back();
            else Enter(panel);
        }

        private void OnPausePressed()
        {
            if (!Claim()) return;
            if (Mode == GameMode.Exploring)
            {
                if (CancelActivity == null || !CancelActivity()) Enter(GameMode.Paused);
            }
            else Back();
        }

        private void OnCancel()
        {
            if (Mode != GameMode.Exploring && Mode != GameMode.Rebinding && Claim()) Back();
        }

        /// <summary>Losing the controller or the window must not leave the character running.</summary>
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if ((change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed) && device is Gamepad && _input.IsGamepad) Interrupt();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.runInBackground && !Application.isEditor) Interrupt();
        }

        private void Interrupt()
        {
            if (Mode == GameMode.Exploring) Enter(GameMode.Paused);
        }

        /// <summary>One key can be bound to several maps: only its first effect of the frame counts, even when it only opened a question.</summary>
        private bool Claim()
        {
            if (Time.frameCount == _handledFrame) return false;
            _handledFrame = Time.frameCount;
            return true;
        }

        private void Apply(GameMode previous, GameMode mode)
        {
            if (previous != mode) _handledFrame = Time.frameCount;
            bool exploring = mode == GameMode.Exploring;
            Time.timeScale = _modes.Contains(GameMode.Paused) || _modes.Contains(GameMode.Settings) ? 0f : 1f;
            _input.SetGameplayEnabled(exploring);
            _input.SetPanelKeysEnabled(mode != GameMode.Rebinding);
            Cursor.lockState = exploring ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !exploring;
            ModeChanged?.Invoke(previous, mode);
        }
    }
}
