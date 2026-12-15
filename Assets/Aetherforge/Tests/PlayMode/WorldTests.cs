using System;
using System.Collections;
using System.Linq;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.World;
using Aetherforge.Settings;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>World clock, discoveries, maps and tutorials, played through the controls (phase 2.6).</summary>
    public sealed class WorldTests : BrumevalSession
    {
        private static IEnumerator Until(Func<bool> condition, float seconds, string reason)
        {
            for (float left = seconds; !condition(); left -= Time.deltaTime)
            {
                Assert.That(left, Is.GreaterThan(0f), reason);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TimePassesWhileExploringAndStopsInThePauseMenu()
        {
            WorldClock clock = Context.State.Clock;
            float start = clock.MinuteOfDay;
            yield return Seconds(5f);
            Assert.That(clock.MinuteOfDay, Is.GreaterThan(start + 2f));
            yield return Tap(Keys.escapeKey);
            float paused = clock.MinuteOfDay;
            yield return RealSeconds(1f);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(paused), "The world waits for the player");
            yield return Tap(Keys.escapeKey);
            Assert.That(Hud.Status.TimeText, Does.Contain(clock.Time.Substring(0, 2)));
        }

        [UnityTest]
        public IEnumerator EnteringTheVillageDiscoversItOnceAndNamesIt()
        {
            PlaceRegistry places = Context.State.Locations;
            Assert.That(places.IsDiscovered("place.bethel"), Is.False);
            yield return StandAt(2f, -6f, 0f);
            yield return Until(() => places.IsDiscovered("place.bethel"), 2f, "Discovered on entering");
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.PlaceText, Is.EqualTo("Béthel"));
            Assert.That(Hud.DiscoveryText, Is.EqualTo("Béthel"), "A banner names the place");
            int discovered = 0;
            places.Discovered += _ => discovered++;
            yield return StandAt(-1.5f, -45f, 0f);
            yield return StandAt(2f, -6f, 0f);
            yield return Seconds(1f);
            Assert.That(discovered, Is.Zero, "Coming back announces nothing");
        }

        [UnityTest]
        public IEnumerator OnAFrenchKeyboardTheMapIsTheKeyMarkedMAndIsShownAsM()
        {
            // AZERTY: the key that types "m" sits where QWERTY has ";", and the QWERTY "M" position types ",".
            LabelKey(UnityEngine.InputSystem.Key.M, ",");
            LabelKey(UnityEngine.InputSystem.Key.Semicolon, "m");
            yield return StandAt(2f, -6f, 0f);
            var input = UnityEngine.Object.FindAnyObjectByType<Aetherforge.Character.PlayerInputReader>();
            Assert.That(input.BindingOf("Map"), Is.EqualTo("M"), "The hint names the key the player sees");
            yield return Tap(Keys.semicolonKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Map), "The key marked M opens the map");
            yield return Tap(Keys.semicolonKey);
        }

        [UnityTest]
        public IEnumerator TheFishingLessonOnlyShowsAtAFishingSpot()
        {
            foreach (Aetherforge.Domain.Activities.TutorialAction action in System.Enum.GetValues(typeof(Aetherforge.Domain.Activities.TutorialAction)))
                if (action != Aetherforge.Domain.Activities.TutorialAction.Fished) Context.State.Tutorials.Report(action);
            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(1f);
            yield return Tap(Keys.gKey);
            yield return Seconds(0.6f);
            Assert.That(Hud.Tutorial.Text, Does.Not.Contain(Hud.Kit["tutorial.fish.title"]), "No fishing lesson while greeting in the square");
            Aetherforge.Interaction.FishingSpot spot = UnityEngine.Object.FindObjectsByType<Aetherforge.Interaction.FishingSpot>(FindObjectsSortMode.None)[0];
            Vector3 at = spot.transform.position - spot.transform.forward * 2f;
            yield return StandAt(at.x, at.z, spot.transform.eulerAngles.y);
            yield return Seconds(1.2f);
            Assert.That(Hud.Tutorial.Text, Does.Contain(Hud.Kit["tutorial.fish.title"]), "At the water, the fishing lesson shows");
        }

        [UnityTest]
        public IEnumerator TheMapOpensSetsAWaypointAndTheMinimapShowsIt()
        {
            yield return StandAt(2f, -6f, 0f);
            yield return Tap(Keys.mKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Map));
            yield return null;
            Assert.That(Hud.Map.IsOpen);
            Assert.That(Context.State.Tutorials.IsDone("tutorial.map"));
            Hud.Map.SetWaypoint(new Vector2(0.6f, 0.55f));
            MapPoint expected = Context.Assets.BuildProjection().ToWorld(new MapPoint(0.6f, 0.55f));
            Assert.That(Context.State.Locations.Waypoint, Is.EqualTo(expected));
            yield return Seconds(0.2f);
            Assert.That(Hud.Map.MarkerCount, Is.GreaterThanOrEqualTo(2), "Player and waypoint at least");
            Vector3 before = Position;
            yield return Tap(Keys.mKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            Assert.That(Vector3.Distance(before, Position), Is.LessThan(0.01f), "A waypoint never moves the player");
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.GoalText, Does.Contain("m"));
            Assert.That(Hud.Status.MarkerCount, Is.GreaterThanOrEqualTo(1));
        }

        [UnityTest]
        public IEnumerator ATutorialEndsOnlyWhenItsActionIsDone()
        {
            Context.State.Tutorials.ReplayAll();
            yield return Seconds(0.5f);
            Assert.That(Hud.Tutorial.Text, Does.StartWith("Premiers pas"));
            Assert.That(Hud.Tutorial.Text, Does.Contain("WASD"), "The real controls of the device");
            yield return Seconds(3f);
            Assert.That(Context.State.Tutorials.IsDone("tutorial.move"), Is.False, "Seeing it is not doing it");
            yield return Hold(1.5f, Keys.wKey);
            Assert.That(Context.State.Tutorials.IsDone("tutorial.move"));
            yield return Seconds(0.2f);
            Assert.That(Hud.Tutorial.Text, Does.StartWith("Regarder autour"));
        }

        [UnityTest]
        public IEnumerator TheStatusFollowsTheChosenLanguage()
        {
            yield return StandAt(2f, -6f, 0f);
            yield return Seconds(0.5f);
            Context.Settings.Set(SettingId.Language, 1f);
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.PlaceText, Is.EqualTo("Bethel"));
            Assert.That(Hud.Status.TimeText, Does.StartWith("Day"));
            Context.Settings.Set(SettingId.Language, 2f);
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.TimeText, Does.StartWith("Día"));
        }
    
        [UnityTest]
        public IEnumerator OnRealTimeTheValleyShowsTheHourOfThePlayersClock()
        {
            DateTime home = new DateTime(2026, 12, 15, 22, 30, 0);
            Context.State.Clock.RealTime = () => home;
            yield return Seconds(1f);
            yield return RealSeconds(0.4f); // the status line refreshes four times a second, in real time
            Assert.That(Context.State.Clock.Time, Is.EqualTo("22:30"));
            Assert.That(Hud.Status.TimeText, Does.Contain("22:30"));
            Assert.That(UnityEngine.Object.FindAnyObjectByType<WorldAtmosphere>().Night, Is.GreaterThan(0.9f), "Night over the valley at half past ten in the evening");
            home = home.AddHours(1);
            yield return Seconds(0.1f);
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.TimeText, Does.Contain("23:30"));
        }

        [UnityTest]
        public IEnumerator AtNightResidentsGoHomeUnseenAndTheWatchmanStaysOut()
        {
            VillageResident[] residents = UnityEngine.Object.FindAnyObjectByType<VillageLife>().Residents;
            VillageResident elian = residents.Single(r => r.Id == "elian");
            // Looking at the square: nobody vanishes in plain sight.
            yield return StandAt(-1.5f, -14f, 10f);
            Context.State.Clock.MinuteOfDay = 22f * 60f;
            yield return Seconds(1.5f);
            Vector3 eyes = View.transform.position;
            foreach (VillageResident seen in residents.Where(r => r.IsVisibleFrom(eyes) && View.WorldToViewportPoint(r.FocusPoint).z > 0f))
                Assert.That(seen.IsHidden, Is.False, seen.Id + " stays while watched");
            // Turning away, then back: most of the village is home, never the watchman.
            Look(190f, 5f);
            yield return Seconds(2.5f);
            Assert.That(elian.IsHidden, Is.False, "Elian keeps watch");
            Assert.That(residents.Count(r => r.IsHome), Is.GreaterThanOrEqualTo(4));
            Context.State.Clock.MinuteOfDay = 8f * 60f;
            yield return Seconds(2.5f);
            Assert.That(residents.Count(r => r.IsHome), Is.Zero, "Back out at dawn");
        }

        [UnityTest]
        public IEnumerator TheJournalNamesTheTrackedObjectiveThatTheMapShows()
        {
            const string quest = "quest.whispers_of_the_arch";
            Assert.That(Context.State.Quests.Accept(quest));
            yield return Tap(Keys.jKey);
            yield return Seconds(0.3f);
            Button track = Hud.Kit.Root.Q<Button>("track-" + quest);
            Assert.That(track, Is.Not.Null, "An active quest can be tracked");
            Assert.That(track.text, Is.EqualTo("Objectif suivi"), "The only active quest is tracked");
            Assert.That(track.enabledSelf, Is.False);
            Assert.That(Context.State.Tutorials.IsDone("tutorial.journal"));
            yield return Tap(Keys.jKey);
            yield return RealSeconds(0.4f);
            Assert.That(Hud.Status.GoalText, Does.StartWith("Objectif"));
        }
}
}
