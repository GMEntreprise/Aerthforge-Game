using System;
using Aetherforge.Domain.Movement;

namespace Aetherforge.Domain.Creatures
{
    public enum LumelinPhase { Idle, Wander, ObservePlayer, ApproachCuriously, MoveAway, Rest }

    public readonly struct PlayerSense
    {
        public readonly float Distance, Speed, StillFor;
        public readonly bool Crouching;

        public PlayerSense(float distance, float speed, bool crouching, float stillFor)
        {
            Distance = distance;
            Speed = speed;
            Crouching = crouching;
            StillFor = stillFor;
        }
    }

    /// <summary>Temperament of the Lumelin: shy with runners, curious about patient visitors.</summary>
    public sealed class LumelinBrain
    {
        private const float MinimumStay = 1.2f;

        private readonly Random _random;
        private float _left, _elapsed, _wary;

        public LumelinBrain(Random random)
        {
            _random = random;
            Enter(LumelinPhase.Idle, 2f);
        }

        public LumelinPhase Phase { get; private set; }

        public void Step(float deltaTime, PlayerSense player, bool arrived)
        {
            _left -= deltaTime;
            _elapsed += deltaTime;
            _wary -= deltaTime;

            if (IsThreatened(player))
            {
                if (Phase != LumelinPhase.MoveAway) Enter(LumelinPhase.MoveAway, 4f);
                return;
            }
            // Everything except fear waits a moment, so that noisy input cannot make it flicker.
            if (_elapsed < MinimumStay) return;

            switch (Phase)
            {
                case LumelinPhase.MoveAway:
                    if (!arrived && _left > 0f) return;
                    _wary = 6f;
                    Enter(LumelinPhase.Idle, Between(1.5f, 3f));
                    break;
                case LumelinPhase.ObservePlayer:
                    if (player.Distance > 12f) Enter(LumelinPhase.Wander, 12f);
                    else if (player.Distance > 2.4f && (player.Crouching || player.StillFor > 3f) && player.Speed < 2f) Enter(LumelinPhase.ApproachCuriously, 8f);
                    else if (_left <= 0f) Enter(LumelinPhase.Wander, 12f);
                    break;
                case LumelinPhase.ApproachCuriously:
                    if (arrived || _left <= 0f || player.Distance < 2f || player.Speed > 2.5f) Enter(LumelinPhase.ObservePlayer, Between(6f, 12f));
                    break;
                default:
                    if (player.Distance < 9f && _wary <= 0f)
                    {
                        _wary = 15f;
                        Enter(LumelinPhase.ObservePlayer, Between(6f, 12f));
                    }
                    else if (Phase == LumelinPhase.Wander ? arrived || _left <= 0f : _left <= 0f) Continue();
                    break;
            }
        }

        private bool IsThreatened(PlayerSense player)
        {
            if (player.Distance < 1.1f && player.Speed > 0.5f) return true;
            if (player.Crouching) return false;
            return player.Speed > 5f ? player.Distance < 7.5f : player.Speed > 3.5f && player.Distance < 4f;
        }

        private void Continue()
        {
            if (Phase == LumelinPhase.Wander) Enter(_random.NextDouble() < 0.3 ? LumelinPhase.Rest : LumelinPhase.Idle, Between(3f, 8f));
            else Enter(LumelinPhase.Wander, 12f);
        }

        private void Enter(LumelinPhase phase, float duration)
        {
            Phase = phase;
            _left = duration;
            _elapsed = 0f;
        }

        private float Between(float low, float high) => low + (high - low) * (float)_random.NextDouble();
    }

    /// <summary>Bounded choice of a destination around a home point.</summary>
    public static class Territory
    {
        private const int Attempts = 16;

        public static bool TryPick(PlanarVector home, float radius, Random random, Func<PlanarVector, bool> isReachable, out PlanarVector destination)
        {
            for (int i = 0; i < Attempts; i++)
            {
                double angle = random.NextDouble() * Math.PI * 2, distance = radius * Math.Sqrt(random.NextDouble());
                destination = home + new PlanarVector((float)(Math.Cos(angle) * distance), (float)(Math.Sin(angle) * distance));
                if (isReachable(destination)) return true;
            }
            destination = home;
            return false;
        }
    }
}
