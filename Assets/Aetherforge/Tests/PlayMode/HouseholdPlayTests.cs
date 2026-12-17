using System.Collections;
using System.Linq;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.7E on the real scene: Mira and Tobias come home for dinner, then sleep in beds of their own.</summary>
    public sealed class HouseholdPlayTests : BrumevalSession
    {
        [UnityTest, Timeout(400000)]
        public IEnumerator TheMillersMeetForDinnerAndSleepInTheirOwnBeds()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 19f * 60f + 10f;
            yield return StandAt(-4f, -8f, 0f);
            VillageLife village = Object.FindAnyObjectByType<VillageLife>();
            VillageResident[] residents = Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude);
            VillageResident mira = residents.Single(r => r.Id == "mira"), tobias = residents.Single(r => r.Id == "tobias");
            Assert.That(tobias.HomeDoor, Is.EqualTo(mira.HomeDoor), "One home for both");
            Domain.Life.Household home = village.HouseholdOf(mira.HomeDoor);
            Assert.That(home.Members, Is.EquivalentTo(new[] { "mira", "tobias" }));
            Time.timeScale = 4f;
            try
            {
                float limit = Time.realtimeSinceStartup + 150f;
                while (!(home.IsHome("mira") && home.IsHome("tobias")) && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(home.IsHome("mira") && home.IsHome("tobias"), "Both home in the evening (mira " + mira.Routine.Phase + ", tobias " + tobias.Routine.Phase + ")");
                Assert.That(home.DinnerStarted(Time.time), "Dinner together");
            }
            finally
            {
                Time.timeScale = 1f;
            }
            Context.State.Clock.MinuteOfDay = 23f * 60f;
            // At night they are home where nobody sees them; the camera looks away from the house.
            Look(180f);
            bool InBed(string id) => (Context.State.Places.HeldBy(id) ?? string.Empty).StartsWith("bed.");
            for (float t = 0f; t < 25f && !(InBed("mira") && InBed("tobias")); t += 0.5f) yield return Seconds(0.5f);
            string a = Context.State.Places.HeldBy("mira"), b = Context.State.Places.HeldBy("tobias");
            Assert.That(a, Does.StartWith("bed."), $"Mira in a bed: {a} (home {mira.IsHome}, hidden {mira.IsHidden}, inside {mira.IsInside}, phase {mira.Routine.Phase})");
            Assert.That(b, Does.StartWith("bed."), "Tobias in a bed: " + b);
            Assert.That(a, Is.Not.EqualTo(b), "Beds of their own");
        }
    }
}
