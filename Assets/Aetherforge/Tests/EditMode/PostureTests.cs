using System;
using Aetherforge.Domain.Movement;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class PostureTests
    {
        private const float Dt = 1f / 60f;
        private MovementSettings _settings;
        private LocomotionSimulator _sim;
        private PostureState _posture;

        [SetUp]
        public void SetUp()
        {
            _settings = new MovementSettings();
            _sim = new LocomotionSimulator(_settings);
            _sim.Step(MovementIntent.None, true, Dt);
            _posture = new PostureState();
        }

        private float SpeedWith(Gait gait, Posture posture, float dt = Dt)
        {
            var intent = new MovementIntent(new PlanarVector(0f, 1f), gait, posture);
            for (float t = 0f; t < 2f; t += dt) _sim.Step(intent, true, dt);
            return _sim.Velocity.Magnitude;
        }

        [Test]
        public void EachGaitHasItsOwnSpeed()
        {
            Assert.That(SpeedWith(Gait.SlowWalk, Posture.Standing), Is.EqualTo(1.4f).Within(1e-3f));
            Assert.That(SpeedWith(Gait.Walk, Posture.Standing), Is.EqualTo(2.2f).Within(1e-3f));
            Assert.That(SpeedWith(Gait.Run, Posture.Standing), Is.EqualTo(4.5f).Within(1e-3f));
            Assert.That(SpeedWith(Gait.Sprint, Posture.Standing), Is.EqualTo(6.5f).Within(1e-3f));
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        public void CrouchingLimitsEveryGaitToTheCrouchSpeed(float dt)
        {
            Assert.That(SpeedWith(Gait.Run, Posture.Crouching, dt), Is.EqualTo(_settings.CrouchSpeed).Within(1e-3f));
            Assert.That(SpeedWith(Gait.Sprint, Posture.Crouching, dt), Is.EqualTo(_settings.CrouchSpeed).Within(1e-3f), "Sprint and crouch never combine");
        }

        [Test]
        public void HoldModeFollowsTheButton()
        {
            _posture.Press();
            Assert.That(_posture.Update(canStand: true), Is.EqualTo(Posture.Crouching));
            _posture.Release();
            Assert.That(_posture.Update(canStand: true), Is.EqualTo(Posture.Standing));
        }

        [Test]
        public void ToggleModeNeedsASecondPress()
        {
            _posture.Toggle = true;
            _posture.Press();
            _posture.Release();
            Assert.That(_posture.Update(true), Is.EqualTo(Posture.Crouching));
            _posture.Press();
            _posture.Release();
            Assert.That(_posture.Update(true), Is.EqualTo(Posture.Standing));
        }

        [Test]
        public void BlockedStandUpKeepsCrouchingUntilThereIsRoom()
        {
            _posture.Press();
            _posture.Update(true);
            _posture.Release();
            Assert.That(_posture.Update(canStand: false), Is.EqualTo(Posture.Crouching));
            Assert.That(_posture.IsBlocked);
            Assert.That(_posture.Update(canStand: true), Is.EqualTo(Posture.Standing));
            Assert.That(_posture.IsBlocked, Is.False);
        }

        [Test]
        public void StandingUpOnRequestWorksInToggleMode()
        {
            _posture.Toggle = true;
            _posture.Press();
            _posture.Update(true);
            _posture.RequestStand();
            Assert.That(_posture.Update(true), Is.EqualTo(Posture.Standing));
        }

        [Test]
        public void SwitchingModeWhileCrouchedDoesNotTrapThePlayer()
        {
            _posture.Toggle = true;
            _posture.Press();
            _posture.Release();
            _posture.Update(true);
            _posture.Toggle = false;
            Assert.That(_posture.Update(true), Is.EqualTo(Posture.Standing), "Nothing is held any more");
        }

        [Test]
        public void CapsuleKeepsItsFeetOnTheGroundWhileCrouching()
        {
            var body = new CapsuleShape(1.78f, 1.15f, 0.03f);
            float feet = body.Center(0f) - body.Height(0f) / 2f;
            for (float crouch = 0f; crouch <= 1f; crouch += 0.1f)
                Assert.That(body.Center(crouch) - body.Height(crouch) / 2f, Is.EqualTo(feet).Within(1e-5f));
            Assert.That(body.Height(1f), Is.EqualTo(1.15f));
            Assert.Throws<ArgumentException>(() => new CapsuleShape(1f, 1.5f, 0f));
        }

        [Test]
        public void BufferedJumpExpires()
        {
            _sim.Step(MovementIntent.None, false, 0.5f);
            _sim.PressJump();
            _sim.Step(MovementIntent.None, false, _settings.JumpBufferTime + 0.02f);
            Assert.That(_sim.Step(MovementIntent.None, true, Dt).Jumped, Is.False);
        }

        [Test]
        public void ImpossibleSpeedOrdersAreRejected()
        {
            _settings.CrouchSpeed = 0f;
            Assert.That(_settings.Validate(), Is.Not.Empty);
            _settings.CrouchSpeed = 1.6f;
            _settings.SlowWalkSpeed = 3f;
            Assert.That(_settings.Validate(), Is.Not.Empty);
        }
    }
}
