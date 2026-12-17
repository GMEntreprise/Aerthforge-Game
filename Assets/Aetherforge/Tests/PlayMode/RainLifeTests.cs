using System.Collections;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.World;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4F on the real scene: shelters, wet clothes and footprints in the rain.</summary>
    public sealed class RainLifeTests : BrumevalSession
    {
        private RainLife Rain => Object.FindAnyObjectByType<RainLife>();

        private void Weather(Weather weather)
        {
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(weather);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator ResidentsShelterUnderARoofAndGoBackAfterALull()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f;
            yield return StandAt(4f, -6f, 0f);
            Weather(Domain.World.Weather.LightRain);
            Time.timeScale = 4f;
            try
            {
                yield return RealSeconds(4f);
                VillageResident[] sheltering = Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude).Where(r => r.IsSheltering).ToArray();
                Assert.That(sheltering, Is.Not.Empty, "Someone goes for shelter");
                yield return RealSeconds(15f);
                int under = sheltering.Count(r => r.IsHidden || Physics.Raycast(r.transform.position + Vector3.up * 1.9f, Vector3.up, 12f, 1 | (1 << 9), QueryTriggerInteraction.Ignore));
                string detail = string.Join("; ", sheltering.Select(r =>
                {
                    string shelter = Context.State.Life.Shelters.Of(r.Id);
                    Transform place = shelter == null ? null : GameObject.Find("Life/Rain/" + shelter)?.transform;
                    return r.Id + " " + shelter + " at " + (place == null ? -1f : Vector3.Distance(place.position, r.transform.position)).ToString("0.0") + " m, roof " + (Physics.Raycast(r.transform.position + Vector3.up * 1.9f, Vector3.up, out RaycastHit roof, 12f, 1 | (1 << 9), QueryTriggerInteraction.Ignore) ? roof.collider.name : "none");
                }));
                Assert.That(under, Is.GreaterThanOrEqualTo(sheltering.Length / 2 + 1), "Most of them reached a roof or went indoors: " + under + " of " + sheltering.Length + " — " + detail);
                foreach (string shelter in new[] { "shelter.gate" })
                    if (GameObject.Find("Life/Rain/" + shelter) != null)
                        Assert.That(Context.State.Life.Shelters.Occupancy(shelter), Is.LessThanOrEqualTo(4), "Never more than the shelter holds");
                // Normal speed from here: the lull is counted in the world's seconds.
                Time.timeScale = 1f;
                Weather(Domain.World.Weather.Clear);
                yield return Seconds(30f);
                Assert.That(Rain.Sheltering, Is.True, "A short dry spell is not enough");
                yield return Seconds(40f);
                Assert.That(Rain.Sheltering, Is.False, "After a long enough lull, back to their day");
                Assert.That(Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude).Any(r => r.IsSheltering), Is.False);
            }
            finally
            {
                Time.timeScale = 1f;
            }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator ClothesGetWetInTheRainAndDryUnderTheGate()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f;
            yield return StandAt(4f, -6f, 0f);
            Weather(Domain.World.Weather.LightRain);
            yield return Seconds(30f);
            float wet = Rain.WetnessOf(EquipmentSlot.Torso);
            Assert.That(wet, Is.GreaterThan(0.1f), "The tunic is wet");
            Assert.That(Rain.WetnessOf(EquipmentSlot.Feet), Is.LessThan(wet), "Boots take the rain last");
            Vector3 gate = GameObject.Find("Life/Rain/shelter.gate").transform.position;
            yield return StandAt(gate.x, gate.z, 0f);
            yield return Seconds(20f);
            Assert.That(Rain.WetnessOf(EquipmentSlot.Torso), Is.LessThan(wet + 0.01f), "Under the gate it stops getting wetter");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BootsLeavePrintsInTheMudButNotOnDryStone()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f;
            Weather(Domain.World.Weather.Clear);
            yield return StandAt(0f, -6f, 0f);
            yield return Hold(2f, Keys.wKey);
            Assert.That(Rain.PrintCount, Is.Zero, "Dry paving keeps no print");
            Weather(Domain.World.Weather.LightRain);
            yield return StandAt(-0.9f, -45f, 20f);
            yield return Hold(2.5f, Keys.wKey);
            Assert.That(Rain.PrintCount, Is.GreaterThan(1), "The muddy path keeps the boots' prints");
        }
    }
}
