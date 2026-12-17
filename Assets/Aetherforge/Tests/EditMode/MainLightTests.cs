using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.6G: one main directional light at a time, chosen without flicker at dusk and dawn.</summary>
    public sealed class MainLightTests
    {
        [Test]
        public void TheSunLeadsByDayAndTheMoonByNight()
        {
            Assert.That(MainLight.Choose(40f, MainLightSource.Moon), Is.EqualTo(MainLightSource.Sun));
            Assert.That(MainLight.Choose(-30f, MainLightSource.Sun), Is.EqualTo(MainLightSource.Moon));
        }

        [Test]
        public void ASunHoveringAtTheHorizonNeverMakesTheLightFlicker()
        {
            MainLightSource current = MainLightSource.Sun;
            int switches = 0;
            for (int i = 0; i < 200; i++)
            {
                float elevation = -3f + 0.8f * (float)System.Math.Sin(i * 0.7);
                MainLightSource next = MainLight.Choose(elevation, current);
                if (next != current) switches++;
                current = next;
            }
            Assert.That(switches, Is.LessThanOrEqualTo(1), "One hand-over at most, not a flicker");
        }
    }
}
