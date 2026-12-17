using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.1E and test B02: a tankard of the inn, filled, sipped, put down, saved, never debited twice.</summary>
    public sealed class TankardTests
    {
        private static Tankards Inn(out Tankard mug)
        {
            var all = new Tankards();
            mug = all.Add("tankard.inn.1", owner: "inn.golden_oak", TankardStatus.OnTable, capacityMl: 400);
            return all;
        }

        [Test]
        public void ThreeSipsOfAHundredLeaveNothingAndAFourthIsRefused()
        {
            Tankards all = Inn(out Tankard mug);
            Assert.That(all.Fill(mug.Id, Drink.Ale, 300), Is.EqualTo(TankardRefusal.None));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(all.BeginSip(mug.Id, out SipToken sip), Is.EqualTo(TankardRefusal.None), "sip " + (i + 1));
                Assert.That(all.Swallow(sip), Is.EqualTo(100));
            }
            Assert.That(mug.VolumeMl, Is.EqualTo(0));
            Assert.That(all.BeginSip(mug.Id, out _), Is.EqualTo(TankardRefusal.Empty), "An empty tankard does not swallow");
        }

        [Test]
        public void CancellingBeforeTheSwallowKeepsEverythingAndTwoEventsDebitOnce()
        {
            Tankards all = Inn(out Tankard mug);
            all.Fill(mug.Id, Drink.Water, 300);
            all.BeginSip(mug.Id, out SipToken first);
            all.Cancel(first);
            Assert.That(mug.VolumeMl, Is.EqualTo(300), "Cancelled before the first commitment");
            Assert.That(all.Swallow(first), Is.EqualTo(0), "A cancelled sip is never swallowed");

            int effects = 0;
            all.Swallowed += (_, ml) => effects++;
            all.BeginSip(mug.Id, out SipToken second);
            Assert.That(all.Swallow(second), Is.EqualTo(100));
            Assert.That(all.Swallow(second), Is.EqualTo(0), "Two animation events, one debit");
            all.Cancel(second);
            Assert.That(mug.VolumeMl, Is.EqualTo(200), "Cancelling after the swallow gives nothing back");
            Assert.That(effects, Is.EqualTo(1), "One effect");
        }

        [Test]
        public void OneSipAtATimeAndTheLastSipIsWhatIsLeft()
        {
            Tankards all = Inn(out Tankard mug);
            all.Fill(mug.Id, Drink.Water, 150);
            Assert.That(all.BeginSip(mug.Id, out SipToken a), Is.EqualTo(TankardRefusal.None));
            Assert.That(all.BeginSip(mug.Id, out _), Is.EqualTo(TankardRefusal.Busy), "The hands already own the tankard");
            Assert.That(all.Swallow(a), Is.EqualTo(100));
            all.BeginSip(mug.Id, out SipToken b);
            Assert.That(all.Swallow(b), Is.EqualTo(50));
            Assert.That(mug.VolumeMl, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void NoAccidentalMixingAndNoOverflow()
        {
            Tankards all = Inn(out Tankard mug);
            all.Fill(mug.Id, Drink.Ale, 100);
            Assert.That(all.Fill(mug.Id, Drink.Water, 100), Is.EqualTo(TankardRefusal.Mixed));
            Assert.That(all.Fill(mug.Id, Drink.Ale, 1000), Is.EqualTo(TankardRefusal.None));
            Assert.That(mug.VolumeMl, Is.EqualTo(400), "Filled to the brim, no further");
            Assert.That(all.Fill(mug.Id, Drink.Ale, 10), Is.EqualTo(TankardRefusal.Full));
        }

        [Test]
        public void ABorrowedTankardStaysTheInnsAndCannotBeKeptButCanBePutDown()
        {
            Tankards all = Inn(out Tankard mug);
            Assert.That(all.Take(mug.Id, "player"), Is.EqualTo(TankardRefusal.None));
            Assert.That(mug.Status, Is.EqualTo(TankardStatus.Borrowed));
            Assert.That(mug.Holder, Is.EqualTo("player"));
            Assert.That(mug.Owner, Is.EqualTo("inn.golden_oak"));
            Assert.That(all.Take(mug.Id, "mira"), Is.EqualTo(TankardRefusal.Taken), "One holder");
            Assert.That(all.Stow(mug.Id), Is.EqualTo(TankardRefusal.NotYours), "Borrowed: put it down, do not pocket it");
            Assert.That(all.PutDown(mug.Id, "table.inn.3"), Is.EqualTo(TankardRefusal.None));
            Assert.That(mug.Status, Is.EqualTo(TankardStatus.OnTable));
            Assert.That(mug.Place, Is.EqualTo("table.inn.3"));
        }

        [Test]
        public void ABoughtTankardIsThePlayersAndCanBeStowed()
        {
            Tankards all = Inn(out Tankard mug);
            all.Take(mug.Id, "player");
            all.Sell(mug.Id, "player");
            Assert.That(mug.Owner, Is.EqualTo("player"));
            Assert.That(all.Stow(mug.Id), Is.EqualTo(TankardRefusal.None));
            Assert.That(mug.Status, Is.EqualTo(TankardStatus.Stowed));
        }

        [Test]
        public void SavingBetweenSipsKeepsTheSameTankardAndVolume()
        {
            Tankards all = Inn(out Tankard mug);
            all.Take(mug.Id, "player");
            all.Fill(mug.Id, Drink.Ale, 300);
            all.BeginSip(mug.Id, out SipToken sip);
            all.Swallow(sip);
            all.BeginSip(mug.Id, out SipToken pending);
            var data = new SaveData();
            all.WriteTo(data);

            var loaded = new Tankards();
            loaded.Add("tankard.inn.1", owner: "inn.golden_oak", TankardStatus.OnTable, capacityMl: 400);
            loaded.ReadFrom(data);
            Tankard again = loaded["tankard.inn.1"];
            Assert.That(again.VolumeMl, Is.EqualTo(200), "A sip in progress is not saved as drunk");
            Assert.That(again.Content, Is.EqualTo(Drink.Ale));
            Assert.That(again.Holder, Is.EqualTo("player"));
            Assert.That(again.Status, Is.EqualTo(TankardStatus.Borrowed));
            Assert.That(loaded.BeginSip("tankard.inn.1", out _), Is.EqualTo(TankardRefusal.None), "No sip left hanging");
        }
    }
}
