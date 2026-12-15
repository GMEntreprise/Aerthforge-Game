using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Flow
{
    public enum GameMode { Exploring, Inventory, Character, Journal, Dialogue, Paused, Settings, Rebinding, Map, Welcome }

    /// <summary>Nested control contexts. Leaving one always restores the one underneath.</summary>
    public sealed class ModeStack
    {
        private readonly Stack<GameMode> _modes = new Stack<GameMode>();

        public GameMode Current => _modes.Count == 0 ? GameMode.Exploring : _modes.Peek();

        /// <summary>Previous mode, then new mode.</summary>
        public event Action<GameMode, GameMode> Changed;

        public bool Contains(GameMode mode) => _modes.Contains(mode);

        public bool Push(GameMode mode)
        {
            GameMode previous = Current;
            if (!CanEnter(previous, mode)) return false;
            if (IsPanel(previous) && IsPanel(mode)) _modes.Pop();
            _modes.Push(mode);
            Changed?.Invoke(previous, mode);
            return true;
        }

        public bool Pop()
        {
            if (_modes.Count == 0) return false;
            GameMode previous = _modes.Pop();
            Changed?.Invoke(previous, Current);
            return true;
        }

        public static bool IsPanel(GameMode mode) => mode == GameMode.Inventory || mode == GameMode.Character || mode == GameMode.Journal || mode == GameMode.Map;

        private static bool CanEnter(GameMode from, GameMode to)
        {
            if (from == to) return false;
            switch (to)
            {
                case GameMode.Exploring: return false;
                case GameMode.Rebinding: return from == GameMode.Settings;
                case GameMode.Settings: return from == GameMode.Paused || IsPanel(from);
                case GameMode.Inventory:
                case GameMode.Character:
                case GameMode.Journal:
                case GameMode.Map: return from == GameMode.Exploring || IsPanel(from);
                default: return from == GameMode.Exploring;
            }
        }
    }
}
