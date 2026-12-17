using System.Collections;
using System.Linq;
using Aetherforge.Interaction;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 1.4B: the fountain of the square is the user's Tripo model, alone (no second basin under it), with water
    /// drawn at its real level, places to drink within reach, places to sit that suit a body, and a basin nobody enters.
    /// </summary>
    public sealed class FountainTests : BrumevalSession
    {
        private const string Source = "univers/stone-water-fountain";

        private static Transform Fountain => GameObject.Find("World/Village/Fountain").transform;

        [UnityTest]
        public IEnumerator TheFountainIsTheTripoModelAndStandsAlone()
        {
            SourceAsset[] sources = Object.FindObjectsByType<SourceAsset>(FindObjectsInactive.Include).Where(s => s.ManifestId == Source).ToArray();
            Assert.That(sources, Has.Length.EqualTo(1), "One fountain from the Tripo source");
            Assert.That(sources[0].transform, Is.SameAs(Fountain), "It keeps the old fountain's name and place");
            Vector3 centre = Fountain.position;
            // Any other mesh standing in the basin would be a second fountain (the old Quaternius one).
            string[] others = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
                .Where(r => !r.transform.IsChildOf(Fountain) && Flat(r.bounds.center - centre).magnitude < 1.8f && r.bounds.size.y > 0.3f)
                .Select(r => r.name).ToArray();
            Assert.That(others, Is.Empty, "Nothing else stands in the basin");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaterFillsTheBasinBelowTheRim()
        {
            Transform water = Fountain.Find("Water");
            Assert.That(water, Is.Not.Null, "The basin holds its own water surface");
            Vector3 centre = Fountain.position;
            float rim = RimTop(centre);
            Assert.That(rim - centre.y, Is.InRange(0.7f, 1.1f), "The rim is at leaning height");
            Assert.That(water.position.y, Is.InRange(rim - 0.25f, rim - 0.05f), "Water a hand below the rim");
            // Seen from above, the water hides the floor of the basin: the first surface met is the water.
            Assert.That(Physics.Raycast(centre + new Vector3(1.2f, 4f, 0f), Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Collide));
            Assert.That(hit.point.y, Is.GreaterThan(water.position.y - 0.05f), "Water surface over the basin floor, hit " + hit.collider.name);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DrinkingPlacesReachTheWaterFromOutsideTheRim()
        {
            WaterSpot[] spots = Object.FindObjectsByType<WaterSpot>(FindObjectsInactive.Exclude).Where(s => s.Id.StartsWith("water.fountain.")).ToArray();
            Assert.That(spots, Has.Length.GreaterThanOrEqualTo(2));
            Vector3 centre = Fountain.position;
            float waterLevel = Fountain.Find("Water").position.y;
            foreach (WaterSpot spot in spots)
            {
                Assert.That(Flat(spot.transform.position - centre).magnitude, Is.GreaterThan(1.95f), spot.Id + ": the feet stay outside the rim");
                Assert.That(Flat(spot.Water - centre).magnitude, Is.InRange(0.85f, 1.4f), spot.Id + ": the hands reach into the basin, beside the pillar");
                Assert.That(Flat(spot.Water - spot.transform.position).magnitude, Is.LessThan(1.1f), spot.Id + ": within arm's reach");
                Assert.That(spot.Water.y, Is.EqualTo(waterLevel).Within(0.03f), spot.Id + ": on the water itself");
                Assert.That(Physics.CheckCapsule(spot.transform.position + Vector3.up * 0.35f, spot.transform.position + Vector3.up * 1.6f, 0.28f,
                    1 | (1 << 9), QueryTriggerInteraction.Ignore), Is.False, spot.Id + ": a body fits there");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheFountainSeatsAreBenchesFacingTheBasin()
        {
            Vector3 centre = Fountain.position;
            for (int i = 0; i < 4; i++)
            {
                Seat seat = Object.FindObjectsByType<Seat>(FindObjectsInactive.Exclude).Single(s => s.Id == "seat.fountain." + i);
                float ground = Terrain.activeTerrain.SampleHeight(seat.Surface) + Terrain.activeTerrain.transform.position.y;
                Assert.That(seat.Surface.y - ground, Is.InRange(0.40f, 0.55f), seat.Id + ": a seat at the height of a seat");
                Assert.That(Vector3.Dot(seat.transform.forward, Flat(centre - seat.Surface).normalized), Is.GreaterThan(0.6f), seat.Id + ": facing the fountain");
                Assert.That(seat.ApproachIsClear(), seat.Id + ": room for the feet, obstacle " + seat.ApproachObstacle());
            }
            yield return null;
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator NobodyWalksIntoTheBasinFromAnySide()
        {
            Vector3 centre = Fountain.position;
            foreach (float angle in new[] { 30f, 120f, 210f, 300f })
            {
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                yield return StandNear(centre, outward, 3.6f);
                yield return Hold(2.5f, Keys.wKey);
                Assert.That(Flat(Position - centre).magnitude, Is.GreaterThan(1.75f), "From " + angle + "°: stopped by the rim");
                Assert.That(Position.y - centre.y, Is.LessThan(0.3f), "From " + angle + "°: never climbed onto the rim");
            }
        }

        private static float RimTop(Vector3 centre)
        {
            float top = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 probe = centre + Quaternion.Euler(0f, 22.5f + 45f * i, 0f) * Vector3.forward * 1.55f + Vector3.up * 4f;
                if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)) top = Mathf.Max(top, hit.point.y);
            }
            return top;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
