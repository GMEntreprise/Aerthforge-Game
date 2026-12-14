using System;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class ResidentRoutineTests
    {
        private static RoutineStep Work(string spot, float seconds) => new RoutineStep(ResidentActivity.Work, spot, seconds);
        private static RoutineStep Sit(string seat, float seconds) => new RoutineStep(ResidentActivity.Sit, seat, seconds);
        private static RoutineStep Observe(string spot, float seconds) => new RoutineStep(ResidentActivity.Observe, spot, seconds);

        private static ResidentRoutine Routine(params RoutineStep[] steps) => new ResidentRoutine("lina", steps, new Random(3));

        [Test]
        public void AResidentWalksToEachPlaceThenDoesWhatItCameFor()
        {
            ResidentRoutine routine = Routine(Work("flowers", 5f), Observe("river", 4f));
            routine.Tick(0.1f, default);
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Walking));
            Assert.That(routine.Destination, Is.EqualTo("flowers"));
            routine.Tick(0.1f, new ResidentPerception { Arrived = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Performing));
            Assert.That(routine.Activity, Is.EqualTo(ResidentActivity.Work));
            routine.Tick(5.1f, new ResidentPerception { Arrived = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Idle), "A natural pause between two activities");
            routine.Tick(ResidentRoutine.LongestPause + 0.1f, new ResidentPerception { Arrived = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Walking));
            Assert.That(routine.Destination, Is.EqualTo("river"));
        }

        [Test]
        public void AnUnreachablePlaceIsGivenUpAfterAFewAttempts()
        {
            ResidentRoutine routine = Routine(Work("cellar", 5f), Observe("river", 4f));
            routine.Tick(0.1f, default);
            for (int i = 0; i < ResidentRoutine.Attempts; i++) routine.Tick(0.1f, new ResidentPerception { Blocked = true });
            Assert.That(routine.Destination, Is.EqualTo("river"), "No endless retries");
            Assert.That(routine.GivenUp, Is.EqualTo(1));
        }

        [Test]
        public void ASeatIsOnlyTakenWhenItCanBeReserved()
        {
            var places = new Reservations();
            places.TryReserve("bench.fountain.1", "player");
            ResidentRoutine routine = Routine(Sit("bench.fountain.1", 10f), Observe("river", 4f));
            routine.Places = places;
            routine.Tick(0.1f, default);
            Assert.That(routine.Destination, Is.EqualTo("river"), "An occupied seat is not a destination");

            places.Release("bench.fountain.1", "player");
            ResidentRoutine second = Routine(Sit("bench.fountain.1", 10f));
            second.Places = places;
            second.Tick(0.1f, default);
            Assert.That(places.OwnerOf("bench.fountain.1"), Is.EqualTo("lina"), "Reserved before walking there");
            second.Tick(0.1f, new ResidentPerception { Arrived = true });
            Assert.That(second.Activity, Is.EqualTo(ResidentActivity.Sit));
            second.Tick(10.1f, new ResidentPerception { Arrived = true });
            Assert.That(second.Phase, Is.EqualTo(ResidentPhase.Leaving), "Stands up before anything else");
            second.Tick(0.1f, new ResidentPerception { Arrived = true, Stood = true });
            Assert.That(places.IsFree("bench.fountain.1"), "Released once standing");
        }

        [Test]
        public void AConversationPausesTheRoutineAndGivesItBack()
        {
            ResidentRoutine routine = Routine(Work("flowers", 5f));
            routine.Tick(0.1f, default);
            routine.Tick(0.1f, new ResidentPerception { Arrived = true });
            routine.Tick(1f, new ResidentPerception { Arrived = true, Talking = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Talking));
            routine.Tick(30f, new ResidentPerception { Arrived = true, Talking = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Talking), "Time does not run during the talk");
            routine.Tick(0.1f, new ResidentPerception { Arrived = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Performing));
            routine.Tick(3.95f, new ResidentPerception { Arrived = true });
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Performing), "The work resumes where it stopped");
        }

        [Test]
        public void StepsOutsideTheirHoursAreSkipped()
        {
            var night = new RoutineStep(ResidentActivity.Inside, "home", 30f) { From = 21, To = 6 };
            ResidentRoutine routine = Routine(night, Work("stall", 5f));
            routine.Tick(0.1f, new ResidentPerception { Hour = 12 });
            Assert.That(routine.Destination, Is.EqualTo("stall"));
            ResidentRoutine late = Routine(night, Work("stall", 5f));
            late.Tick(0.1f, new ResidentPerception { Hour = 23 });
            Assert.That(late.Destination, Is.EqualTo("home"), "A range may wrap past midnight");
        }

        [Test]
        public void ARoutineWithNothingPossibleRestsInPlace()
        {
            var places = new Reservations();
            places.TryReserve("seat", "player");
            ResidentRoutine routine = Routine(Sit("seat", 5f));
            routine.Places = places;
            for (int i = 0; i < 100; i++) routine.Tick(0.2f, default);
            Assert.That(routine.Phase, Is.EqualTo(ResidentPhase.Idle));
        }

        [Test]
        public void InvalidRoutinesAreRefused()
        {
            Assert.Throws<ArgumentException>(() => new ResidentRoutine("x", Array.Empty<RoutineStep>(), new Random(1)));
            Assert.Throws<ArgumentException>(() => new ResidentRoutine("x", new[] { Work("", 3f) }, new Random(1)));
            Assert.Throws<ArgumentException>(() => new ResidentRoutine("x", new[] { Work("a", 0f) }, new Random(1)));
        }
    }
}
