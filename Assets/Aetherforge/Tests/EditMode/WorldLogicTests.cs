using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Creatures;
using Aetherforge.Domain.Dialogue;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Movement;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class WorldLogicTests
    {
        private const float Dt = 1f / 60f;

        private static void Run(DoorState door, float seconds, bool obstructed = false)
        {
            for (float t = 0f; t < seconds; t += Dt) door.Step(Dt, obstructed);
        }

        [Test]
        public void DoorOpensThenCloses()
        {
            var door = new DoorState(0.8f);
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Closed));
            Assert.That(door.Interact(), Is.EqualTo(DoorResult.Opening));
            Assert.That(door.Interact(), Is.EqualTo(DoorResult.Busy), "A moving door ignores repeated commands");
            Run(door, 1f);
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Open));
            Assert.That(door.Progress, Is.EqualTo(1f));
            Assert.That(door.Interact(), Is.EqualTo(DoorResult.Closing));
            Run(door, 1f);
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Closed));
        }

        [Test]
        public void LockedDoorRefusesUntilUnlocked()
        {
            var door = new DoorState(0.8f, locked: true);
            Assert.That(door.Interact(), Is.EqualTo(DoorResult.Locked));
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Locked));
            door.Unlock();
            Assert.That(door.Interact(), Is.EqualTo(DoorResult.Opening));
        }

        [Test]
        public void ObstructedClosingReopensInsteadOfPushing()
        {
            var door = new DoorState(0.8f, open: true);
            door.Interact();
            Run(door, 0.3f);
            float progress = door.Progress;
            door.Step(Dt, obstructed: true);
            Assert.That(door.Progress, Is.GreaterThanOrEqualTo(progress));
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Opening));
            Run(door, 1f);
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Open));
        }

        [Test]
        public void ObstructedOpeningWaits()
        {
            var door = new DoorState(0.8f);
            door.Interact();
            Run(door, 0.2f);
            float progress = door.Progress;
            Run(door, 0.5f, obstructed: true);
            Assert.That(door.Progress, Is.EqualTo(progress));
            Run(door, 1f);
            Assert.That(door.Phase, Is.EqualTo(DoorPhase.Open));
        }

        private static DialogueGraph Graph() => new DialogueGraph(new[]
        {
            new DialogueNode("hello", "text.hello",
                new DialogueChoice("choice.accept", "thanks", DialogueEffect.AcceptQuest),
                new DialogueChoice("choice.about", "about"),
                new DialogueChoice("choice.leave", null),
                new DialogueChoice("choice.secret", "thanks", DialogueEffect.None, DialogueCondition.QuestActive)),
            new DialogueNode("about", "text.about", new DialogueChoice("choice.back", "hello")),
            new DialogueNode("thanks", "text.thanks", new DialogueChoice("choice.leave", null))
        });

        [Test]
        public void DialogueFollowsChoicesAndAppliesEffects()
        {
            var effects = new List<DialogueEffect>();
            var runner = new DialogueRunner(Graph(), condition => condition == DialogueCondition.None, effect => { effects.Add(effect); return true; });
            runner.Start("hello");
            Assert.That(runner.Choices.Count, Is.EqualTo(3), "Choices with unmet conditions are hidden");
            Assert.That(runner.Choose(1));
            Assert.That(runner.Node.Id, Is.EqualTo("about"));
            runner.Choose(0);
            runner.Choose(0);
            Assert.That(effects, Is.EqualTo(new[] { DialogueEffect.AcceptQuest }));
            Assert.That(runner.Node.Id, Is.EqualTo("thanks"));
            runner.Choose(0);
            Assert.That(runner.IsActive, Is.False);
            Assert.That(runner.Choose(0), Is.False);
        }

        [Test]
        public void DialogueCanBeCancelledAndRejectsBrokenGraphs()
        {
            var runner = new DialogueRunner(Graph(), _ => true, _ => true);
            int ended = 0;
            runner.Ended += () => ended++;
            runner.Start("hello");
            runner.Cancel();
            runner.Cancel();
            Assert.That(ended, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { new DialogueNode("a", "t", new DialogueChoice("c", "nowhere")) }));
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { new DialogueNode("a", "t") }), "A node without a way out would trap the player");
        }

        [Test]
        public void ARefusedEffectLeavesTheConversationWhereItIs()
        {
            bool room = false;
            var runner = new DialogueRunner(Graph(), _ => true, _ => room);
            runner.Start("hello");
            Assert.That(runner.Choose(0), Is.False);
            Assert.That(runner.Node.Id, Is.EqualTo("hello"));
            room = true;
            Assert.That(runner.Choose(0));
            Assert.That(runner.Node.Id, Is.EqualTo("thanks"));
        }

        [Test]
        public void GuardianGreetsOncePerVisitAndRecognizesANewApproach()
        {
            var guardian = new GuardianRoutine(3, new Random(2));
            guardian.Step(0.2f, 4f, false);
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.GreetPlayer));
            for (int i = 0; i < 900; i++)
            {
                guardian.Step(0.2f, 3f, true);
                if (i > 30) Assert.That(guardian.Phase, Is.Not.EqualTo(GuardianPhase.GreetPlayer));
            }
            guardian.Step(0.2f, 10f, true);
            guardian.Step(0.2f, 4f, false);
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.GreetPlayer));
        }

        [Test]
        public void GuardianWalksObservesAndGreets()
        {
            var guardian = new GuardianRoutine(3, new Random(1));
            var seen = new HashSet<GuardianPhase>();
            for (int i = 0; i < 60 * 60; i++)
            {
                guardian.Step(Dt, playerDistance: 50f, arrived: i % 240 == 239);
                seen.Add(guardian.Phase);
                Assert.That(guardian.Waypoint, Is.InRange(0, 2));
            }
            Assert.That(seen, Is.SupersetOf(new[] { GuardianPhase.Idle, GuardianPhase.WalkToPoint, GuardianPhase.ObserveEnvironment }));
            guardian.Step(Dt, 3f, false);
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.GreetPlayer));
        }

        [Test]
        public void GuardianNeverWalksAwayFromSomeoneStandingNextToHer()
        {
            var guardian = new GuardianRoutine(3, new Random(1));
            for (int i = 0; i < 60 * 20 && guardian.Phase != GuardianPhase.WalkToPoint; i++) guardian.Step(Dt, 50f, false);
            for (int i = 0; i < 60 * 60; i++)
            {
                guardian.Step(Dt, 1.5f, false);
                Assert.That(guardian.Phase, Is.Not.EqualTo(GuardianPhase.WalkToPoint));
            }
            for (int i = 0; i < 60 * 12 && guardian.Phase != GuardianPhase.WalkToPoint; i++) guardian.Step(Dt, 50f, false);
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.WalkToPoint), "She resumes once alone");
        }

        [Test]
        public void DialogueSuspendsTheRoutineThenGivesItBack()
        {
            var guardian = new GuardianRoutine(3, new Random(1));
            guardian.BeginDialogue();
            for (int i = 0; i < 600; i++) guardian.Step(Dt, 30f, true);
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.Dialogue));
            guardian.EndDialogue();
            Assert.That(guardian.Phase, Is.EqualTo(GuardianPhase.ReturnToRoutine));
            for (int i = 0; i < 600 && guardian.Phase == GuardianPhase.ReturnToRoutine; i++) guardian.Step(Dt, 30f, true);
            Assert.That(guardian.Phase, Is.Not.EqualTo(GuardianPhase.Dialogue).And.Not.EqualTo(GuardianPhase.ReturnToRoutine));
        }

        [Test]
        public void LumelinFleesASprinterButStaysCuriousAboutACrouchedPlayer()
        {
            var lumelin = new LumelinBrain(new Random(3));
            lumelin.Step(Dt, new PlayerSense(6f, 6.5f, false, 0f), false);
            Assert.That(lumelin.Phase, Is.EqualTo(LumelinPhase.MoveAway));

            lumelin = new LumelinBrain(new Random(3));
            lumelin.Step(Dt, new PlayerSense(3f, 4.5f, false, 0f), false);
            Assert.That(lumelin.Phase, Is.EqualTo(LumelinPhase.MoveAway), "Running straight at it is enough");

            lumelin = new LumelinBrain(new Random(3));
            for (int i = 0; i < 60 * 8; i++) lumelin.Step(Dt, new PlayerSense(6f, 0f, true, i * Dt), false);
            Assert.That(lumelin.Phase, Is.EqualTo(LumelinPhase.ApproachCuriously).Or.EqualTo(LumelinPhase.ObservePlayer));
            lumelin.Step(Dt, new PlayerSense(0.8f, 1.5f, true, 0f), false);
            Assert.That(lumelin.Phase, Is.EqualTo(LumelinPhase.MoveAway), "Sudden proximity startles it");
        }

        [Test]
        public void LumelinTransitionsStayBounded()
        {
            var lumelin = new LumelinBrain(new Random(5));
            var random = new Random(9);
            int transitions = 0;
            LumelinPhase last = lumelin.Phase;
            for (int i = 0; i < 60 * 60; i++)
            {
                lumelin.Step(Dt, new PlayerSense(4f + 3f * (float)random.NextDouble(), 3f, false, 0f), i % 90 == 0);
                if (lumelin.Phase == last) continue;
                transitions++;
                last = lumelin.Phase;
            }
            Assert.That(transitions, Is.LessThan(60), "No flickering between states for a minute of noisy input");
        }

        [Test]
        public void LumelinOnlyPicksReachableDestinationsInsideItsTerritory()
        {
            var home = new PlanarVector(10f, -4f);
            var random = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                Assert.That(Territory.TryPick(home, 8f, random, p => p.X > 10f, out PlanarVector target));
                Assert.That((target - home).Magnitude, Is.LessThanOrEqualTo(8f));
                Assert.That(target.X, Is.GreaterThan(10f));
            }
            Assert.That(Territory.TryPick(home, 8f, random, _ => false, out _), Is.False, "Gives up instead of searching forever");
        }
    }
}
