using System;
using Aetherforge.Domain.Movement;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class LocomotionTests
    {
        private const float Dt = 1f / 60f;
        private MovementSettings _settings;
        private LocomotionSimulator _sim;

        [SetUp]
        public void SetUp()
        {
            _settings = new MovementSettings();
            _sim = new LocomotionSimulator(_settings);
            _sim.Step(MovementIntent.None, true, Dt);
        }

        private void Run(MovementIntent intent, float seconds, bool grounded = true, float dt = Dt)
        {
            int steps = (int)Math.Round(seconds / dt);
            for (int i = 0; i < steps; i++) _sim.Step(intent, grounded, dt);
        }

        [Test]
        public void ZeroInputProducesNoHorizontalMovement()
        {
            Run(MovementIntent.None, 1f);
            Assert.That(_sim.Velocity.Magnitude, Is.Zero);
        }

        [Test]
        public void DiagonalInputDoesNotExceedMaximumSpeed()
        {
            Run(new MovementIntent(new PlanarVector(1f, 1f)), 2f);
            Assert.That(_sim.Velocity.Magnitude, Is.EqualTo(_settings.RunSpeed).Within(1e-3f));
        }

        [Test]
        public void AnalogInputPreservesMagnitude()
        {
            Run(new MovementIntent(new PlanarVector(0.5f, 0f)), 2f);
            Assert.That(_sim.Velocity.Magnitude, Is.EqualTo(_settings.RunSpeed * 0.5f).Within(1e-3f));
        }

        [Test]
        public void SprintAndWalkUseConfiguredSpeeds()
        {
            Run(new MovementIntent(new PlanarVector(0f, 1f), sprint: true), 2f);
            Assert.That(_sim.Velocity.Magnitude, Is.EqualTo(_settings.SprintSpeed).Within(1e-3f));
            Run(new MovementIntent(new PlanarVector(0f, 1f), walk: true), 2f);
            Assert.That(_sim.Velocity.Magnitude, Is.EqualTo(_settings.WalkSpeed).Within(1e-3f));
        }

        [Test]
        public void AccelerationRespectsConfiguredMaximum()
        {
            _sim.Step(new MovementIntent(new PlanarVector(0f, 1f)), true, Dt);
            Assert.That(_sim.Velocity.Magnitude, Is.EqualTo(_settings.GroundAcceleration * Dt).Within(1e-4f));
        }

        [Test]
        public void DecelerationReachesZero()
        {
            Run(new MovementIntent(new PlanarVector(0f, 1f), sprint: true), 1f);
            Run(MovementIntent.None, _settings.SprintSpeed / _settings.GroundDeceleration + 2 * Dt);
            Assert.That(_sim.Velocity.Magnitude, Is.Zero);
        }

        [Test]
        public void BufferedJumpFiresOnLandingInsideTheWindow()
        {
            Run(MovementIntent.None, 0.5f, grounded: false);
            _sim.PressJump();
            Run(MovementIntent.None, 0.08f, grounded: false);
            Assert.That(_sim.Step(MovementIntent.None, true, Dt).Jumped, Is.True);
        }

        [Test]
        public void JumpBufferExpires()
        {
            Run(MovementIntent.None, 0.5f, grounded: false);
            _sim.PressJump();
            Run(MovementIntent.None, 0.2f, grounded: false);
            Assert.That(_sim.Step(MovementIntent.None, true, Dt).Jumped, Is.False);
        }

        [Test]
        public void CoyoteTimeAllowsALateJumpThenExpires()
        {
            Run(MovementIntent.None, 0.05f, grounded: false);
            _sim.PressJump();
            Assert.That(_sim.Step(MovementIntent.None, false, Dt).Jumped, Is.True);

            _sim = new LocomotionSimulator(_settings);
            _sim.Step(MovementIntent.None, true, Dt);
            Run(MovementIntent.None, 0.15f, grounded: false);
            _sim.PressJump();
            Assert.That(_sim.Step(MovementIntent.None, false, Dt).Jumped, Is.False);
        }

        [Test]
        public void JumpCannotTriggerTwiceWithoutLanding()
        {
            _sim.PressJump();
            Assert.That(_sim.Step(MovementIntent.None, true, Dt).Jumped, Is.True);
            _sim.PressJump();
            // The ground probe can still report contact on the frame after take-off.
            Assert.That(_sim.Step(MovementIntent.None, true, Dt).Jumped, Is.False);
            Assert.That(_sim.Step(MovementIntent.None, false, Dt).Jumped, Is.False);
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 1f)]
        [TestCase(0f, float.NegativeInfinity)]
        public void InvalidInputCannotProduceNaN(float x, float z)
        {
            Run(new MovementIntent(new PlanarVector(x, z)), 0.5f);
            Assert.That(float.IsNaN(_sim.Velocity.Magnitude) || float.IsInfinity(_sim.Velocity.Magnitude), Is.False);
        }

        [Test]
        public void FallSpeedIsBounded()
        {
            Run(MovementIntent.None, 30f, grounded: false);
            Assert.That(_sim.VerticalVelocity, Is.EqualTo(-_settings.MaxFallSpeed).Within(1e-3f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void JumpApexMatchesConfigurationAtAnyFrameRate(int fps)
        {
            float dt = 1f / fps, height = 0f, apex = 0f;
            _sim.PressJump();
            for (int i = 0; i < fps; i++)
            {
                height += _sim.Step(MovementIntent.None, i == 0, dt).VerticalDisplacement;
                apex = Math.Max(apex, height);
            }
            Assert.That(apex, Is.EqualTo(_settings.JumpHeight).Within(0.02f));
        }

        [Test]
        public void TravelledDistanceIsConsistentAcrossFrameRates()
        {
            float slow = Distance(30), fast = Distance(120);
            Assert.That(slow, Is.EqualTo(fast).Within(0.05f));
        }

        private float Distance(int fps)
        {
            var sim = new LocomotionSimulator(_settings);
            float total = 0f;
            for (int i = 0; i < fps * 2; i++)
                total += sim.Step(new MovementIntent(new PlanarVector(0f, 1f)), true, 1f / fps).Horizontal.Magnitude;
            return total;
        }

        [Test]
        public void InvalidConfigurationIsDetected()
        {
            Assert.That(new MovementSettings().Validate(), Is.Empty);
            Assert.That(new MovementSettings { RunSpeed = -1f }.Validate(), Is.Not.Empty);
            Assert.That(new MovementSettings { WalkSpeed = 9f }.Validate(), Is.Not.Empty);
            Assert.That(new MovementSettings { Gravity = float.NaN }.Validate(), Is.Not.Empty);
            Assert.Throws<ArgumentException>(() => new LocomotionSimulator(new MovementSettings { JumpHeight = 0f }));
        }
    }
}
