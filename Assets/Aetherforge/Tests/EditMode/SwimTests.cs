using Aetherforge.Domain.Movement;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.6C: wading, swimming at the surface, diving and coming up, breath.</summary>
    public sealed class SwimTests
    {
        private const float Surface = -0.5f;

        private static SwimInput At(float feet, float floor, bool dive = false, bool rise = false) =>
            new SwimInput { Feet = feet, Floor = floor, Surface = Surface, DiveHeld = dive, RiseHeld = rise };

        private static SwimState Run(SwimState swim, SwimInput input, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.05f)
            {
                swim.Step(input, 0.05f);
                input.Feet += swim.VerticalSpeed * 0.05f;
                if (input.Feet < input.Floor) input.Feet = input.Floor;
            }
            return swim;
        }

        [Test]
        public void ShallowWaterIsWadedAndDeepWaterSwumWithoutFlickeringAtTheThreshold()
        {
            var swim = new SwimState();
            swim.Step(At(-1.3f, -1.3f), 0.05f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Wading), "Water to the knees");
            swim.Step(At(-2f, -2f), 0.05f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Surface), "Deeper than the chest: swimming");
            swim.Step(At(-1.7f, -1.7f), 0.05f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Surface), "Between the two thresholds the mode holds");
            swim.Step(At(-1.45f, -1.45f), 0.05f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Wading), "Feet back on a shallow bottom");
        }

        [Test]
        public void AtTheSurfaceTheBodyFloatsWithTheHeadOut()
        {
            var swim = new SwimState();
            SwimInput input = At(-2f, -3.8f);
            swim.Step(input, 0.05f);
            Run(swim, input, 4f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Surface));
            Assert.That(swim.MouthUnder(input.Feet + swim.VerticalSpeed * 0f, Surface), Is.False);
        }

        [Test]
        public void HoldingDiveGoesDownOnlyWhereItIsDeepAndReleasingComesBackUp()
        {
            var swim = new SwimState();
            SwimInput input = At(Surface - SwimState.FloatDepth, -3.8f);
            swim.Step(input, 0.05f);
            input.DiveHeld = true;
            float feet = input.Feet;
            for (int i = 0; i < 40; i++)
            {
                swim.Step(input, 0.05f);
                feet += swim.VerticalSpeed * 0.05f;
                input.Feet = feet;
            }
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Under));
            Assert.That(feet, Is.LessThan(Surface - 2.2f), "Under water");
            Assert.That(feet, Is.GreaterThanOrEqualTo(-3.8f), "Never through the bottom");
            input.DiveHeld = false;
            input.RiseHeld = true;
            for (int i = 0; i < 80; i++)
            {
                swim.Step(input, 0.05f);
                feet += swim.VerticalSpeed * 0.05f;
                input.Feet = feet;
            }
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Surface), "Back at the surface");
        }

        [Test]
        public void DivingIsRefusedWhereTheWaterIsTooShallowAndSaysWhy()
        {
            var swim = new SwimState();
            SwimInput input = At(-2f, -2f, dive: true);
            swim.Step(input, 0.05f);
            swim.Step(input, 0.05f);
            Assert.That(swim.Mode, Is.Not.EqualTo(SwimMode.Under));
            Assert.That(swim.Refusal, Is.EqualTo("swim.too_shallow"));
        }

        [Test]
        public void BreathRunsOutUnderWaterThenForcesTheWayUpAndRecoversInTheAir()
        {
            var swim = new SwimState();
            SwimInput input = At(-3.6f, -3.8f, dive: true);
            swim.Step(input, 0.05f);
            for (float t = 0f; t < SwimState.BreathSeconds + 1f; t += 0.05f) swim.Step(input, 0.05f);
            Assert.That(swim.Breath, Is.Zero);
            Assert.That(swim.VerticalSpeed, Is.GreaterThan(0f), "Out of breath: up, whatever the key");
            input.Feet = Surface - SwimState.FloatDepth;
            input.DiveHeld = false;
            for (float t = 0f; t < 6f; t += 0.05f) swim.Step(input, 0.05f);
            Assert.That(swim.Breath, Is.GreaterThan(0.9f), "Breath back at the surface");
        }

        [Test]
        public void OnLandTheCrouchKeyStillCrouches()
        {
            var swim = new SwimState();
            swim.Step(At(0.2f, 0.2f, dive: true), 0.05f);
            Assert.That(swim.Mode, Is.EqualTo(SwimMode.Land));
            Assert.That(swim.TakesCrouchKey, Is.False, "Crouching belongs to the land");
            swim.Step(At(-2f, -3f, dive: true), 0.05f);
            Assert.That(swim.TakesCrouchKey, Is.True, "Swimming, the same key dives");
        }
    }
}
