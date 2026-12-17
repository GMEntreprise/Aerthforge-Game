using Aetherforge.Domain.Life;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4C: one interruptible action path for the player and the residents.</summary>
    public sealed class LifeActionTests
    {
        private Reservations _places;
        private ActionLedger _ledger;
        private int _effects;

        [SetUp]
        public void Prepare()
        {
            _places = new Reservations();
            _ledger = new ActionLedger(_places);
            _effects = 0;
        }

        private ActionRun Start(string actor, string target) => _ledger.Begin(actor, "drink", target, () => _effects++);

        [Test]
        public void TwoActorsAimingAtOnePlaceGetOneReservation()
        {
            ActionRun first = Start("aubin", "water.stream.0");
            ActionRun second = Start("mira", "water.stream.0");
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Null, "The second asks for another place");
            Assert.That(_places.OwnerOf("water.stream.0"), Is.EqualTo("aubin"));
        }

        [Test]
        public void CancellingBeforeTheContactHasNoEffectAndFreesThePlace()
        {
            ActionRun run = Start("aubin", "water.stream.0");
            run.Arrive();
            _ledger.Cancel(run.Id);
            Assert.That(_effects, Is.Zero);
            Assert.That(_places.IsFree("water.stream.0"));
            Assert.That(run.Phase, Is.EqualTo(ActionPhase.Cancelled));
        }

        [Test]
        public void TheContactAppliesTheEffectOnceEvenWhenTheNotifyRepeats()
        {
            ActionRun run = Start("aubin", "water.stream.0");
            run.Arrive();
            Assert.That(_ledger.Contact(run.Id), Is.True);
            Assert.That(_ledger.Contact(run.Id), Is.False, "A repeated notify is ignored");
            _ledger.Cancel(run.Id);
            Assert.That(_effects, Is.EqualTo(1), "Cancelling after the contact keeps the effect");
            Assert.That(_places.IsFree("water.stream.0"));
        }

        [Test]
        public void AStaleNotifyFromAnEarlierRunIsIgnored()
        {
            ActionRun old = Start("aubin", "water.stream.0");
            _ledger.Cancel(old.Id);
            ActionRun current = Start("aubin", "water.stream.0");
            Assert.That(current.Id, Is.Not.EqualTo(old.Id));
            Assert.That(_ledger.Contact(old.Id), Is.False, "The notify of a cancelled run arrives late");
            Assert.That(_effects, Is.Zero);
            current.Arrive();
            Assert.That(_ledger.Contact(current.Id), Is.True);
            Assert.That(_effects, Is.EqualTo(1));
        }

        [Test]
        public void NoContactBeforeArrivingAndOrphanReservationsExpire()
        {
            ActionRun run = Start("aubin", "water.stream.0");
            Assert.That(_ledger.Contact(run.Id), Is.False, "Never reaches from afar");
            _ledger.Advance(ActionLedger.OrphanSeconds + 1f);
            Assert.That(run.Phase, Is.EqualTo(ActionPhase.Expired));
            Assert.That(_places.IsFree("water.stream.0"), "A forgotten reservation is released");
        }

        [Test]
        public void FinishingReleasesTheTargetForTheNextActor()
        {
            ActionRun run = Start("aubin", "water.stream.0");
            run.Arrive();
            _ledger.Contact(run.Id);
            _ledger.Finish(run.Id);
            Assert.That(run.Phase, Is.EqualTo(ActionPhase.Done));
            Assert.That(Start("mira", "water.stream.0"), Is.Not.Null);
        }
    }
}
