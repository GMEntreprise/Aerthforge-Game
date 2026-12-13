using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Movement
{
    /// <summary>Tunable locomotion values, in metres and seconds. Authored through PlayerMovementConfig.</summary>
    [Serializable]
    public sealed class MovementSettings
    {
        public float SlowWalkSpeed = 1.4f;
        public float WalkSpeed = 2.2f;
        public float RunSpeed = 4.5f;
        public float SprintSpeed = 6.5f;
        public float CrouchSpeed = 1.6f;
        public float GroundAcceleration = 22f;
        public float GroundDeceleration = 28f;
        public float AirControl = 0.35f;
        public float JumpHeight = 1.15f;
        public float Gravity = -22f;
        public float MaxFallSpeed = 30f;
        public float CoyoteTime = 0.10f;
        public float JumpBufferTime = 0.12f;
        public float GroundStickSpeed = 2f;

        public float JumpVelocity => (float)Math.Sqrt(2f * -Gravity * JumpHeight);

        /// <summary>Crouching caps every gait: sprinting crouched does not exist.</summary>
        public float SpeedOf(Gait gait, Posture posture)
        {
            float speed = gait == Gait.SlowWalk ? SlowWalkSpeed : gait == Gait.Walk ? WalkSpeed : gait == Gait.Sprint ? SprintSpeed : RunSpeed;
            return posture == Posture.Crouching ? Math.Min(speed, CrouchSpeed) : speed;
        }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            Positive(errors, nameof(SlowWalkSpeed), SlowWalkSpeed);
            Positive(errors, nameof(CrouchSpeed), CrouchSpeed);
            Positive(errors, nameof(WalkSpeed), WalkSpeed);
            Positive(errors, nameof(RunSpeed), RunSpeed);
            Positive(errors, nameof(SprintSpeed), SprintSpeed);
            Positive(errors, nameof(GroundAcceleration), GroundAcceleration);
            Positive(errors, nameof(GroundDeceleration), GroundDeceleration);
            Positive(errors, nameof(JumpHeight), JumpHeight);
            Positive(errors, nameof(MaxFallSpeed), MaxFallSpeed);
            if (!(Gravity < 0f) || float.IsInfinity(Gravity)) errors.Add("Gravity must be negative and finite.");
            if (!(AirControl >= 0f && AirControl <= 1f)) errors.Add("AirControl must be between 0 and 1.");
            if (!(CoyoteTime >= 0f && CoyoteTime <= 1f)) errors.Add("CoyoteTime must be between 0 and 1 second.");
            if (!(JumpBufferTime >= 0f && JumpBufferTime <= 1f)) errors.Add("JumpBufferTime must be between 0 and 1 second.");
            if (!(GroundStickSpeed >= 0f && GroundStickSpeed <= 20f)) errors.Add("GroundStickSpeed must be between 0 and 20.");
            if (!(SlowWalkSpeed <= WalkSpeed && WalkSpeed <= RunSpeed && RunSpeed <= SprintSpeed)) errors.Add("Speeds must satisfy slow walk <= walk <= run <= sprint.");
            return errors;
        }

        private static void Positive(List<string> errors, string name, float value)
        {
            if (!(value > 0f) || float.IsInfinity(value)) errors.Add(name + " must be positive and finite.");
        }
    }
}
