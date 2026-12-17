using System;
using System.Linq;
using Aetherforge.Domain.Life;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4E: bells from the belfry, conversations between residents, the inn's music.</summary>
    public sealed class SoundscapeTests
    {
        private static DateTime At(int day, int hour, int minute = 0) => new DateTime(2026, 12, day, hour, minute, 0);

        [Test]
        public void TheBellsRingAtSevenNoonAndSevenOnceEach()
        {
            var bells = new Belfry("bethel", new[] { 7, 12, 19 });
            Assert.That(bells.Check(At(17, 6, 59)), Is.Null);
            Assert.That(bells.Check(At(17, 7, 0)), Is.EqualTo(7));
            Assert.That(bells.Check(At(17, 7, 0)), Is.Null, "Never twice for the same date, place and hour");
            Assert.That(bells.Check(At(17, 7, 1)), Is.Null);
            Assert.That(bells.Check(At(17, 12, 0)), Is.EqualTo(12));
        }

        [Test]
        public void AfterTheMacSleptOnlyTheLastMissedRingCanStillBeHeardAndNeverABurst()
        {
            var bells = new Belfry("bethel", new[] { 7, 12, 19 });
            bells.Check(At(17, 6, 0));
            // The Mac wakes at 19:01, after missing 7, 12 and 19.
            Assert.That(bells.Check(At(17, 19, 1)), Is.EqualTo(19), "The ring of this very hour, if still within its minute window");
            Assert.That(bells.Check(At(17, 19, 2)), Is.Null);
            var late = new Belfry("bethel", new[] { 7, 12, 19 });
            late.Check(At(17, 6, 0));
            Assert.That(late.Check(At(17, 13, 30)), Is.Null, "Long after noon: no catch-up");
        }

        [Test]
        public void AClockTurnedBackOrARepeatedHourDoesNotRingAgain()
        {
            var bells = new Belfry("bethel", new[] { 7, 12, 19 });
            Assert.That(bells.Check(At(17, 12, 0)), Is.EqualTo(12));
            Assert.That(bells.Check(At(17, 11, 59)), Is.Null);
            Assert.That(bells.Check(At(17, 12, 0)), Is.Null, "Same date and hour after the clock went back");
            Assert.That(bells.Check(At(18, 7, 0)), Is.EqualTo(7), "A new day rings again");
        }

        private static Neighbour N(string id, float x, bool busy = false, bool hands = false, string role = null) =>
            new Neighbour { Id = id, X = x, Z = 0f, Busy = busy, HandsFull = hands, Role = role };

        [Test]
        public void TwoResidentsWhoMeetTalkWithOneInitiatorAndSharedTurns()
        {
            var talk = new Conversations(new Random(4));
            talk.Know("mira", "tobias");
            Chat chat = talk.Consider(N("mira", 0f), N("tobias", 1.5f), now: 0f, facts: f => false);
            Assert.That(chat, Is.Not.Null);
            Assert.That(chat.Initiator, Is.EqualTo("mira"));
            Assert.That(talk.IsTalking("mira") && talk.IsTalking("tobias"));
            Assert.That(chat.Lines.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(chat.Lines.Select(l => l.Speaker).Distinct().Count(), Is.EqualTo(2), "Each speaks in turn");
            Assert.That(talk.Consider(N("mira", 0f), N("lina", 1f), 1f, f => false), Is.Null, "One conversation per participant");
        }

        [Test]
        public void StrangersOrBusyHandsOnlyNodAndThePairRemembersItsTopics()
        {
            var talk = new Conversations(new Random(4));
            Chat nod = talk.Consider(N("mira", 0f), N("ezra", 1.5f), 0f, f => false);
            Assert.That(nod.Lines.Single().Key, Is.EqualTo("life.talk.nod"), "A stranger in a hurry: a nod");
            talk.End(nod);
            talk.Know("mira", "tobias");
            Chat tray = talk.Consider(N("mira", 0f), N("tobias", 1.5f, hands: true), 1f, f => false);
            Assert.That(tray.Lines.Single().Key, Is.EqualTo("life.talk.nod"), "Hands on a tray: a nod");
            talk.End(tray);
            Assert.That(talk.Consider(N("mira", 0f), N("tobias", 1.5f), 5f, f => false), Is.Null, "Greeted a moment ago");
            Chat first = talk.Consider(N("mira", 0f), N("tobias", 1.5f), 200f, f => false);
            talk.End(first);
            Chat second = talk.Consider(N("mira", 0f), N("tobias", 1.5f), 400f, f => false);
            if (second != null) Assert.That(second.Topic, Is.Not.EqualTo(first.Topic), "A topic already discussed is not repeated");
        }

        [Test]
        public void ATopicIsOnlyRaisedWhenItsEventReallyHappenedAndTheSpeakersCanKnowIt()
        {
            var talk = new Conversations(new Random(1));
            talk.Know("mira", "tobias");
            for (int i = 0; i < 6; i++)
            {
                Chat c = talk.Consider(N("mira", 0f), N("tobias", 1.5f), i * 1000f, f => false);
                if (c == null) continue;
                Assert.That(c.Topic, Is.Not.EqualTo("convoy_lanterns"), "The convoy never came");
                talk.End(c);
            }
            var told = new Conversations(new Random(1));
            told.Know("mira", "tobias");
            bool raised = false;
            for (int i = 0; i < 12 && !raised; i++)
            {
                Chat c = told.Consider(N("mira", 0f), N("tobias", 1.5f), i * 1000f, f => f == "event.convoy_before_rain");
                if (c == null) continue;
                raised = c.Topic == "convoy_lanterns";
                told.End(c);
            }
            Assert.That(raised, "Once the event happened, the line can be heard");
        }

        [Test]
        public void SomeoneWhoLeavesEndsTheConversationForBoth()
        {
            var talk = new Conversations(new Random(4));
            talk.Know("mira", "tobias");
            Chat chat = talk.Consider(N("mira", 0f), N("tobias", 1.5f), 0f, f => false);
            talk.Leave("tobias");
            Assert.That(talk.IsTalking("mira"), Is.False);
            Assert.That(chat.Ended);
        }

        [Test]
        public void TheMusicianPlaysInTheEveningWithPausesAndStopsAtClosing()
        {
            var music = new Repertoire(new[] { new Tune("tune.bethel_morning", 90f), new Tune("tune.river_song", 120f) }, new Random(2));
            Assert.That(music.Playing(hour: 15, seconds: 0f), Is.Null, "Not in the afternoon");
            string first = music.Playing(20, 0f);
            Assert.That(first, Is.Not.Null);
            Assert.That(music.Playing(20, 60f), Is.EqualTo(first));
            Assert.That(music.Playing(20, 125f), Is.Null.Or.Not.EqualTo(first), "A pause or the next tune");
            Assert.That(music.Playing(23, 0f), Is.Null, "Closing time");
        }
    }
}
