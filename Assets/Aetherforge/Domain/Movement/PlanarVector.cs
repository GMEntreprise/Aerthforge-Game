using System;

namespace Aetherforge.Domain.Movement
{
    /// <summary>Horizontal vector on the ground plane, independent from the engine.</summary>
    public readonly struct PlanarVector
    {
        public static readonly PlanarVector Zero = new PlanarVector(0f, 0f);

        public readonly float X;
        public readonly float Z;

        public PlanarVector(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float Magnitude => (float)Math.Sqrt(X * X + Z * Z);

        public static PlanarVector operator +(PlanarVector a, PlanarVector b) => new PlanarVector(a.X + b.X, a.Z + b.Z);
        public static PlanarVector operator -(PlanarVector a, PlanarVector b) => new PlanarVector(a.X - b.X, a.Z - b.Z);
        public static PlanarVector operator *(PlanarVector a, float s) => new PlanarVector(a.X * s, a.Z * s);

        public PlanarVector MoveTowards(PlanarVector target, float maxDelta)
        {
            PlanarVector delta = target - this;
            float distance = delta.Magnitude;
            return distance <= maxDelta || distance == 0f ? target : this + delta * (maxDelta / distance);
        }
    }
}
