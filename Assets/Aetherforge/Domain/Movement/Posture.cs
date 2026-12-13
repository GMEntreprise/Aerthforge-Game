using System;

namespace Aetherforge.Domain.Movement
{
    public enum Gait { SlowWalk, Walk, Run, Sprint }
    public enum Posture { Standing, Crouching }

    /// <summary>Turns crouch commands into a posture. Standing up waits for enough room overhead.</summary>
    public sealed class PostureState
    {
        private bool _held;
        private bool _latched;
        private bool _toggle;

        public Posture Current { get; private set; }

        /// <summary>The player wants to stand but something is in the way.</summary>
        public bool IsBlocked { get; private set; }

        public bool WantsCrouch => _toggle ? _latched : _held;

        public bool Toggle
        {
            get => _toggle;
            set
            {
                if (value && !_toggle) _latched = Current == Posture.Crouching;
                _toggle = value;
            }
        }

        public void Press()
        {
            _held = true;
            _latched = !_latched;
        }

        public void Release() => _held = false;

        public void RequestStand() => _latched = _held = false;

        public Posture Update(bool canStand)
        {
            IsBlocked = !WantsCrouch && Current == Posture.Crouching && !canStand;
            Current = WantsCrouch || IsBlocked ? Posture.Crouching : Posture.Standing;
            return Current;
        }
    }

    /// <summary>Capsule that shrinks from the top: the feet never move.</summary>
    public sealed class CapsuleShape
    {
        private readonly float _standing, _crouching, _feet;

        public CapsuleShape(float standingHeight, float crouchingHeight, float feetOffset)
        {
            if (!(crouchingHeight > 0f && crouchingHeight < standingHeight)) throw new ArgumentException("The crouched capsule must be shorter than the standing one.");
            _standing = standingHeight;
            _crouching = crouchingHeight;
            _feet = feetOffset;
        }

        public float Height(float crouch) => crouch >= 1f ? _crouching : _standing + (_crouching - _standing) * Math.Max(0f, crouch);
        public float Center(float crouch) => _feet + Height(crouch) / 2f;
    }
}
