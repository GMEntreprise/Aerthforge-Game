using System.Linq;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.1F: residents point the way from where they stand, through the landmarks one really passes.</summary>
    public sealed class WayfindingTests
    {
        /// <summary>
        /// fountain (0,0) → awnings north (0,20) → bridge (0,40) → mill east of the bridge (20,40) → smithy north of the
        /// mill (20,60). A second way to the smithy goes west round by the gardens (-20,30) → (-20,60) → (20,60).
        /// </summary>
        private static Wayfinder Town()
        {
            var w = new Wayfinder();
            w.Landmark("fountain", 0f, 0f);
            w.Landmark("awnings", 0f, 20f);
            w.Landmark("bridge", 0f, 40f);
            w.Landmark("mill", 20f, 40f);
            w.Landmark("smithy", 20f, 60f);
            w.Landmark("gardens", -20f, 30f);
            w.Landmark("well", -20f, 60f);
            w.Street("fountain", "awnings", "street.awnings");
            w.Street("awnings", "bridge", "street.awnings");
            w.Street("bridge", "mill", "street.quay");
            w.Street("mill", "smithy", "street.forges");
            w.Street("fountain", "gardens", "street.gardens");
            w.Street("gardens", "well", "street.gardens");
            w.Street("well", "smithy", "street.ramparts");
            return w;
        }

        [Test]
        public void TheWayFollowsTheAwningsToTheBridgeThenTurnsAfterTheMill()
        {
            Wayfinder w = Town();
            WaySteps steps = w.Directions("fountain", "smithy");
            Assert.That(steps.Steps.Select(s => s.ToString()), Is.EqualTo(new[]
            {
                "follow street.awnings to bridge",
                "right at bridge, follow street.quay to mill",
                "left at mill, follow street.forges to smithy"
            }));
            Assert.That(steps.Metres, Is.EqualTo(80f).Within(0.1f));
        }

        [Test]
        public void EachPublicPlaceHasASecondWayWhenOneStreetIsClosed()
        {
            Wayfinder w = Town();
            WaySteps other = w.Directions("fountain", "smithy", avoid: new[] { "bridge" });
            Assert.That(other.Steps.First().Street, Is.EqualTo("street.gardens"));
            Assert.That(other.Steps.Last().To, Is.EqualTo("smithy"));
            Assert.That(w.Directions("fountain", "smithy", avoid: new[] { "bridge", "well" }).Found, Is.False);
        }

        [Test]
        public void TheDirectoryFindsTheSmithAndTellsTheShopFromTheFlatAbove()
        {
            var d = new TownDirectory();
            d.Add(new DirectoryEntry("shop.smith", DirectoryKind.Shop, "trade.smith", building: "forge.public", floor: 0, landmark: "smithy"));
            d.Add(new DirectoryEntry("home.tobias", DirectoryKind.Home, "resident.tobias", building: "forge.public", floor: 1, landmark: "smithy"));
            d.Add(new DirectoryEntry("shop.baker", DirectoryKind.Shop, "trade.baker", building: "bakery", floor: 0, landmark: "fountain"));
            d.Keywords("trade.smith", "forgeron", "forge", "smith");
            DirectoryEntry found = d.Search("Forgeron").Single();
            Assert.That(found.Id, Is.EqualTo("shop.smith"));
            Assert.That(found.Floor, Is.EqualTo(0));
            Assert.That(d.InBuilding("forge.public").Select(e => (e.Id, e.Floor)), Is.EquivalentTo(new[] { ("shop.smith", 0), ("home.tobias", 1) }));
            Assert.That(d.Search("forgéron").Single().Id, Is.EqualTo("shop.smith"), "Accents and case do not matter");
            Assert.That(d.Search("tisserand"), Is.Empty);
        }

        [Test]
        public void AHintGivesTheFirstStepsAndADirectionWithoutRevealingTheWholeWay()
        {
            Wayfinder w = Town();
            WaySteps hint = w.Hint("fountain", "smithy", steps: 1);
            Assert.That(hint.Steps.Count, Is.EqualTo(1));
            Assert.That(hint.Compass, Is.EqualTo(Compass.North), "The smithy lies 18° east of north");
            Assert.That(hint.Steps[0].To, Is.EqualTo("bridge"));
        }
    }
}
