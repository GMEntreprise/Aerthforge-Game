using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Movement;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aetherforge.Character
{
    /// <summary>The only component that reads named input actions.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputAction _move, _look, _zoom, _jump, _sprint, _crouch, _interact, _inventory, _character, _journal, _pause, _toggleWalk, _autoWalk, _secondary, _rotate, _greet, _map, _gestureWheel;
        private readonly List<(InputAction action, Action<InputAction.CallbackContext> handler)> _handlers = new List<(InputAction, Action<InputAction.CallbackContext>)>();
        private InputAction _cancel, _nextTab, _previousTab;
        private InputActionMap _ui;
        private InputActionAsset _actions;
        private GameSettings _settings;
        private bool _sprintLatched;

        public event Action JumpPressed, InteractPressed, InventoryPressed, CharacterPressed, JournalPressed, PausePressed, CancelPressed, NextTabPressed, PreviousTabPressed;
        public event Action CrouchPressed, CrouchReleased, SprintPressed;
        public event Action SecondaryPressed, RotatePressed, GreetPressed, MapPressed;
        public event Action DeviceChanged;
        /// <summary>The gesture wheel is held open (V, or a long press of the left trigger), then released.</summary>
        public event Action GestureWheelOpened, GestureWheelClosed;

        /// <summary>While the gesture wheel is open, the look input aims at the wheel instead of turning the camera.</summary>
        public bool LookBlocked { get; set; }

        public bool GameplayEnabled { get; private set; }
        public bool IsGamepad { get; private set; }
        public bool WalkToggled { get; private set; }
        public bool AutoWalking { get; private set; }
        public bool Sprint { get; private set; }
        public float Zoom => _zoom.ReadValue<float>();

        public Vector2 Move
        {
            get
            {
                Vector2 value = _move.ReadValue<Vector2>();
                if (_move.activeControl?.device is Gamepad) value = WithoutDeadZone(value, _settings[SettingId.DeadZone]);
                return AutoWalking ? new Vector2(value.x, 1f) : value;
            }
        }

        public Gait Gait => Sprint ? Gait.Sprint : WalkToggled || AutoWalking ? Gait.SlowWalk : _settings.IsOn(SettingId.WalkByDefault) ? Gait.Walk : Gait.Run;

        /// <summary>Mouse motion is a per-frame distance; the stick is a rate.</summary>
        /// <summary>The interact control is held down, for actions that last (reeling a fish).</summary>
        public bool InteractHeld => GameplayEnabled && _interact.IsPressed();
        /// <summary>Held keys for swimming (phase 1.6C): the crouch key dives, the jump key rises. Remapped like the rest.</summary>
        public bool CrouchHeld => GameplayEnabled && _crouch.IsPressed();
        public bool JumpHeld => GameplayEnabled && _jump.IsPressed();

        public Vector2 Look => LookBlocked ? Vector2.zero : RawLook;

        /// <summary>The look input as it is, for the gesture wheel.</summary>
        public Vector2 RawLook
        {
            get
            {
                Vector2 value = _look.ReadValue<Vector2>();
                return LookIsRate ? WithoutDeadZone(value, _settings[SettingId.DeadZone]) : value;
            }
        }

        public bool LookIsRate => _look.activeControl?.device is Gamepad;

        /// <summary>Display name of the primary binding for the device currently in use.</summary>
        public string BindingOf(string actionName)
        {
            InputAction action = _actions.FindActionMap("Gameplay", true).FindAction(actionName, true);
            string group = IsGamepad ? InputBindings.Gamepad : InputBindings.Keyboard;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].isPartOfComposite) continue;
                InputBinding device = action.bindings[i].isComposite ? action.bindings[i + 1] : action.bindings[i];
                if (device.groups != null && device.groups.Contains(group)) return action.GetBindingDisplayString(i);
            }
            throw new InvalidOperationException(actionName + " has no binding for " + group);
        }

        private void Awake()
        {
            _actions = GameContext.Current.Controls.Actions;
            _settings = GameContext.Current.Settings;
            InputActionMap gameplay = _actions.FindActionMap("Gameplay", true);
            _ui = _actions.FindActionMap("UI", true);
            _move = gameplay.FindAction("Move", true);
            _look = gameplay.FindAction("Look", true);
            _zoom = gameplay.FindAction("Zoom", true);
            _jump = gameplay.FindAction("Jump", true);
            _sprint = gameplay.FindAction("Sprint", true);
            _crouch = gameplay.FindAction("Crouch", true);
            _interact = gameplay.FindAction("Interact", true);
            _inventory = gameplay.FindAction("Inventory", true);
            _character = gameplay.FindAction("Character", true);
            _journal = gameplay.FindAction("QuestJournal", true);
            _pause = gameplay.FindAction("Pause", true);
            _toggleWalk = gameplay.FindAction("ToggleWalk", true);
            _autoWalk = gameplay.FindAction("AutoWalk", true);
            _secondary = gameplay.FindAction("Secondary", true);
            _rotate = gameplay.FindAction("Rotate", true);
            _greet = gameplay.FindAction("Greet", true);
            _map = gameplay.FindAction("Map", true);
            _gestureWheel = gameplay.FindAction("GestureWheel", true);
            _cancel = _ui.FindAction("Cancel", true);
            _nextTab = _ui.FindAction("NextTab", true);
            _previousTab = _ui.FindAction("PreviousTab", true);

            // The actions outlive the scene: every subscription has to be undone with it.
            Listen(_jump, () => JumpPressed?.Invoke());
            Listen(_interact, () => InteractPressed?.Invoke());
            Listen(_crouch, () => CrouchPressed?.Invoke());
            Listen(_sprint, OnSprint);
            Listen(_toggleWalk, () => WalkToggled = !WalkToggled);
            Listen(_autoWalk, () => AutoWalking = !AutoWalking);
            Listen(_secondary, () => SecondaryPressed?.Invoke());
            Listen(_rotate, () => RotatePressed?.Invoke());
            Listen(_greet, () => GreetPressed?.Invoke());
            Listen(_map, () => MapPressed?.Invoke());
            Listen(_inventory, () => InventoryPressed?.Invoke());
            Listen(_character, () => CharacterPressed?.Invoke());
            Listen(_journal, () => JournalPressed?.Invoke());
            Listen(_pause, () => PausePressed?.Invoke());
            Listen(_cancel, () => CancelPressed?.Invoke());
            Listen(_nextTab, () => NextTabPressed?.Invoke());
            Listen(_previousTab, () => PreviousTabPressed?.Invoke());
            _crouch.canceled += OnCrouchReleased;
            Listen(_gestureWheel, () => GestureWheelOpened?.Invoke());
            _gestureWheel.canceled += OnGestureWheelReleased;
        }

        private void OnGestureWheelReleased(InputAction.CallbackContext context) => GestureWheelClosed?.Invoke();

        private void OnDestroy()
        {
            foreach ((InputAction action, Action<InputAction.CallbackContext> handler) in _handlers) action.performed -= handler;
            _crouch.canceled -= OnCrouchReleased;
            _gestureWheel.canceled -= OnGestureWheelReleased;
        }

        private void Listen(InputAction action, Action respond)
        {
            void Handler(InputAction.CallbackContext context) => respond();
            action.performed += Handler;
            _handlers.Add((action, Handler));
        }

        private void OnCrouchReleased(InputAction.CallbackContext context)
        {
            if (GameplayEnabled) CrouchReleased?.Invoke();
        }

        private void OnEnable()
        {
            InputSystem.onActionChange += OnActionChange;
            SetGameplayEnabled(true);
            SetPanelKeysEnabled(true);
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
            _actions.Disable();
        }

        private void Update()
        {
            Vector2 raw = _move.ReadValue<Vector2>();
            if (AutoWalking && raw.y < -0.4f) AutoWalking = false;
            if (_sprintLatched && raw.magnitude < 0.1f && !AutoWalking) _sprintLatched = false;
            Sprint = _settings.IsOn(SettingId.SprintToggle) ? _sprintLatched : _sprint.IsPressed();
        }

        public void SetGameplayEnabled(bool value)
        {
            GameplayEnabled = value;
            foreach (InputAction action in new[] { _move, _look, _zoom, _jump, _sprint, _crouch, _interact, _toggleWalk, _autoWalk, _secondary, _rotate, _greet, _gestureWheel }) Enable(action, value);
            if (value)
            {
                _ui.Disable();
                // Opening a menu keeps the posture; a button let go meanwhile counts once the menu closes.
                if (!_crouch.controls.Any(c => c.IsPressed())) CrouchReleased?.Invoke();
            }
            else
            {
                _ui.Enable();
                AutoWalking = _sprintLatched = Sprint = false;
            }
        }

        /// <summary>These keys also close their own panel, so they stay active while one is open.</summary>
        public void SetPanelKeysEnabled(bool value)
        {
            foreach (InputAction action in new[] { _inventory, _character, _journal, _pause, _map }) Enable(action, value);
        }

        private static void Enable(InputAction action, bool value)
        {
            if (value) action.Enable();
            else action.Disable();
        }

        private void OnSprint()
        {
            _sprintLatched = !_sprintLatched;
            SprintPressed?.Invoke();
        }

        private static Vector2 WithoutDeadZone(Vector2 value, float zone)
        {
            float magnitude = value.magnitude;
            return magnitude <= zone ? Vector2.zero : value / magnitude * Mathf.Clamp01((magnitude - zone) / (1f - zone));
        }

        private void OnActionChange(object source, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(source is InputAction action)) return;
            if (action.actionMap?.asset != _actions || action.activeControl == null) return;
            bool gamepad = action.activeControl.device is Gamepad;
            if (gamepad == IsGamepad) return;
            IsGamepad = gamepad;
            DeviceChanged?.Invoke();
        }
    }
}
