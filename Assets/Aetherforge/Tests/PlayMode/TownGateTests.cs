using System.Collections;
using Aetherforge.Domain.Life;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.6B on the real scene, with the real controls: Béthel's south gate closes, holds and opens.</summary>
    public sealed class TownGateTests : BrumevalSession
    {
        private TownGate Gate => Object.FindAnyObjectByType<TownGate>();
        private Vector3 Centre => Gate.transform.position;

        /// <summary>
        /// The residents are held still and Elian, whose round crosses the gate, waits on the square: these tests are
        /// about the leaves and the player. Residents stopping the leaves are covered by the step-back test.
        /// </summary>
        private void QuietTown()
        {
            Object.FindAnyObjectByType<World.VillageLife>().enabled = false;
            foreach (World.VillageResident r in Object.FindObjectsByType<World.VillageResident>(FindObjectsInactive.Exclude))
                if ((r.transform.position - Centre).sqrMagnitude < 15f * 15f) r.transform.position = new Vector3(6f, r.transform.position.y, -4f);
        }

        /// <summary>South of the gate (outside the town), facing north, at a distance.</summary>
        private IEnumerator Outside(float distance) => StandAt(Centre.x, Centre.z - distance, 0f);

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGateClosesFromOutsideStaysClosedAndBlocksThePassage()
        {
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Open), "Open by day");
            QuietTown();
            yield return Outside(1.1f);
            Assert.That(Interactor.Target, Is.SameAs(Gate), "The gate is offered, target " + Interactor.Target);
            yield return Tap(Keys.eKey);
            yield return Tap(Keys.eKey);
            yield return Seconds(4f);
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Closed), "Both leaves closed by one press, the second ignored");
            yield return Seconds(3f);
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Closed), "Nothing reopens it");
            yield return Hold(3f, Keys.wKey);
            Assert.That(Position.z, Is.LessThan(Centre.z), "A closed gate cannot be walked through");
            yield return Outside(1.1f);
            yield return Tap(Keys.eKey);
            yield return Seconds(4f);
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Open));
            yield return Hold(3.5f, Keys.wKey);
            Assert.That(Position.z, Is.GreaterThan(Centre.z + 1f), "Open, the passage is free");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SomeoneInTheSweepIsAskedToStepBackAndTheLeavesNeverPassThroughThem()
        {
            // Under the arch, next to the left leaf's path.
            yield return StandAt(Centre.x - 1.3f, Centre.z + 1.2f, 180f);
            Assert.That(Gate.SweepIsClear(), Is.False, "Standing where the leaf passes");
            Assert.That(Gate.PromptKey, Is.EqualTo("gate.step_back"));
            InteractionReport refused = Gate.Complete();
            Assert.That(refused.MessageKey, Is.EqualTo("gate.step_back"));
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Open));
            yield return Outside(1.1f);
            Gate.Complete();
            yield return Seconds(4f);
            Assert.That(Gate.State.Phase, Is.EqualTo(GatePhase.Closed));
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator TwentyCyclesLeaveBothLeavesConsistent()
        {
            QuietTown();
            yield return Outside(4f);
            Transform left = Gate.transform.Find("GateLeftHinge"), right = Gate.transform.Find("GateRightHinge");
            for (int i = 0; i < 20; i++)
            {
                Gate.Complete();
                yield return Seconds(3.5f);
                bool open = Gate.State.Phase == GatePhase.Open;
                Assert.That(Gate.State.Phase, Is.EqualTo(i % 2 == 0 ? GatePhase.Closed : GatePhase.Open), "Cycle " + i);
                Assert.That(Mathf.DeltaAngle(left.localEulerAngles.y, -right.localEulerAngles.y), Is.EqualTo(0f).Within(1f), "Leaves mirror each other");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, left.localEulerAngles.y)), Is.EqualTo(open ? 90f : 0f).Within(1f)); // 3.1A: square to the passage (GateFit.OpenAngle)
            }
        }
    }
}
