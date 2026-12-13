using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aetherforge.Character
{
    /// <summary>The only component that reads named input actions.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private const string KeyboardGroup = "KeyboardMouse";
        private const string GamepadGroup = "Gamepad";

        [SerializeField] private InputActionAsset _actions;

        private InputAction _move, _look, _zoom, _jump, _sprint, _interact, _inventory, _pause, _toggleWalk, _cancel;
        private InputActionMap _ui;

        public event Action JumpPressed;
        public event Action InteractPressed;
        public event Action InventoryPressed;
        public event Action PausePressed;
        public event Action CancelPressed;
        public event Action DeviceChanged;

        public bool GameplayEnabled { get; private set; }
        public bool IsGamepad { get; private set; }
        public bool WalkToggled { get; private set; }
        public Vector2 Move => _move.ReadValue<Vector2>();
        public bool Sprint => _sprint.IsPressed();
        public float Zoom => _zoom.ReadValue<float>();

        /// <summary>Mouse motion is a per-frame distance; the stick is a rate.</summary>
        public Vector2 Look => _look.ReadValue<Vector2>();
        public bool LookIsRate => _look.activeControl?.device is Gamepad;

        /// <summary>Display name of the primary binding for the device currently in use.</summary>
        public string BindingOf(string actionName)
        {
            InputAction action = _actions.FindActionMap("Gameplay", true).FindAction(actionName, true);
            string group = IsGamepad ? GamepadGroup : KeyboardGroup;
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
            InputActionMap gameplay = _actions.FindActionMap("Gameplay", true);
            _ui = _actions.FindActionMap("UI", true);
            _move = gameplay.FindAction("Move", true);
            _look = gameplay.FindAction("Look", true);
            _zoom = gameplay.FindAction("Zoom", true);
            _jump = gameplay.FindAction("Jump", true);
            _sprint = gameplay.FindAction("Sprint", true);
            _interact = gameplay.FindAction("Interact", true);
            _inventory = gameplay.FindAction("Inventory", true);
            _pause = gameplay.FindAction("Pause", true);
            _toggleWalk = gameplay.FindAction("ToggleWalk", true);
            _cancel = _ui.FindAction("Cancel", true);
        }

        private void OnEnable()
        {
            _jump.performed += OnJump;
            _interact.performed += OnInteract;
            _inventory.performed += OnInventory;
            _pause.performed += OnPause;
            _toggleWalk.performed += OnToggleWalk;
            _cancel.performed += OnCancel;
            InputSystem.onActionChange += OnActionChange;
            _inventory.Enable();
            _pause.Enable();
            SetGameplayEnabled(true);
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
            _jump.performed -= OnJump;
            _interact.performed -= OnInteract;
            _inventory.performed -= OnInventory;
            _pause.performed -= OnPause;
            _toggleWalk.performed -= OnToggleWalk;
            _cancel.performed -= OnCancel;
            _actions.Disable();
        }

        /// <summary>Inventory and Pause stay active so that they can also close their own panel.</summary>
        public void SetGameplayEnabled(bool value)
        {
            GameplayEnabled = value;
            foreach (InputAction action in new[] { _move, _look, _zoom, _jump, _sprint, _interact, _toggleWalk })
            {
                if (value) action.Enable();
                else action.Disable();
            }
            if (value) _ui.Disable();
            else _ui.Enable();
        }

        private void OnJump(InputAction.CallbackContext _) => JumpPressed?.Invoke();
        private void OnInteract(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        private void OnInventory(InputAction.CallbackContext _) => InventoryPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnCancel(InputAction.CallbackContext _) => CancelPressed?.Invoke();
        private void OnToggleWalk(InputAction.CallbackContext _) => WalkToggled = !WalkToggled;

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
