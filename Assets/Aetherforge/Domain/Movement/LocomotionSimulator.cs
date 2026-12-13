using System;

namespace Aetherforge.Domain.Movement
{
    public readonly struct LocomotionStep
    {
        public readonly PlanarVector Horizontal;
        public readonly float VerticalDisplacement;
        public readonly bool Jumped;
        public readonly bool Landed;
        public readonly float ImpactSpeed;

        public LocomotionStep(PlanarVector horizontal, float vertical, bool jumped, bool landed, float impactSpeed)
        {
            Horizontal = horizontal;
            VerticalDisplacement = vertical;
            Jumped = jumped;
            Landed = landed;
            ImpactSpeed = impactSpeed;
        }
    }

    /// <summary>
    /// Sole owner of player velocity, grounded state and jump timers.
    /// Integration uses average velocity, so results do not depend on the frame rate.
    /// </summary>
    public sealed class LocomotionSimulator
    {
        private readonly MovementSettings _settings;
        private float _coyoteLeft;
        private float _jumpBufferLeft;
        private bool _jumpRequested;

        public LocomotionSimulator(MovementSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            var errors = settings.Validate();
            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors), nameof(settings));
        }

        public PlanarVector Velocity { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; }

        public void PressJump()
        {
            _jumpRequested = true;
            _jumpBufferLeft = _settings.JumpBufferTime;
        }

        /// <summary>Aligns the simulation with what the collision solver actually allowed.</summary>
        public void ApplyCollisions(PlanarVector actualVelocity, bool hitCeiling)
        {
            if (actualVelocity.Magnitude < Velocity.Magnitude) Velocity = actualVelocity;
            if (hitCeiling && VerticalVelocity > 0f) VerticalVelocity = 0f;
        }

        public void Reset()
        {
            Velocity = PlanarVector.Zero;
            VerticalVelocity = 0f;
            IsGrounded = false;
            _coyoteLeft = 0f;
            _jumpRequested = false;
        }

        public LocomotionStep Step(MovementIntent intent, bool touchingGround, float deltaTime)
        {
            if (!(deltaTime > 0f) || float.IsInfinity(deltaTime)) return default;

            // While rising, ground contact is the take-off surface, not a landing.
            bool grounded = touchingGround && VerticalVelocity <= 0f;
            bool landed = grounded && !IsGrounded;
            float impactSpeed = landed ? -VerticalVelocity : 0f;
            if (grounded) _coyoteLeft = _settings.CoyoteTime;

            bool jumped = _jumpRequested && _coyoteLeft > 0f;
            if (jumped)
            {
                VerticalVelocity = _settings.JumpVelocity;
                _jumpRequested = false;
                _coyoteLeft = 0f;
                grounded = false;
            }

            IsGrounded = grounded;
            PlanarVector horizontal = IntegrateHorizontal(intent, deltaTime);
            float vertical = IntegrateVertical(deltaTime);
            AdvanceTimers(deltaTime);
            return new LocomotionStep(horizontal, vertical, jumped, landed, impactSpeed);
        }

        private PlanarVector IntegrateHorizontal(MovementIntent intent, float deltaTime)
        {
            float speed = intent.Walk ? _settings.WalkSpeed : intent.Sprint ? _settings.SprintSpeed : _settings.RunSpeed;
            PlanarVector target = intent.Direction * speed;
            float rate = target.Magnitude >= Velocity.Magnitude ? _settings.GroundAcceleration : _settings.GroundDeceleration;
            if (!IsGrounded) rate *= _settings.AirControl;

            PlanarVector previous = Velocity;
            Velocity = previous.MoveTowards(target, rate * deltaTime);
            return (previous + Velocity) * (0.5f * deltaTime);
        }

        private float IntegrateVertical(float deltaTime)
        {
            if (IsGrounded)
            {
                VerticalVelocity = -_settings.GroundStickSpeed;
                return VerticalVelocity * deltaTime;
            }

            float previous = VerticalVelocity;
            VerticalVelocity = Math.Max(previous + _settings.Gravity * deltaTime, -_settings.MaxFallSpeed);
            return (previous + VerticalVelocity) * 0.5f * deltaTime;
        }

        private void AdvanceTimers(float deltaTime)
        {
            if (!IsGrounded) _coyoteLeft -= deltaTime;
            _jumpBufferLeft -= deltaTime;
            if (_jumpBufferLeft <= 0f) _jumpRequested = false;
        }
    }
}
