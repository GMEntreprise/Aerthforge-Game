using Aetherforge.Domain.Life;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.7E: a household shares its evening meal, waits a bounded time, and sleeps in its own beds.</summary>
    public sealed class HouseholdTests
    {
        private static Household Millers(Reservations beds) =>
            new Household("household.miller", "brumeval.millerhouse.door", new[] { "mira", "tobias" }, new[] { "bed.millerhouse.0", "bed.millerhouse.1" }, beds);

        [Test]
        public void DinnerStartsWhenEveryoneIsHome()
        {
            Household home = Millers(new Reservations());
            home.Arrive("mira", now: 0f);
            Assert.That(home.DinnerStarted(now: 10f), Is.False, "Mira waits for Tobias");
            home.Arrive("tobias", now: 20f);
            Assert.That(home.DinnerStarted(now: 20f), Is.True);
        }

        [Test]
        public void SomeoneLateIsWaitedForABoundedTimeOnly()
        {
            Household home = Millers(new Reservations());
            home.Arrive("mira", 0f);
            Assert.That(home.DinnerStarted(Household.LongestWait - 1f), Is.False);
            Assert.That(home.DinnerStarted(Household.LongestWait + 1f), Is.True, "Mira eats without him rather than wait forever");
        }

        [Test]
        public void EachMemberSleepsInTheirOwnBed()
        {
            var beds = new Reservations();
            Household home = Millers(beds);
            string a = home.GoToBed("mira"), b = home.GoToBed("tobias");
            Assert.That(a, Is.Not.Null);
            Assert.That(b, Is.Not.Null);
            Assert.That(a, Is.Not.EqualTo(b), "Distinct beds");
            Assert.That(home.GoToBed("mira"), Is.EqualTo(a), "The same bed when asked again");
            Assert.That(beds.OwnerOf(a), Is.EqualTo("mira"));
            home.WakeUp("mira");
            Assert.That(beds.IsFree(a));
        }

        [Test]
        public void AStrangerNeverGetsABedOrSitsAtTheTable()
        {
            Household home = Millers(new Reservations());
            Assert.That(home.GoToBed("ezra"), Is.Null);
            home.Arrive("ezra", 0f);
            Assert.That(home.IsHome("ezra"), Is.False);
        }
    }
}
