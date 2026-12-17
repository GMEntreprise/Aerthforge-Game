using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4C: branches with stable identities, bundles and a delivery paid once.</summary>
    public sealed class FirewoodTests
    {
        private Firewood _wood;
        private Reservations _places;

        [SetUp]
        public void Prepare()
        {
            _places = new Reservations();
            _wood = new Firewood(_places, capacity: 4);
            _wood.Register("branch.ford.0", BranchSize.Small);
            _wood.Register("branch.ford.1", BranchSize.Small);
            _wood.Register("branch.ford.2", BranchSize.Long);
        }

        [Test]
        public void TwoActorsReachingForOneBranchLeaveOneHolder()
        {
            Assert.That(_wood.Reserve("branch.ford.0", "aubin"), Is.True);
            Assert.That(_wood.Reserve("branch.ford.0", "tobias"), Is.False);
            Assert.That(_wood.Take("branch.ford.0", "tobias"), Is.EqualTo(TakeWood.Reserved));
            Assert.That(_wood.Take("branch.ford.0", "aubin"), Is.EqualTo(TakeWood.Taken));
            Assert.That(_wood.HeldBy("aubin"), Is.EqualTo(1));
            Assert.That(_wood.IsOnGround("branch.ford.0"), Is.False);
            Assert.That(_places.IsFree("branch.ford.0"), "The reservation ends with the transfer");
        }

        [Test]
        public void AFullBagLeavesTheBranchOnTheGround()
        {
            var small = new Firewood(_places, capacity: 1);
            small.Register("a", BranchSize.Small);
            small.Register("b", BranchSize.Small);
            Assert.That(small.Take("a", "aubin"), Is.EqualTo(TakeWood.Taken));
            Assert.That(small.Take("b", "aubin"), Is.EqualTo(TakeWood.Full));
            Assert.That(small.IsOnGround("b"), "Nothing removed from the world before the transfer is confirmed");
        }

        [Test]
        public void ALongBranchWeighsTwoPlaces()
        {
            var bag = new Firewood(_places, capacity: 2);
            bag.Register("small", BranchSize.Small);
            bag.Register("long", BranchSize.Long);
            Assert.That(bag.Take("small", "aubin"), Is.EqualTo(TakeWood.Taken));
            Assert.That(bag.Take("long", "aubin"), Is.EqualTo(TakeWood.Full));
        }

        [Test]
        public void ABundleKeepsItsBranchesAndIsPaidOnceWhenDeliveredTwice()
        {
            _wood.Take("branch.ford.0", "aubin");
            _wood.Take("branch.ford.1", "aubin");
            string bundle = _wood.Bundle("aubin");
            Assert.That(bundle, Is.Not.Null);
            Assert.That(_wood.BranchesIn(bundle), Is.EqualTo(new[] { "branch.ford.0", "branch.ford.1" }));
            var stock = new KitchenStock();
            Assert.That(_wood.Deliver("aubin", bundle, stock, "inn"), Is.EqualTo(2), "Two branches into the inn's stock");
            Assert.That(_wood.Deliver("aubin", bundle, stock, "inn"), Is.Zero, "The same bundle is never credited again");
            Assert.That(stock.Firewood("inn"), Is.EqualTo(2));
            Assert.That(_wood.HeldBy("aubin"), Is.Zero, "Not in the bag and in the kitchen at once");
        }

        [Test]
        public void SplittingABundleGivesBackTheSameBranches()
        {
            _wood.Take("branch.ford.0", "aubin");
            _wood.Take("branch.ford.2", "aubin");
            string bundle = _wood.Bundle("aubin");
            _wood.Split(bundle);
            Assert.That(_wood.HeldBy("aubin"), Is.EqualTo(3), "A small branch and a long one, still in hand");
            Assert.That(_wood.BranchesIn(bundle), Is.Empty);
        }

        [Test]
        public void RainSoaksBranchesLeftOutButNotThoseUnderShelter()
        {
            _wood.Register("branch.shed.0", BranchSize.Small, sheltered: true);
            _wood.Weather(raining: true, seconds: 120f);
            Assert.That(_wood.IsWet("branch.ford.0"));
            Assert.That(_wood.IsWet("branch.shed.0"), Is.False);
            _wood.Weather(raining: false, seconds: Firewood.DryingSeconds + 1f);
            Assert.That(_wood.IsWet("branch.ford.0"), Is.False);
        }

        [Test]
        public void ATakenBranchDoesNotComeBackAfterLoadingAndRegrowsOnlyByItsRule()
        {
            _wood.Take("branch.ford.0", "aubin");
            var data = new SaveData();
            _wood.WriteTo(data, day: 3);
            var loaded = new Firewood(new Reservations(), capacity: 4);
            loaded.ReadFrom(data);
            loaded.Register("branch.ford.0", BranchSize.Small);
            Assert.That(loaded.IsOnGround("branch.ford.0"), Is.False, "Not respawned by loading");
            Assert.That(loaded.HeldBy("aubin"), Is.EqualTo(1), "Still in the bag");
            loaded.Regrow(day: 3 + Firewood.RegrowDays - 1);
            Assert.That(loaded.IsOnGround("branch.ford.0"), Is.False);
            loaded.Deliver("aubin", loaded.Bundle("aubin"), new KitchenStock(), "inn");
            loaded.Regrow(day: 3 + Firewood.RegrowDays);
            Assert.That(loaded.IsOnGround("branch.ford.0"), "A new branch falls at the same place after the regrowth delay");
        }
    }
}
