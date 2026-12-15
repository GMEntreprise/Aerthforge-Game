using System;
using System.Linq;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Fishing and tutorials: rules without Unity.</summary>
    public sealed class ActivityTests
    {
        private static readonly ItemId Roach = new ItemId("fish.roach"), Trout = new ItemId("fish.trout"), Golden = new ItemId("fish.golden_trout");

        private static FishTable Table() => new FishTable(new[]
        {
            new FishDefinition(Roach, FishRarity.Common, Waters.Calm | Waters.Running),
            new FishDefinition(Trout, FishRarity.Uncommon, Waters.Running),
            new FishDefinition(Golden, FishRarity.Rare, Waters.Spring, fromHour: 5, toHour: 9)
        });

        private static InventoryState Bag(int slots = 4) => new InventoryState(new ItemCatalog(new[]
        {
            new ItemDefinition(Roach, "fish.roach", "fish.roach.description", 10), new ItemDefinition(Trout, "fish.trout", "fish.trout.description", 10),
            new ItemDefinition(Golden, "fish.golden_trout", "fish.golden_trout.description", 10)
        }), slots);

        private static FishingSession Session(InventoryState bag, int seed = 4, bool assisted = false) =>
            new FishingSession(Table(), bag, new Random(seed), new FishingRules { Assisted = assisted });

        private static FishingConditions Running(int hour = 12) => new FishingConditions { Water = Waters.Running, Hour = hour, Weather = Weather.Clear };

        [Test]
        public void ALineIsCastWaitsForABiteAndIsHooked()
        {
            InventoryState bag = Bag();
            FishingSession fishing = Session(bag);
            Assert.That(fishing.Cast(Running()), Is.True);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Waiting));
            for (int i = 0; i < 400 && fishing.Phase == FishingPhase.Waiting; i++) fishing.Tick(0.1f, false);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Bite));
            Assert.That(fishing.Hook(), Is.True);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Reeling));
        }

        [Test]
        public void HookingTooEarlyScaresTheFishAway()
        {
            FishingSession fishing = Session(Bag());
            fishing.Cast(Running());
            Assert.That(fishing.Hook(), Is.False);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Failed));
        }

        [Test]
        public void ABiteNotAnsweredInTimeIsLost()
        {
            FishingSession fishing = Session(Bag());
            fishing.Cast(Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Tick(FishingRules.BiteWindow + 0.1f, false);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Failed));
        }

        [Test]
        public void AfterTheStrikeThereIsTimeToReadTheGaugeBeforeTheLineSnaps()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                FishingSession fishing = Session(Bag(), seed);
                fishing.Cast(Running());
                while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
                fishing.Hook();
                for (int i = 0; i < 30; i++) fishing.Tick(0.05f, reeling: true);
                Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Reeling), "1.5 s of reeling from the strike, seed " + seed);
            }
        }

        [Test]
        public void TensionStaysWithinItsBoundsAndBreaksTheLineWhenHeldTooLong()
        {
            FishingSession fishing = Session(Bag());
            fishing.Cast(Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Hook();
            for (int i = 0; i < 300 && fishing.Phase == FishingPhase.Reeling; i++)
            {
                fishing.Tick(0.05f, reeling: true);
                Assert.That(fishing.Tension, Is.InRange(0f, 1f));
            }
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Failed), "Reeling without pause snaps the line");
        }

        [Test]
        public void ReelingWithPausesLandsTheFishOnceInTheBag()
        {
            InventoryState bag = Bag();
            FishingSession fishing = Session(bag);
            ItemId? caught = Land(fishing);
            Assert.That(caught, Is.Not.Null);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Caught));
            Assert.That(bag.QuantityOf(caught.Value), Is.EqualTo(1));
            Assert.That(fishing.Collect(), Is.Null, "The reward is given once");
            Assert.That(bag.QuantityOf(caught.Value), Is.EqualTo(1));
        }

        /// <summary>Reels while the tension is low, rests while it is high: what a player does watching the gauge.</summary>
        private static ItemId? Land(FishingSession fishing, FishingConditions? conditions = null)
        {
            fishing.Cast(conditions ?? Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Hook();
            for (int i = 0; i < 2000 && fishing.Phase == FishingPhase.Reeling; i++) fishing.Tick(0.05f, fishing.Tension < 0.6f);
            return fishing.Phase == FishingPhase.Caught ? fishing.Collect() : null;
        }

        [Test]
        public void TheAssistedModeForgivesTimingButStillNeedsReeling()
        {
            FishingSession fishing = Session(Bag(), assisted: true);
            fishing.Cast(Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Tick(FishingRules.BiteWindow * 2f, false);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Bite), "No missed bite when assisted");
            fishing.Hook();
            for (int i = 0; i < 2000 && fishing.Phase == FishingPhase.Reeling; i++) fishing.Tick(0.05f, true);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Caught), "Tension never snaps the line when assisted");
        }

        [Test]
        public void AFullBagKeepsTheFishOnTheLineInsteadOfLosingIt()
        {
            InventoryState bag = Bag(slots: 1);
            bag.Add(Roach, 10);
            FishingSession fishing = new FishingSession(Table(), bag, new Random(4), new FishingRules());
            fishing.Cast(Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Hook();
            for (int i = 0; i < 2000 && fishing.Phase == FishingPhase.Reeling; i++) fishing.Tick(0.05f, fishing.Tension < 0.6f);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Caught));
            Assert.That(fishing.Collect(), Is.Null);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Caught), "Still on the line: nothing lost, nothing duplicated");
            Assert.That(fishing.LastRefusal, Is.EqualTo(InventoryResult.InsufficientCapacity));
        }

        [Test]
        public void AFishStillOnTheLineIsNeverReplacedByANewCast()
        {
            InventoryState bag = Bag(slots: 1);
            bag.Add(Roach, 10);
            FishingSession fishing = Session(bag);
            fishing.Cast(Running());
            while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
            fishing.Hook();
            for (int i = 0; i < 2000 && fishing.Phase == FishingPhase.Reeling; i++) fishing.Tick(0.05f, fishing.Tension < 0.6f);
            fishing.Collect();
            Assert.That(fishing.HasCatchOnLine);
            Assert.That(fishing.Cast(Running()), Is.False, "The fish on the line is not thrown back silently");
            bag.Remove(Roach, 10);
            Assert.That(fishing.Collect(), Is.Not.Null, "Room in the bag: the same fish goes in");
            Assert.That(fishing.HasCatchOnLine, Is.False);
        }

        [Test]
        public void CancellingAtAnyMomentEndsCleanly()
        {
            foreach (int stop in new[] { 0, 1, 2 })
            {
                InventoryState bag = Bag();
                FishingSession fishing = Session(bag);
                fishing.Cast(Running());
                if (stop >= 1) while (fishing.Phase == FishingPhase.Waiting) fishing.Tick(0.1f, false);
                if (stop >= 2) fishing.Hook();
                fishing.Cancel();
                Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Idle));
                Assert.That(bag.Slots.All(s => s.IsEmpty));
            }
        }

        [Test]
        public void FishDependOnTheWaterAndTheHour()
        {
            FishTable table = Table();
            Assert.That(table.Possible(new FishingConditions { Water = Waters.Calm, Hour = 12 }).Select(f => f.Item), Is.EquivalentTo(new[] { Roach }));
            Assert.That(table.Possible(new FishingConditions { Water = Waters.Spring, Hour = 12 }), Is.Empty);
            Assert.That(table.Possible(new FishingConditions { Water = Waters.Spring, Hour = 6 }).Select(f => f.Item), Is.EquivalentTo(new[] { Golden }));
        }

        [Test]
        public void CastingWhereNothingLivesIsRefused()
        {
            FishingSession fishing = Session(Bag());
            Assert.That(fishing.Cast(new FishingConditions { Water = Waters.Spring, Hour = 12 }), Is.False);
            Assert.That(fishing.Phase, Is.EqualTo(FishingPhase.Idle));
        }

        [Test]
        public void TheSameSeedCatchesTheSameFish()
        {
            Assert.That(Land(Session(Bag(), seed: 9)), Is.EqualTo(Land(Session(Bag(), seed: 9))));
        }

        // ------------------------------------------------------------ tutorials

        private static TutorialTracker Tutorials() => new TutorialTracker(new[]
        {
            new TutorialStep("tutorial.move", TutorialAction.Moved),
            new TutorialStep("tutorial.camera", TutorialAction.TurnedCamera),
            new TutorialStep("tutorial.map", TutorialAction.OpenedMap, after: "tutorial.camera")
        });

        [Test]
        public void ATutorialIsShownUntilItsActionIsDoneNotUntilItIsSeen()
        {
            TutorialTracker tutorials = Tutorials();
            Assert.That(tutorials.Current?.Id, Is.EqualTo("tutorial.move"));
            tutorials.Report(TutorialAction.TurnedCamera);
            Assert.That(tutorials.Current?.Id, Is.EqualTo("tutorial.move"), "Shown in order; doing a later one early still counts");
            tutorials.Report(TutorialAction.Moved);
            Assert.That(tutorials.Current?.Id, Is.EqualTo("tutorial.map"), "The camera one was already done");
            Assert.That(tutorials.IsDone("tutorial.camera"));
        }

        [Test]
        public void ATutorialTiedToAPlaceOnlyShowsThereAndNeverBlocksTheOthers()
        {
            var tutorials = new TutorialTracker(new[]
            {
                new TutorialStep("tutorial.move", TutorialAction.Moved),
                new TutorialStep("tutorial.fish", TutorialAction.Fished, after: "tutorial.move", context: "fishing-spot"),
                new TutorialStep("tutorial.journal", TutorialAction.OpenedJournal, after: "tutorial.move")
            });
            tutorials.Report(TutorialAction.Moved);
            Assert.That(tutorials.CurrentIn(new string[0])?.Id, Is.EqualTo("tutorial.journal"), "Away from the water, fishing waits and the next lesson shows");
            Assert.That(tutorials.CurrentIn(new[] { "fishing-spot" })?.Id, Is.EqualTo("tutorial.fish"), "At a fishing spot, the fishing lesson comes first");
            tutorials.Report(TutorialAction.OpenedJournal);
            Assert.That(tutorials.CurrentIn(new string[0]), Is.Null, "Nothing to show far from the water once the rest is done");
            Assert.That(tutorials.Current, Is.Null, "Without a context, a place-bound lesson is never shown");
        }

        [Test]
        public void TutorialsCanBeSkippedDisabledAndReplayed()
        {
            TutorialTracker tutorials = Tutorials();
            tutorials.Skip();
            Assert.That(tutorials.Current?.Id, Is.EqualTo("tutorial.camera"));
            tutorials.Enabled = false;
            Assert.That(tutorials.Current, Is.Null);
            tutorials.Enabled = true;
            tutorials.ReplayAll();
            Assert.That(tutorials.Current?.Id, Is.EqualTo("tutorial.move"));
        }

        [Test]
        public void CompletedTutorialsAreSaved()
        {
            TutorialTracker tutorials = Tutorials();
            tutorials.Report(TutorialAction.Moved);
            var data = new SaveData();
            tutorials.WriteTo(data);
            TutorialTracker later = Tutorials();
            later.ReadFrom(data);
            Assert.That(later.IsDone("tutorial.move"));
            Assert.That(later.Current?.Id, Is.EqualTo("tutorial.camera"));
        }
    }
}
