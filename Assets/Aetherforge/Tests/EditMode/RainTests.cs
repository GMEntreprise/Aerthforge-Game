using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4F: wet clothes, shelters for everyone, footprints.</summary>
    public sealed class RainTests
    {
        [Test]
        public void RainWetsWhatIsExposedAndShelterKeepsItDry()
        {
            var clothes = new Wetness();
            clothes.Expose("boots#1", ClothPart.Feet, Exposure.Rain, 60f);
            clothes.Expose("tunic#1", ClothPart.Torso, Exposure.Rain, 60f);
            Assert.That(clothes["tunic#1"], Is.GreaterThan(0.2f));
            float before = clothes["tunic#1"];
            clothes.Expose("tunic#1", ClothPart.Torso, Exposure.Sheltered, 60f);
            Assert.That(clothes["tunic#1"], Is.LessThan(before), "Drying under a roof");
            Assert.That(clothes["tunic#1"], Is.InRange(0f, 1f));
        }

        [Test]
        public void WadingWetsBootsAndTrousersFirstAndSwimmingSoaksEverything()
        {
            var clothes = new Wetness();
            clothes.Expose("boots#1", ClothPart.Feet, Exposure.Wading, 5f);
            clothes.Expose("tunic#1", ClothPart.Torso, Exposure.Wading, 5f);
            Assert.That(clothes["boots#1"], Is.GreaterThan(0.5f));
            Assert.That(clothes["tunic#1"], Is.Zero, "The water came up to the knees only");
            clothes.Expose("tunic#1", ClothPart.Torso, Exposure.Swimming, 3f);
            Assert.That(clothes["tunic#1"], Is.EqualTo(1f));
        }

        [Test]
        public void DryingFollowsSunWindAndWarmthAndAGarmentTakenOffKeepsItsWater()
        {
            var sun = new Wetness();
            var shade = new Wetness();
            sun.Set("cloak#1", 1f);
            shade.Set("cloak#1", 1f);
            sun.Dry("cloak#1", 300f, new DryingWeather { Sun = 1f, Wind = 0.5f, Warmth = 0.5f });
            shade.Dry("cloak#1", 300f, new DryingWeather { Sun = 0f, Wind = 0f, Warmth = 0f });
            Assert.That(sun["cloak#1"], Is.LessThan(shade["cloak#1"]));
            var data = new SaveData();
            sun.WriteTo(data);
            var loaded = new Wetness();
            loaded.ReadFrom(data);
            Assert.That(loaded["cloak#1"], Is.EqualTo(sun["cloak#1"]).Within(0.001f), "The same garment, put on again, is as wet as it was");
        }

        [Test]
        public void ASkinShowsOnlyASubtleChange()
        {
            Assert.That(Wetness.Darken(1f), Is.InRange(0.25f, 0.45f), "Darker fabric, not plastic");
            Assert.That(Wetness.Smoothness(1f, 0.2f), Is.LessThan(0.6f));
            Assert.That(Wetness.Darken(0f), Is.Zero);
        }

        [Test]
        public void ResidentsBookASheltersPlaceBeforeGoingAndTryAnotherWhenItIsFull()
        {
            var shelters = new Shelters();
            shelters.Add("awning.market", 2, 0f, 0f);
            shelters.Add("inn", 6, 10f, 0f);
            Assert.That(shelters.Book("mira", 1f, 0f), Is.EqualTo("awning.market"), "The nearest with room");
            Assert.That(shelters.Book("tobias", 1f, 0f), Is.EqualTo("awning.market"));
            Assert.That(shelters.Book("lina", 1f, 0f), Is.EqualTo("inn"), "Full: another destination, no crowd");
            Assert.That(shelters.Book("mira", 1f, 0f), Is.EqualTo("awning.market"), "Booking twice keeps the same place");
            shelters.Release("mira");
            Assert.That(shelters.Occupancy("awning.market"), Is.EqualTo(1));
        }

        [Test]
        public void AShelterThatCannotBeReachedIsNotBooked()
        {
            var shelters = new Shelters();
            shelters.Add("eave.near", 2, 1f, 0f);
            shelters.Add("gate", 4, 20f, 0f);
            Assert.That(shelters.Book("mira", 0f, 0f, reachable: id => id != "eave.near"), Is.EqualTo("gate"), "Behind a house: the next one");
            Assert.That(shelters.Book("tobias", 0f, 0f, reachable: id => false), Is.Null, "Nowhere to go");
        }

        [Test]
        public void TasksResumeOnlyAfterALongEnoughLull()
        {
            var lull = new Lull(seconds: 60f);
            Assert.That(lull.Update(raining: true, 10f), Is.False);
            Assert.That(lull.Update(raining: false, 30f), Is.False, "A short break in the rain");
            Assert.That(lull.Update(raining: true, 5f), Is.False);
            Assert.That(lull.Update(raining: false, 61f), Is.True, "The rain is over: back to work");
        }

        [Test]
        public void FootprintsAreWetOnStoneOnlyAfterTheWaterAndAlwaysInMud()
        {
            var feet = new Footprints();
            Assert.That(feet.Step(Ground.Stone, inWater: false, deepWater: false), Is.EqualTo(PrintKind.None), "Dry stone");
            feet.Step(Ground.Mud, false, false);
            Assert.That(feet.Step(Ground.Mud, false, false), Is.EqualTo(PrintKind.Mud));
            feet.Step(Ground.Sand, inWater: true, deepWater: false);
            Assert.That(feet.Step(Ground.Stone, false, false), Is.EqualTo(PrintKind.Wet), "Out of the river, wet soles on stone");
            Assert.That(feet.Step(Ground.Stone, false, true), Is.EqualTo(PrintKind.None), "Nothing in deep water");
            for (int i = 0; i < Footprints.WetSteps; i++) feet.Step(Ground.Stone, false, false);
            Assert.That(feet.Step(Ground.Stone, false, false), Is.EqualTo(PrintKind.None), "The soles dry after a few steps");
        }

        [Test]
        public void HoovesPawsAndWheelsLeaveTheirOwnMarks()
        {
            Assert.That(Footprints.Shape(Walker.Boots), Is.EqualTo("print.boot"));
            Assert.That(Footprints.Shape(Walker.Hooves), Is.EqualTo("print.hoof"));
            Assert.That(Footprints.Shape(Walker.Paws), Is.EqualTo("print.paw"));
            Assert.That(Footprints.Shape(Walker.Wheels), Is.EqualTo("print.wheel"));
        }

        [Test]
        public void PrintsAreLimitedAndFadeFasterInTheRain()
        {
            var trail = new Trail(capacity: 3);
            for (int i = 0; i < 5; i++) trail.Add(i, 0f, i * 1f);
            Assert.That(trail.Count, Is.EqualTo(3), "The oldest are reused");
            float dry = Trail.Life(raining: false), wet = Trail.Life(raining: true);
            Assert.That(wet, Is.LessThan(dry));
            trail.Expire(now: 4f + wet + 0.1f, raining: true);
            Assert.That(trail.Count, Is.Zero);
        }
    }
}
