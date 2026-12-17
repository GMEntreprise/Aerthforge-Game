using System.Linq;
using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4C: knocking, private entry, windows and shutters.</summary>
    public sealed class HomeTests
    {
        private const string Door = "brumeval.millerhouse.door";

        private static Occupant Home(string id, bool asleep = false, bool busy = false, bool reach = true, bool hears = true) =>
            new Occupant { Id = id, AtHome = true, Asleep = asleep, Busy = busy, CanReachDoor = reach, Hears = hears };

        [Test]
        public void TenKnocksMakeOneRequestAndSendOneResident()
        {
            var calls = new DoorCalls();
            Occupant[] house = { Home("mira"), Home("tobias") };
            KnockReply first = calls.Knock(Door, "player", 0f, house);
            Assert.That(first.Kind, Is.EqualTo(KnockReplyKind.Coming));
            for (int i = 1; i < 10; i++)
                Assert.That(calls.Knock(Door, "player", i * 0.3f, house).Kind, Is.EqualTo(KnockReplyKind.AlreadyComing));
            Assert.That(calls.Active.Count(), Is.EqualTo(1));
            Assert.That(calls.ResponderFor(Door), Is.EqualTo("mira"));
        }

        [Test]
        public void ABusyResidentAnswersInAMomentAndAFreeOneIsPreferred()
        {
            var calls = new DoorCalls();
            Assert.That(calls.Knock(Door, "player", 0f, new[] { Home("mira", busy: true), Home("tobias") }).Responder, Is.EqualTo("tobias"));
            var other = new DoorCalls();
            KnockReply reply = other.Knock(Door, "player", 0f, new[] { Home("mira", busy: true) });
            Assert.That(reply.Kind, Is.EqualTo(KnockReplyKind.InAMoment));
            Assert.That(reply.LineKey, Is.EqualTo("npc.knock.moment"));
        }

        [Test]
        public void AnEmptyHouseOrASleeperGivesNoGhostVoice()
        {
            var calls = new DoorCalls();
            KnockReply empty = calls.Knock(Door, "player", 0f, new Occupant[0]);
            Assert.That(empty.Kind, Is.EqualTo(KnockReplyKind.Nobody));
            Assert.That(empty.Responder, Is.Null);
            KnockReply asleep = calls.Knock(Door, "player", 5f, new[] { Home("mira", asleep: true) });
            Assert.That(asleep.Kind, Is.EqualTo(KnockReplyKind.Nobody), "Nobody answers a door they did not hear");
            KnockReply deaf = calls.Knock(Door, "player", 9f, new[] { Home("mira", hears: false) });
            Assert.That(deaf.Kind, Is.EqualTo(KnockReplyKind.Nobody));
        }

        [Test]
        public void ABlockedPathOrAVisitorWhoLeavesEndsTheWaitWithoutCrossingTheDoor()
        {
            var calls = new DoorCalls();
            Assert.That(calls.Knock(Door, "player", 0f, new[] { Home("mira", reach: false) }).Kind, Is.EqualTo(KnockReplyKind.Nobody));
            calls.Knock(Door, "player", 1f, new[] { Home("mira") });
            calls.Update(1f + DoorCalls.LongestWait + 0.1f, visitorStillThere: _ => true);
            Assert.That(calls.ResponderFor(Door), Is.Null, "A bounded wait");
            Assert.That(calls.LastEnd, Is.EqualTo(DoorCallEnd.TimedOut));
            calls.Knock(Door, "player", 30f, new[] { Home("mira") });
            calls.Update(31f, visitorStillThere: _ => false);
            Assert.That(calls.ResponderFor(Door), Is.Null);
            Assert.That(calls.LastEnd, Is.EqualTo(DoorCallEnd.VisitorLeft));
        }

        [Test]
        public void TheResidentWhoArrivesOpensAndTheRequestEnds()
        {
            var calls = new DoorCalls();
            calls.Knock(Door, "player", 0f, new[] { Home("mira") });
            Assert.That(calls.Arrived(Door, "tobias"), Is.False, "Only the one who answered");
            Assert.That(calls.Arrived(Door, "mira"), Is.True);
            Assert.That(calls.LastEnd, Is.EqualTo(DoorCallEnd.Opened));
            Assert.That(calls.Active, Is.Empty);
        }

        [Test]
        public void OnlyWitnessesWhoPerceiveTheEntryReactAndOnlyOnce()
        {
            var privacy = new Privacy();
            Assert.That(privacy.Enter(Door, "player", invited: false, now: 0f, witnesses: new Witness[0]), Is.Empty, "Nobody saw");
            Assert.That(privacy.Enter(Door, "player", false, 1f, new[] { new Witness("mira", perceives: false) }), Is.Empty);
            Reaction[] seen = privacy.Enter(Door, "player", false, 2f, new[] { new Witness("mira", true), new Witness("tobias", true) });
            Assert.That(seen.Count(r => r.LineKey != null), Is.EqualTo(1), "One speaks; the others only look up");
            Assert.That(seen.Select(r => r.Resident), Is.EquivalentTo(new[] { "mira", "tobias" }));
            Assert.That(seen.Single(r => r.LineKey != null).LineKey, Is.EqualTo("npc.privacy.surprised"));
            Assert.That(privacy.Enter(Door, "player", false, 4f, new[] { new Witness("mira", true) }), Is.Empty, "No reproach on a loop");
            Reaction[] welcome = privacy.Enter(Door, "player", invited: true, now: 400f, witnesses: new[] { new Witness("mira", true, friendly: true) });
            Assert.That(welcome.Single().LineKey, Is.EqualTo("npc.privacy.welcome"));
        }

        [Test]
        public void WindowsAirInTheMorningCloseInTheRainAndShutAtNight()
        {
            Assert.That(WindowHabits.Wanted(hour: 8, raining: false), Is.EqualTo(new WindowWish(open: 1f, shutters: false)));
            Assert.That(WindowHabits.Wanted(hour: 8, raining: true).Open, Is.Zero, "Rain coming in: closed");
            Assert.That(WindowHabits.Wanted(hour: 14, raining: false).Open, Is.Zero, "Aired once, then closed");
            Assert.That(WindowHabits.Wanted(hour: 21, raining: false).Shutters, Is.True);
            Assert.That(WindowHabits.Wanted(hour: 3, raining: false).Shutters, Is.True);
        }

        [Test]
        public void AWindowMovesProgressivelyLetsSoundInByItsOpeningAndIsSaved()
        {
            var windows = new Windows();
            windows.Register("brumeval.inn.window.0");
            windows.Want("brumeval.inn.window.0", new WindowWish(1f, false));
            windows.Advance(Windows.SwingSeconds / 2f);
            float half = windows["brumeval.inn.window.0"].Open;
            Assert.That(half, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(windows.OutsideSound("brumeval.inn.window.0"), Is.EqualTo(Windows.ClosedSound + (1f - Windows.ClosedSound) * half).Within(0.01f));
            windows.Advance(Windows.SwingSeconds);
            windows.Want("brumeval.inn.window.0", new WindowWish(1f, shutters: true));
            // The window closes, then the shutters: two movements.
            windows.Advance(Windows.SwingSeconds);
            Assert.That(windows["brumeval.inn.window.0"].Shutters, Is.Zero, "Not through an open window");
            windows.Advance(Windows.SwingSeconds);
            Assert.That(windows["brumeval.inn.window.0"].Open, Is.Zero, "Shutters close over a closed window");
            Assert.That(windows["brumeval.inn.window.0"].Shutters, Is.EqualTo(1f).Within(0.01f));
            var data = new SaveData();
            windows.WriteTo(data);
            var loaded = new Windows();
            loaded.ReadFrom(data);
            loaded.Register("brumeval.inn.window.0");
            Assert.That(loaded["brumeval.inn.window.0"].Shutters, Is.EqualTo(1f).Within(0.01f));
        }
    }
}
