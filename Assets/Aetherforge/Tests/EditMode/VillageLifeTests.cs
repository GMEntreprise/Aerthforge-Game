using System.Linq;
using Aetherforge.Domain.Game;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Places, portable objects and greetings of the village: rules without Unity.</summary>
    public sealed class VillageLifeTests
    {
        // ------------------------------------------------------------ reservations

        [Test]
        public void AFreePlaceCanBeReservedOnceAndReleasedByItsOwnerOnly()
        {
            var places = new Reservations();
            Assert.That(places.TryReserve("bench.square.left", "player"));
            Assert.That(places.TryReserve("bench.square.left", "alba"), Is.False, "Occupied");
            Assert.That(places.TryReserve("bench.square.left", "player"), Is.True, "Reserving again what one holds is harmless");
            Assert.That(places.Release("bench.square.left", "alba"), Is.False);
            Assert.That(places.OwnerOf("bench.square.left"), Is.EqualTo("player"));
            Assert.That(places.Release("bench.square.left", "player"));
            Assert.That(places.IsFree("bench.square.left"));
        }

        [Test]
        public void TwoActorsShareABenchOnSeparatePlaces()
        {
            var places = new Reservations();
            Assert.That(places.TryReserve("bench.square.left", "alba"));
            Assert.That(places.TryReserve("bench.square.right", "player"));
            Assert.That(places.TryReserve("bench.square.right", "alba"), Is.False, "One actor holds one place");
        }

        [Test]
        public void ReleasingAnActorFreesEverythingItHeld()
        {
            var places = new Reservations();
            places.TryReserve("chair.inn", "player");
            places.ReleaseAll("player");
            Assert.That(places.IsFree("chair.inn"));
            Assert.That(places.HeldBy("player"), Is.Null);
        }

        // ------------------------------------------------------------ portable and movable objects

        private static WorldObjects Village()
        {
            var objects = new WorldObjects();
            objects.Register("jar.inn.1", ObjectKind.Portable, new Pose(1f, 0f, 2f, 0f));
            objects.Register("chair.inn.1", ObjectKind.Movable, new Pose(4f, 0f, 2f, 90f));
            return objects;
        }

        [Test]
        public void AJarHasExactlyOneOwnerAtATime()
        {
            WorldObjects objects = Village();
            Assert.That(objects.TryTake("jar.inn.1", "player"), Is.EqualTo(TakeResult.Taken));
            Assert.That(objects.CarriedBy("player"), Is.EqualTo("jar.inn.1"));
            Assert.That(objects.TryTake("jar.inn.1", "mira"), Is.EqualTo(TakeResult.AlreadyCarried));
            Assert.That(objects.TryTake("jar.inn.1", "player"), Is.EqualTo(TakeResult.AlreadyCarried), "Pressing twice never duplicates");
            Assert.That(objects.TryTake("chair.inn.1", "player"), Is.EqualTo(TakeResult.HandsFull));
        }

        [Test]
        public void AnInvalidDropKeepsTheObjectInHand()
        {
            WorldObjects objects = Village();
            objects.TryTake("jar.inn.1", "player");
            Assert.That(objects.TryPlace("player", new Pose(9f, 0f, 9f, 0f), placementIsValid: false), Is.False);
            Assert.That(objects.CarriedBy("player"), Is.EqualTo("jar.inn.1"));
            Assert.That(objects.TryPlace("player", new Pose(9f, 0.8f, 9f, 30f), placementIsValid: true, surface: "table.inn"));
            Assert.That(objects.CarriedBy("player"), Is.Null);
            ObjectState jar = objects["jar.inn.1"];
            Assert.That(jar.Holder, Is.Null);
            Assert.That(jar.Surface, Is.EqualTo("table.inn"));
            Assert.That(jar.Pose, Is.EqualTo(new Pose(9f, 0.8f, 9f, 30f)));
        }

        [Test]
        public void CancellingPutsTheObjectBackWhereItWas()
        {
            WorldObjects objects = Village();
            objects.TryTake("chair.inn.1", "player");
            objects.Cancel("player");
            Assert.That(objects.CarriedBy("player"), Is.Null);
            Assert.That(objects["chair.inn.1"].Pose, Is.EqualTo(new Pose(4f, 0f, 2f, 90f)));
        }

        [Test]
        public void AnOccupiedChairCannotBeMoved()
        {
            WorldObjects objects = Village();
            var places = new Reservations();
            places.TryReserve("chair.inn.1", "alba");
            Assert.That(objects.TryTake("chair.inn.1", "player", places), Is.EqualTo(TakeResult.Occupied));
        }

        [Test]
        public void SavingWhileCarryingNeverDuplicatesNorLosesTheObject()
        {
            WorldObjects objects = Village();
            objects.TryTake("jar.inn.1", "player");
            objects.TryTake("chair.inn.1", "mira");
            objects.TryPlace("mira", new Pose(5f, 0f, 3f, 180f), placementIsValid: true);
            var data = new SaveData();
            objects.WriteTo(data);

            WorldObjects reloaded = Village();
            reloaded.ReadFrom(data);
            Assert.That(reloaded.CarriedBy("player"), Is.Null, "Nobody carries anything after loading");
            Assert.That(reloaded["jar.inn.1"].Pose, Is.EqualTo(new Pose(1f, 0f, 2f, 0f)), "A carried jar is put back at its last confirmed place");
            Assert.That(reloaded["chair.inn.1"].Pose, Is.EqualTo(new Pose(5f, 0f, 3f, 180f)));
            Assert.That(data.Objects.Select(o => o.Id), Is.Unique, "No object is written twice");
            Assert.That(data.Objects.Any(o => o.Id == "jar.inn.1"), Is.False, "A jar never set down keeps its authored place");
        }

        [Test]
        public void UnknownSavedObjectsAreIgnored()
        {
            var data = new SaveData { Objects = new[] { new SavedObject { Id = "jar.removed", X = 1f }, new SavedObject { Id = "jar.inn.1", X = 7f } } };
            WorldObjects objects = Village();
            objects.ReadFrom(data);
            Assert.That(objects.Contains("jar.removed"), Is.False);
            Assert.That(objects["jar.inn.1"].Pose.X, Is.EqualTo(7f));
        }

        [Test]
        public void SavedPlacesWaitForTheSceneToDeclareItsObjects()
        {
            var data = new SaveData { Objects = new[] { new SavedObject { Id = "chair.inn.1", X = 6f, Yaw = 45f } } };
            var objects = new WorldObjects();
            objects.ReadFrom(data);
            objects.Register("chair.inn.1", ObjectKind.Movable, new Pose(4f, 0f, 2f, 90f));
            Assert.That(objects["chair.inn.1"].Pose, Is.EqualTo(new Pose(6f, 0f, 0f, 45f)));
        }

        [Test]
        public void SavingBeforeTheSceneIsLoadedKeepsEarlierMoves()
        {
            var data = new SaveData { Objects = new[] { new SavedObject { Id = "chair.inn.1", X = 6f } } };
            var objects = new WorldObjects();
            objects.ReadFrom(data);
            var again = new SaveData();
            objects.WriteTo(again);
            Assert.That(again.Objects.Single().Id, Is.EqualTo("chair.inn.1"));
        }

        [Test]
        public void APhase02SaveIsUpgradedWithEmptyVillageData()
        {
            var data = new SaveData { Version = 1, Objects = null, MetResidents = null };
            Assert.That(SaveMigrator.Default.TryUpgrade(data));
            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.Objects, Is.Empty);
            Assert.That(data.MetResidents, Is.Empty);
        }

        // ------------------------------------------------------------ greetings

        private static GreetingDirector Director() => new GreetingDirector(new GreetingRules
        {
            Distance = 5f, ForgetDistance = 9f, PersonalCooldown = 75f, SharedCooldown = 6f
        });

        private static GreetingContext Near(float distance = 3f) => new GreetingContext { Distance = distance, Visible = true, Hour = 12 };

        [Test]
        public void AResidentGreetsOnceWhileThePlayerStaysNearby()
        {
            GreetingDirector director = Director();
            Assert.That(director.Consider("lina", Near(), 0f), Is.EqualTo("npc.greeting.hello"));
            Assert.That(director.Consider("lina", Near(), 100f), Is.Null, "Still the same visit");
            Assert.That(director.Consider("lina", Near(12f), 101f), Is.Null);
            Assert.That(director.Consider("lina", Near(), 102f), Is.Not.Null, "A new visit after the cooldown");
        }

        [Test]
        public void APersonalCooldownSurvivesLeavingAndComingBack()
        {
            GreetingDirector director = Director();
            director.Consider("lina", Near(), 0f);
            director.Consider("lina", Near(12f), 5f);
            Assert.That(director.Consider("lina", Near(), 30f), Is.Null);
        }

        [Test]
        public void OnlyOneResidentSpeaksAtATime()
        {
            GreetingDirector director = Director();
            Assert.That(director.Consider("lina", Near(), 0f), Is.Not.Null);
            Assert.That(director.Consider("orin", Near(), 2f), Is.Null, "Shared cooldown");
            Assert.That(director.Consider("orin", Near(), 7f), Is.Not.Null);
        }

        [Test]
        public void NothingIsSaidOutOfSightTooFarDuringAConversationOrWhenDisabled()
        {
            GreetingDirector director = Director();
            Assert.That(director.Consider("lina", new GreetingContext { Distance = 3f, Visible = false, Hour = 12 }, 0f), Is.Null);
            Assert.That(director.Consider("lina", Near(7f), 0f), Is.Null);
            Assert.That(director.Consider("lina", new GreetingContext { Distance = 3f, Visible = true, Busy = true, Hour = 12 }, 0f), Is.Null);
            director.Enabled = false;
            Assert.That(director.Consider("lina", Near(), 0f), Is.Null);
        }

        [Test]
        public void AResidentRecognisesThePlayerAndVariesItsWords()
        {
            GreetingDirector director = Director();
            string first = director.Consider("lina", Near(), 0f);
            director.Consider("lina", Near(12f), 1f);
            string second = director.Consider("lina", Near(), 200f);
            Assert.That(first, Is.EqualTo("npc.greeting.hello"));
            Assert.That(second, Is.EqualTo("npc.greeting.welcome_back"));
            Assert.That(director.HasMet("lina"));
        }

        [Test]
        public void TheGreetingFollowsTheTimeOfDay()
        {
            GreetingDirector director = Director();
            Assert.That(director.Consider("lina", new GreetingContext { Distance = 3f, Visible = true, Hour = 7 }, 0f), Is.EqualTo("npc.greeting.good_morning"));
            Assert.That(director.Consider("orin", new GreetingContext { Distance = 3f, Visible = true, Hour = 20 }, 10f), Is.EqualTo("npc.greeting.good_evening"));
        }

        [Test]
        public void AResidentAnswersAWaveEvenDuringItsPersonalCooldownButNotOverAnotherVoice()
        {
            GreetingDirector director = Director();
            director.Consider("lina", Near(), 0f);
            Assert.That(director.Answer("lina", 3f), Is.Null, "Someone just spoke");
            Assert.That(director.Answer("lina", 10f), Is.EqualTo("npc.greeting.welcome_back"));
            Assert.That(director.Answer("orin", 12f), Is.Null);
            Assert.That(director.Answer("orin", 20f), Is.EqualTo("npc.greeting.hello"));
            Assert.That(director.HasMet("orin"));
        }

        [Test]
        public void MetResidentsArePersisted()
        {
            GreetingDirector director = Director();
            director.Consider("lina", Near(), 0f);
            var data = new SaveData();
            director.WriteTo(data);
            GreetingDirector later = Director();
            later.ReadFrom(data);
            Assert.That(later.HasMet("lina"));
            Assert.That(later.Consider("lina", Near(), 0f), Is.EqualTo("npc.greeting.welcome_back"));
        }
    }
}
