using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.7D: Silex at the stable, trust and fear, one rider per horse, safe mounting and dismounting.</summary>
    public sealed class HorseTests
    {
        [Test]
        public void SilexIsReadyToRideOnTheFirstVisitWithoutAQuest()
        {
            var stable = new Stable("bethel.stable");
            HorseState silex = stable.Add("horse.silex", "box.silex");
            Assert.That(silex.Box, Is.EqualTo("box.silex"));
            Assert.That(stable.CanMount("horse.silex", "player", handsFree: true, room: MountRoom.Both), Is.EqualTo(MountCheck.Left));
        }

        [Test]
        public void TwoRidersAskingForOneHorseLeaveOneRider()
        {
            var stable = new Stable("bethel.stable");
            stable.Add("horse.silex", "box.silex");
            Assert.That(stable.Mount("horse.silex", "player"), Is.True);
            Assert.That(stable.Mount("horse.silex", "groom"), Is.False);
            Assert.That(stable.RiderOf("horse.silex"), Is.EqualTo("player"));
            stable.Add("horse.bai", "box.2");
            Assert.That(stable.Mount("horse.bai", "player"), Is.False, "One horse per rider");
        }

        [Test]
        public void MountingNeedsFreeHandsAndRoomOnOneSide()
        {
            var stable = new Stable("bethel.stable");
            stable.Add("horse.silex", "box.silex");
            Assert.That(stable.CanMount("horse.silex", "player", handsFree: false, room: MountRoom.Both), Is.EqualTo(MountCheck.HandsFull));
            Assert.That(stable.CanMount("horse.silex", "player", true, MountRoom.Right), Is.EqualTo(MountCheck.Right), "Wall on the left: from the right");
            Assert.That(stable.CanMount("horse.silex", "player", true, MountRoom.None), Is.EqualTo(MountCheck.NoRoom), "Walls on both sides: refused, explained");
        }

        [Test]
        public void DismountingWhereNoSideIsSafeKeepsTheRiderInTheSaddle()
        {
            var stable = new Stable("bethel.stable");
            stable.Add("horse.silex", "box.silex");
            stable.Mount("horse.silex", "player");
            Assert.That(stable.Dismount("horse.silex", "player", MountRoom.None), Is.EqualTo(MountCheck.NoRoom));
            Assert.That(stable.RiderOf("horse.silex"), Is.EqualTo("player"));
            Assert.That(stable.Dismount("horse.silex", "player", MountRoom.Right), Is.EqualTo(MountCheck.Right));
            Assert.That(stable.RiderOf("horse.silex"), Is.Null);
        }

        [Test]
        public void CalmCareBuildsTrustSlowlyAndAFrightDoesNotEraseIt()
        {
            var bond = new HorseBond();
            for (int i = 0; i < 50; i++) bond.Pet(now: i * 1f);
            float afterSpam = bond.Trust;
            Assert.That(afterSpam, Is.LessThan(0.2f), "Petting in a loop is capped");
            for (int i = 0; i < 6; i++) bond.Pet(now: 100f + i * HorseBond.CareInterval);
            Assert.That(bond.Trust, Is.GreaterThan(afterSpam));
            float trust = bond.Trust;
            bond.Startle(0.9f);
            Assert.That(bond.Fear, Is.GreaterThan(HorseBond.ShyAbove));
            Assert.That(bond.Trust, Is.EqualTo(trust).Within(0.01f), "Fear is not loss of friendship");
            Assert.That(bond.RefusesRider, Is.True, "Shying for a moment");
            bond.Calm(seconds: 2f);
            Assert.That(bond.RefusesRider, Is.True, "Thresholds in and out differ: no flicker");
            bond.Calm(seconds: 30f);
            Assert.That(bond.RefusesRider, Is.False, "Back to calm");
        }

        [Test]
        public void TheGaitSlowsNearPeopleAndInTheCourtyard()
        {
            Assert.That(Riding.AllowedGait(HorseGait.Gallop, nearestPerson: 20f, inCourtyard: false), Is.EqualTo(HorseGait.Gallop));
            Assert.That(Riding.AllowedGait(HorseGait.Gallop, 6f, false), Is.EqualTo(HorseGait.Trot));
            Assert.That(Riding.AllowedGait(HorseGait.Gallop, 2f, false), Is.EqualTo(HorseGait.Walk));
            Assert.That(Riding.AllowedGait(HorseGait.Trot, 20f, inCourtyard: true), Is.EqualTo(HorseGait.Walk));
            Assert.That(Riding.AllowedGait(HorseGait.Walk, 0.8f, false), Is.EqualTo(HorseGait.Halt), "Someone right in front: the horse stops");
        }

        [Test]
        public void ARideIsSavedAndRestoredWithoutASecondHorse()
        {
            var stable = new Stable("bethel.stable");
            HorseState silex = stable.Add("horse.silex", "box.silex");
            stable.Mount("horse.silex", "player");
            silex.X = 12f;
            silex.Z = -4f;
            silex.Bond.Pet(0f);
            var data = new SaveData();
            stable.WriteTo(data);
            var loaded = new Stable("bethel.stable");
            loaded.ReadFrom(data);
            HorseState again = loaded.Add("horse.silex", "box.silex");
            Assert.That(loaded.Count, Is.EqualTo(1), "The old save brings no second Silex");
            Assert.That(loaded.RiderOf("horse.silex"), Is.EqualTo("player"));
            Assert.That(again.X, Is.EqualTo(12f));
            Assert.That(again.Bond.Trust, Is.EqualTo(silex.Bond.Trust).Within(0.001f));
            var invalid = new SaveData { Horses = new[] { new SavedEntry { Key = "horse.silex", Value = "nan|nan|0|0|0|" } } };
            var recovered = new Stable("bethel.stable");
            recovered.ReadFrom(invalid);
            HorseState safe = recovered.Add("horse.silex", "box.silex");
            Assert.That(safe.AtBox, Is.True, "An invalid place falls back to the box");
        }
    

        [Test]
        public void TheTownsAnimalsAndItsHorsesShareOneSaveWithoutLosingEachOther()
        {
            var life = new TownLife(new Domain.World.Reservations());
            life.Stable.Add("horse.silex", "box.silex").Bond.Pet(0f);
            HorseState dog = life.Animals.Add("animal.dog", "home.stable");
            dog.Bond.Pet(0f);
            dog.X = 3f;
            dog.Z = 4f;
            var data = new SaveData();
            life.WriteTo(data, 1);
            var loaded = new TownLife(new Domain.World.Reservations());
            loaded.ReadFrom(data);
            Assert.That(loaded.Stable.Add("horse.silex", "box.silex").Bond.Trust, Is.GreaterThan(0f));
            HorseState again = loaded.Animals.Add("animal.dog", "home.stable");
            Assert.That(again.Bond.Trust, Is.EqualTo(dog.Bond.Trust).Within(0.001f), "The same dog, the same trust");
            Assert.That(again.X, Is.EqualTo(3f));
            Assert.That(loaded.Animals.Count, Is.EqualTo(1));
        }
    }
}
