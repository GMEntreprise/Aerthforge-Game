using Aetherforge.Domain.Activities;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>The gesture wheel and the rules for starting a gesture (phase 2.8.3), without Unity.</summary>
    public sealed class GestureTests
    {
        [Test]
        public void ClosingTheWheelWithoutAimingChoosesNothing()
        {
            var wheel = new GestureWheel(GestureWheel.All);
            wheel.Open();
            wheel.Aim(0.1f, 0.1f, absolute: false);
            Assert.That(wheel.Close(), Is.Null, "A small mouse move is not a choice");
            Assert.That(wheel.IsOpen, Is.False);
        }

        [Test]
        public void TheAimPicksTheSectorUnderItClockwiseFromTheTop()
        {
            var wheel = new GestureWheel(GestureWheel.All);
            wheel.Open();
            wheel.Aim(0f, 1f, absolute: true);
            Assert.That(wheel.Highlighted, Is.EqualTo(Gesture.Wave), "Top");
            wheel.Aim(1f, 0f, absolute: true);
            Assert.That(wheel.Highlighted, Is.EqualTo(GestureWheel.All[3]), "A quarter turn of 11 sectors lands on the fourth");
            wheel.Aim(0f, -1f, absolute: true);
            Assert.That(wheel.Close(), Is.EqualTo(GestureWheel.All[5]).Or.EqualTo(GestureWheel.All[6]), "Bottom");
        }

        [Test]
        public void MouseMotionAccumulatesButStaysOnTheWheel()
        {
            var wheel = new GestureWheel(GestureWheel.All);
            wheel.Open();
            for (int i = 0; i < 50; i++) wheel.Aim(0f, 0.2f, absolute: false);
            Assert.That(wheel.Highlighted, Is.EqualTo(Gesture.Wave));
            wheel.Aim(0f, -0.4f, absolute: false);
            Assert.That(wheel.Highlighted, Is.EqualTo(Gesture.Wave), "Still above the dead zone, same sector");
            wheel.Cancel();
            Assert.That(wheel.Highlighted, Is.Null);
        }

        [Test]
        public void GesturesWaitForFreeHandsAndSolidGround()
        {
            Assert.That(GestureRules.CanStart(Gesture.Pray, PlayerBusy.None));
            Assert.That(GestureRules.CanStart(Gesture.Wave, PlayerBusy.Fishing), Is.False, "The hands hold a rod");
            Assert.That(GestureRules.CanStart(Gesture.Clap, PlayerBusy.Carrying), Is.False, "The hands hold a jar");
            Assert.That(GestureRules.CanStart(Gesture.Nod, PlayerBusy.Carrying), "A nod needs no hands");
            Assert.That(GestureRules.CanStart(Gesture.Kneel, PlayerBusy.Seated), Is.False);
            Assert.That(GestureRules.CanStart(Gesture.Wave, PlayerBusy.Seated), "Waving from a bench");
            Assert.That(GestureRules.CanStart(Gesture.Wave, PlayerBusy.Menu), Is.False, "Never from a menu");
            Assert.That(GestureRules.CanStart(Gesture.Thank, PlayerBusy.Airborne), Is.False);
        }
    }
}
