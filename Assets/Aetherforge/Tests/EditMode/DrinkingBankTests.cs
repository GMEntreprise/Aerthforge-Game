using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>3.1 B01: choosing where to drink on a bank, with water, a rock, a bridge and a slope.</summary>
    public sealed class DrinkingBankTests
    {
        private const float Water = -0.5f;
        private static readonly Vector2 Outward = Vector2.up;
        private static bool Nothing(Vector3 a, Vector3 b) => false;

        /// <summary>Stream bed at y = 0 and below, the bank rising northwards with the given slope from its edge.</summary>
        private static System.Func<Vector2, float> Bank(float slope, float edge = 1f) => p => Water + (p.y - edge) * slope;

        [Test]
        public void AGentleShelfGivesAStandInReachOfDeepEnoughWater()
        {
            Assert.That(DrinkingBank.Choose(Bank(0.2f), Nothing, Vector2.zero, Outward, Water, out Vector3 stand, out Vector3 water), Is.True);
            Assert.That(stand.y - Water, Is.InRange(DrinkingBank.MinAbove, DrinkingBank.MaxAbove));
            Vector2 flat = new Vector2(stand.x - water.x, stand.z - water.z);
            Assert.That(flat.magnitude, Is.InRange(DrinkingBank.MinReach, DrinkingBank.MaxReach + 0.01f));
            Assert.That(water.y, Is.EqualTo(Water));
        }

        [Test]
        public void ASteepHighBankIsRefused()
        {
            // 0.64 m per metre, like the stream's natural banks: dry ground is never both flat and low.
            Assert.That(DrinkingBank.Choose(Bank(0.64f), Nothing, Vector2.zero, Outward, Water, out _, out _), Is.False);
        }

        [Test]
        public void ARockBetweenHandsAndWaterIsRefused()
        {
            Assert.That(DrinkingBank.Choose(Bank(0.2f), (a, b) => true, Vector2.zero, Outward, Water, out _, out _), Is.False);
        }

        [Test]
        public void ABridgeDeckOverTheWaterIsNoBank()
        {
            // A deck 1 m above the water across the whole search: dry and flat, but far too high.
            Assert.That(DrinkingBank.Choose(p => Water + 1f, Nothing, Vector2.zero, Outward, Water, out _, out _), Is.False);
        }

        [Test]
        public void TheBuiltScenesStreamSpotsAllPassTheRule()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Paths.Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var spots = Object.FindObjectsByType<Interaction.WaterSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int stream = 0;
            foreach (Interaction.WaterSpot spot in spots)
            {
                if (!spot.Id.StartsWith("water.stream")) continue;
                stream++;
                Vector2 flat = new Vector2(spot.Stand.x - spot.Water.x, spot.Stand.z - spot.Water.z);
                Assert.That(flat.magnitude, Is.LessThanOrEqualTo(DrinkingBank.MaxReach + 0.01f), spot.Id + " reach");
                Assert.That(spot.Stand.y - spot.Water.y, Is.LessThanOrEqualTo(DrinkingBank.MaxAbove + 0.01f), spot.Id + " height above the water");
            }
            Assert.That(stream, Is.GreaterThanOrEqualTo(4), "low banks on both sides of the stream");
        }
    }
}
