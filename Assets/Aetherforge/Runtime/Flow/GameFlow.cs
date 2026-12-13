using System;
using Aetherforge.Character;
using UnityEngine;

namespace Aetherforge.Flow
{
    public enum GameMode { Exploring, Inventory, Paused }

    /// <summary>Sole owner of the current mode, time scale and cursor.</summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;

        public event Action<GameMode> ModeChanged;
        public GameMode Mode { get; private set; }

        private void OnEnable()
        {
            _input.InventoryPressed += ToggleInventory;
            _input.PausePressed += OnPausePressed;
            _input.CancelPressed += Resume;
        }

        private void Start() => Apply(GameMode.Exploring);

        private void OnDisable()
        {
            _input.InventoryPressed -= ToggleInventory;
            _input.PausePressed -= OnPausePressed;
            _input.CancelPressed -= Resume;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Resume() => Change(GameMode.Exploring);

        public void ToggleInventory()
        {
            if (Mode == GameMode.Paused) return;
            Change(Mode == GameMode.Inventory ? GameMode.Exploring : GameMode.Inventory);
        }

        private void OnPausePressed() => Change(Mode == GameMode.Exploring ? GameMode.Paused : GameMode.Exploring);

        private void Change(GameMode mode)
        {
            if (mode != Mode) Apply(mode);
        }

        private void Apply(GameMode mode)
        {
            Mode = mode;
            bool exploring = mode == GameMode.Exploring;
            Time.timeScale = mode == GameMode.Paused ? 0f : 1f;
            _input.SetGameplayEnabled(exploring);
            Cursor.lockState = exploring ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !exploring;
            ModeChanged?.Invoke(mode);
        }
    }
}
