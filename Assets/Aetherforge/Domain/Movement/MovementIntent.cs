namespace Aetherforge.Domain.Movement
{
    /// <summary>World-space movement request. Direction is always finite with a magnitude of at most one.</summary>
    public readonly struct MovementIntent
    {
        public static readonly MovementIntent None = new MovementIntent(PlanarVector.Zero);

        public readonly PlanarVector Direction;
        public readonly bool Walk;
        public readonly bool Sprint;

        public MovementIntent(PlanarVector direction, bool walk = false, bool sprint = false)
        {
            Direction = Sanitize(direction);
            Walk = walk;
            Sprint = sprint;
        }

        private static PlanarVector Sanitize(PlanarVector value)
        {
            if (!IsFinite(value.X) || !IsFinite(value.Z)) return PlanarVector.Zero;
            float magnitude = value.Magnitude;
            return magnitude > 1f ? value * (1f / magnitude) : value;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
