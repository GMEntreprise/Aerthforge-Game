using System;

namespace Aetherforge.Domain.Creatures
{
    public enum GuardianPhase { Idle, WalkToPoint, ObserveEnvironment, GreetPlayer, Dialogue, ReturnToRoutine }

    /// <summary>Daily routine of a villager. Walking is done elsewhere; this only decides what comes next.</summary>
    public sealed class GuardianRoutine
    {
        private const float GreetDistance = 4.5f, CompanyDistance = 2.8f, ForgetDistance = 7f, GreetCooldown = 75f, MaxWalk = 30f;

        private readonly int _waypoints;
        private readonly Random _random;
        private float _left, _cooldown;
        private bool _greetedThisVisit;

        public GuardianRoutine(int waypoints, Random random)
        {
            if (waypoints < 1) throw new ArgumentException("A routine needs at least one point.", nameof(waypoints));
            _waypoints = waypoints;
            _random = random;
            Enter(GuardianPhase.Idle, 2f);
        }

        public GuardianPhase Phase { get; private set; }
        public int Waypoint { get; private set; }

        public void BeginDialogue() => Enter(GuardianPhase.Dialogue, 0f);

        public void EndDialogue()
        {
            if (Phase != GuardianPhase.Dialogue) return;
            _cooldown = GreetCooldown;
            Enter(GuardianPhase.ReturnToRoutine, 1.5f);
        }

        public void Step(float deltaTime, float playerDistance, bool arrived)
        {
            if (Phase == GuardianPhase.Dialogue) return;
            _left -= deltaTime;
            _cooldown -= deltaTime;
            if (playerDistance > ForgetDistance) _greetedThisVisit = false;

            if (Phase == GuardianPhase.GreetPlayer)
            {
                if (_left <= 0f || playerDistance > ForgetDistance) Enter(GuardianPhase.ReturnToRoutine, 1f);
                return;
            }
            if (!_greetedThisVisit && playerDistance < GreetDistance && _cooldown <= 0f)
            {
                _greetedThisVisit = true;
                _cooldown = GreetCooldown;
                Enter(GuardianPhase.GreetPlayer, 6f);
                return;
            }
            // Walking away from someone who comes to talk would be rude, and would take the prompt with her.
            if (playerDistance < CompanyDistance)
            {
                if (Phase == GuardianPhase.WalkToPoint) Enter(GuardianPhase.Idle, 2f);
                _left = Math.Max(_left, 1f);
                return;
            }
            switch (Phase)
            {
                case GuardianPhase.WalkToPoint when arrived || _left <= 0f:
                    Enter(GuardianPhase.ObserveEnvironment, Between(5f, 10f));
                    break;
                case GuardianPhase.ObserveEnvironment when _left <= 0f:
                    Enter(GuardianPhase.Idle, Between(3f, 6f));
                    break;
                case GuardianPhase.Idle when _left <= 0f:
                    Waypoint = (Waypoint + 1) % _waypoints;
                    Enter(GuardianPhase.WalkToPoint, MaxWalk);
                    break;
                case GuardianPhase.ReturnToRoutine when _left <= 0f:
                    Enter(GuardianPhase.WalkToPoint, MaxWalk);
                    break;
            }
        }

        private void Enter(GuardianPhase phase, float duration)
        {
            Phase = phase;
            _left = duration;
        }

        private float Between(float low, float high) => low + (high - low) * (float)_random.NextDouble();
    }
}
