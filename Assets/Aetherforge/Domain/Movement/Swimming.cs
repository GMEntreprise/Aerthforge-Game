using System;

namespace Aetherforge.Domain.Movement
{
    public enum SwimMode { Land, Wading, Surface, Under }

    /// <summary>What the body knows of the water around it, heights in metres.</summary>
    public struct SwimInput
    {
        /// <summary>Soles of the feet, the bottom under the body, and the water's surface.</summary>
        public float Feet, Floor, Surface;
        /// <summary>The crouch key held (dives in deep water), the jump key held (rises).</summary>
        public bool DiveHeld, RiseHeld;
    }

    /// <summary>
    /// Swimming (phase 1.6C): wading where the bottom is within reach, floating with the head out where it is not,
    /// diving while the crouch key is held where it is deep enough, coming back up when it is released or the jump key
    /// is held, and a breath that runs out under water and forces the way up. Thresholds differ for entering and leaving,
    /// so the mode never flickers at the edge. The motor applies the vertical speed; this decides it.
    /// </summary>
    public sealed class SwimState
    {
        public const float EnterDepth = 1.35f, LeaveDepth = 1.0f, DiveDepth = 2.0f;
        /// <summary>Feet below the surface while floating: the chest at the water line, the mouth above it.</summary>
        public const float FloatDepth = 1.35f, MouthHeight = 1.6f;
        public const float BreathSeconds = 20f, RecoverSeconds = 3f;
        public const float DiveSpeed = 1f, RiseSpeed = 1.2f, Drift = 0.3f;

        public SwimMode Mode { get; private set; } = SwimMode.Land;
        public float VerticalSpeed { get; private set; }
        /// <summary>1 full lungs, 0 none left.</summary>
        public float Breath { get; private set; } = 1f;
        /// <summary>Why the last dive was refused (text key), or null.</summary>
        public string Refusal { get; private set; }
        public bool IsSwimming => Mode == SwimMode.Surface || Mode == SwimMode.Under;
        /// <summary>In the water the crouch key dives; on land it crouches.</summary>
        public bool TakesCrouchKey => IsSwimming;

        public bool MouthUnder(float feet, float surface) => feet + MouthHeight < surface;

        public void Step(SwimInput input, float deltaTime)
        {
            float depth = input.Surface - input.Floor;
            Refusal = null;
            if (depth <= 0.02f) Mode = SwimMode.Land;
            else if (IsSwimming) { if (depth < LeaveDepth) Mode = SwimMode.Wading; }
            else Mode = depth >= EnterDepth ? SwimMode.Surface : SwimMode.Wading;

            bool under = MouthUnder(input.Feet, input.Surface);
            Breath = under ? Math.Max(0f, Breath - deltaTime / BreathSeconds) : Math.Min(1f, Breath + deltaTime / RecoverSeconds);

            if (!IsSwimming)
            {
                VerticalSpeed = 0f;
                if (input.DiveHeld && Mode == SwimMode.Wading) Refusal = "swim.too_shallow";
                return;
            }

            float floating = input.Surface - FloatDepth;
            if (Breath <= 0f)
            {
                // Out of breath: up, whatever the keys say.
                Mode = SwimMode.Under;
                VerticalSpeed = input.Feet < floating ? RiseSpeed : 0f;
                if (input.Feet >= floating) Mode = SwimMode.Surface;
                return;
            }
            if (input.DiveHeld && !input.RiseHeld)
            {
                if (depth < DiveDepth)
                {
                    Refusal = "swim.too_shallow";
                    Float(input, floating);
                    return;
                }
                Mode = SwimMode.Under;
                VerticalSpeed = input.Feet > input.Floor + 0.15f ? -DiveSpeed : 0f;
                return;
            }
            if (Mode == SwimMode.Under)
            {
                VerticalSpeed = input.RiseHeld ? RiseSpeed : Drift;
                if (input.Feet >= floating - 0.02f) Mode = SwimMode.Surface;
                return;
            }
            Float(input, floating);
        }

        private void Float(SwimInput input, float floating)
        {
            Mode = SwimMode.Surface;
            VerticalSpeed = Math.Max(-RiseSpeed, Math.Min(RiseSpeed, (floating - input.Feet) * 2f));
        }
    }
}
