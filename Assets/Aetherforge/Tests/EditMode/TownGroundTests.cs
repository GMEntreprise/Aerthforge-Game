using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>3.1A, capture of 17:44: meadow grass grew up to the doors inside Béthel's walls.</summary>
    public sealed class TownGroundTests
    {
        private static float GrassShare(System.Func<Vector2, bool> where)
        {
            var weights = new float[5];
            var samples = Enumerable.Range(0, 120 * 120)
                .Select(i => new Vector2(-60f + (i % 120), -60f + i / 120))
                .Where(where).ToList();
            Assert.That(samples.Count, Is.GreaterThan(200));
            return samples.Average(p => { ValleyLayout.Ground(p, 0f, weights); return weights[0]; });
        }

        [Test]
        public void InsideTheWallsTheGroundIsMostlyTroddenEarthAndCobbles()
        {
            float town = GrassShare(p => CityWalls.Contains(p) && CityWalls.DistanceToWallLine(p) > 6f);
            Assert.That(town, Is.LessThan(0.3f));
        }

        [Test]
        public void TheMeadowsOutsideKeepTheirGrass()
        {
            float meadow = GrassShare(p => !CityWalls.Contains(p) && CityWalls.DistanceToWallLine(p) > 8f && p.magnitude < 58f);
            Assert.That(meadow, Is.GreaterThan(0.45f));
        }
    }
}
