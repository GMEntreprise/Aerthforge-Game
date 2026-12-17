using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.6B: the two leaves of Béthel's gate, one state for both.</summary>
    public sealed class GateTests
    {
        private static void Run(GateState gate, float seconds, bool blocked = false)
        {
            for (float t = 0f; t < seconds; t += 0.05f) gate.Step(0.05f, blocked);
        }

        [Test]
        public void TwentyOpeningsAndClosingsLeaveTheLeavesWhereTheStateSays()
        {
            var gate = new GateState(duration: 3f);
            for (int i = 0; i < 20; i++)
            {
                Assert.That(gate.Request(GateCommand.Open, sweepClear: true), Is.EqualTo(GateReply.Opening));
                Run(gate, 3.2f);
                Assert.That(gate.Phase, Is.EqualTo(GatePhase.Open));
                Assert.That(gate.Request(GateCommand.Close, sweepClear: true), Is.EqualTo(GateReply.Closing));
                Run(gate, 3.2f);
                Assert.That(gate.Phase, Is.EqualTo(GatePhase.Closed), "Cycle " + i);
                Assert.That(gate.Progress, Is.Zero);
            }
        }

        [Test]
        public void OnePressIsOneRequestAndTheClosedGateStaysClosed()
        {
            var gate = new GateState(3f, open: true);
            Assert.That(gate.Request(GateCommand.Close, true), Is.EqualTo(GateReply.Closing));
            Assert.That(gate.Request(GateCommand.Close, true), Is.EqualTo(GateReply.Busy), "A second press while moving changes nothing");
            Run(gate, 3.2f);
            Run(gate, 10f);
            Assert.That(gate.Phase, Is.EqualTo(GatePhase.Closed), "Nothing reopens it by itself");
            Assert.That(gate.PromptKey, Is.EqualTo("gate.open"));
            Assert.That(gate.BlocksPassage, Is.True);
        }

        [Test]
        public void SomeoneInTheSweepIsAskedToStepBack()
        {
            var gate = new GateState(3f, open: true);
            Assert.That(gate.Request(GateCommand.Close, sweepClear: false), Is.EqualTo(GateReply.StepBack));
            Assert.That(gate.Phase, Is.EqualTo(GatePhase.Open));
        }

        [Test]
        public void ALeafStoppedBySomeoneHoldsItsAngleAndResumesFromThere()
        {
            var gate = new GateState(3f, open: true);
            gate.Request(GateCommand.Close, true);
            Run(gate, 1.5f);
            float reached = gate.Progress;
            Run(gate, 2f, blocked: true);
            Assert.That(gate.Phase, Is.EqualTo(GatePhase.Held));
            Assert.That(gate.Progress, Is.EqualTo(reached).Within(1e-4f), "Neither crushes nor jumps back");
            Assert.That(gate.PromptKey, Is.EqualTo("gate.wait"));
            Run(gate, 3f);
            Assert.That(gate.Phase, Is.EqualTo(GatePhase.Closed), "Once clear, it finishes closing");
        }

        [Test]
        public void ALockedGateRefusesAndTheStateIsSaved()
        {
            var gate = new GateState(3f);
            gate.Locked = true;
            Assert.That(gate.Request(GateCommand.Open, true), Is.EqualTo(GateReply.Locked));
            gate.Locked = false;
            gate.Request(GateCommand.Open, true);
            Run(gate, 1f);
            var data = new SaveData();
            gate.WriteTo(data, "bethel.gate.south");
            var loaded = new GateState(3f);
            loaded.ReadFrom(data, "bethel.gate.south");
            Assert.That(loaded.Phase, Is.EqualTo(GatePhase.Opening), "A gate saved half way goes on the same way");
            Assert.That(loaded.Progress, Is.EqualTo(gate.Progress).Within(0.01f));
        }
    }
}
