using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Activities
{
    /// <summary>The social gestures of the wheel (phase 2.8.3), in the order they sit round it, clockwise from the top.</summary>
    public enum Gesture { Wave, Thank, Nod, Refuse, Point, Clap, Stretch, Kneel, Pray, Contemplate, Call }

    /// <summary>What the player is doing, as far as starting a gesture is concerned.</summary>
    [Flags]
    public enum PlayerBusy
    {
        None = 0,
        Carrying = 1,
        Fishing = 2,
        Seated = 4,
        Interacting = 8,
        Airborne = 16,
        Menu = 32,
        Swimming = 64
    }

    public static class GestureRules
    {
        /// <summary>A gesture needs free hands and solid ground; menus and other actions come first.</summary>
        public static bool CanStart(Gesture gesture, PlayerBusy busy)
        {
            if ((busy & (PlayerBusy.Menu | PlayerBusy.Interacting | PlayerBusy.Airborne | PlayerBusy.Swimming | PlayerBusy.Fishing)) != 0) return false;
            // Seated, only gestures of the head and the hands; carrying, nothing that needs the hands.
            if ((busy & PlayerBusy.Seated) != 0) return gesture == Gesture.Wave || gesture == Gesture.Nod || gesture == Gesture.Refuse || gesture == Gesture.Clap;
            if ((busy & PlayerBusy.Carrying) != 0) return gesture == Gesture.Nod || gesture == Gesture.Refuse || gesture == Gesture.Contemplate;
            return true;
        }
    }

    /// <summary>
    /// The radial selector: the pointer or stick direction picks the sector under it; too small a push picks nothing,
    /// so that opening and closing the wheel without aiming cancels.
    /// </summary>
    public sealed class GestureWheel
    {
        private readonly Gesture[] _items;
        private float _x, _y;

        public GestureWheel(IReadOnlyList<Gesture> items)
        {
            _items = new Gesture[items.Count];
            for (int i = 0; i < items.Count; i++) _items[i] = items[i];
        }

        public static readonly Gesture[] All = (Gesture[])Enum.GetValues(typeof(Gesture));

        public const float DeadZone = 0.35f;
        public IReadOnlyList<Gesture> Items => _items;
        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
            _x = _y = 0f;
        }

        /// <summary>Mouse motion accumulates, kept within the unit circle; a stick sets the direction directly.</summary>
        public void Aim(float dx, float dy, bool absolute)
        {
            if (!IsOpen) return;
            if (absolute)
            {
                _x = dx;
                _y = dy;
            }
            else
            {
                _x += dx;
                _y += dy;
            }
            float length = (float)Math.Sqrt(_x * _x + _y * _y);
            if (length > 1f)
            {
                _x /= length;
                _y /= length;
            }
        }

        /// <summary>The sector under the aim, or null in the dead zone.</summary>
        public Gesture? Highlighted
        {
            get
            {
                if (!IsOpen || Math.Sqrt(_x * _x + _y * _y) < DeadZone) return null;
                // Clockwise from the top (0, 1).
                double angle = Math.Atan2(_x, _y);
                if (angle < 0) angle += 2 * Math.PI;
                double sector = 2 * Math.PI / _items.Length;
                int index = (int)Math.Floor((angle + sector / 2) / sector) % _items.Length;
                return _items[index];
            }
        }

        /// <summary>Closes the wheel and returns the chosen gesture, if any.</summary>
        public Gesture? Close()
        {
            Gesture? chosen = Highlighted;
            IsOpen = false;
            _x = _y = 0f;
            return chosen;
        }

        public void Cancel()
        {
            IsOpen = false;
            _x = _y = 0f;
        }
    }
}
