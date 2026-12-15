using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 2.8.3 fortress of Bethel: the enclosure is one closed perimeter, entered only through its gates, that
    /// keeps every house, the bridge and the fishing banks inside and the arrival road and the heights outside.
    /// </summary>
    public sealed class UnityCityWallTests
    {
        [Test]
        public void ThePerimeterIsClosedAndMadeOfRealSegments()
        {
            Vector2[] corners = CityWalls.Perimeter;
            Assert.That(corners.Length, Is.GreaterThanOrEqualTo(8));
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
                Assert.That(Vector2.Distance(a, b), Is.GreaterThan(4f), "Segment " + i + " is a real length of wall");
            }
            Assert.That(CityWalls.Area(), Is.GreaterThan(3000f), "Clockwise or not, it encloses the town");
        }

        [Test]
        public void EveryOpeningIsARegisteredGateOnTheWall()
        {
            Assert.That(CityWalls.Gates.Select(g => g.Id), Is.EquivalentTo(new[] { "gate.south", "gate.north", "gate.west" }));
            foreach (CityWalls.Gate gate in CityWalls.Gates)
                Assert.That(CityWalls.DistanceToWallLine(gate.Center), Is.LessThan(0.05f), gate.Id + " sits on the wall line");
        }

        [Test]
        public void HousesStandClearOfTheWall()
        {
            foreach (HouseSpec house in WorldBuilder.Houses)
            {
                Assert.That(CityWalls.Contains(house.Position), house.Name + " is inside Bethel");
                float clearance = CityWalls.DistanceToWallLine(house.Position) - Mathf.Max(house.Width, house.Depth) * 0.71f;
                Assert.That(clearance, Is.GreaterThan(1.5f), house.Name + " does not touch the wall");
            }
        }

        [Test]
        public void TheRoadsCrossTheWallOnlyThroughGates()
        {
            int crossings = 0;
            foreach (Vector2[] path in ValleyLayout.Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                    foreach (Vector2 crossing in CityWalls.Crossings(path[i], path[i + 1]))
                    {
                        crossings++;
                        Assert.That(CityWalls.GateAt(crossing), Is.Not.Null, "The road at " + crossing + " passes through a gate");
                    }
            Assert.That(crossings, Is.EqualTo(3), "The arrival road, the road to the arch and the path to the heights");
        }

        [Test]
        public void TheTownKeepsItsPlacesAndLeavesTheCountrysideOutside()
        {
            foreach (Vector2 inside in new[] { Vector2.zero, ValleyLayout.Bridge, new Vector2(11f, 23.5f), new Vector2(-11f, 24f), new Vector2(-30f, 26f) })
                Assert.That(CityWalls.Contains(inside), inside + " is inside the walls");
            foreach (Vector2 outside in new[] { ValleyLayout.Spawn, ValleyLayout.Viewpoint, ValleyLayout.Arch, ValleyLayout.LumelinHome })
                Assert.That(CityWalls.Contains(outside), Is.False, outside + " is outside the walls");
        }
    
        [Test]
        public void WhereverTheRiverMeetsTheWallItFlowsThroughAGratedArch()
        {
            Assert.That(CityWalls.WaterGates.Length, Is.EqualTo(2), "East and west, where the Jabbok enters and leaves the town");
            foreach (CityWalls.Gate arch in CityWalls.WaterGates)
            {
                Assert.That(CityWalls.DistanceToWallLine(arch.Center), Is.LessThan(0.05f), arch.Id + " sits on the wall line");
                Assert.That(ValleyLayout.StreamDistance(arch.Center), Is.LessThan(0.5f), arch.Id + " sits on the river");
                Assert.That(arch.HalfWidth, Is.GreaterThan(ValleyLayout.StreamHalfWidth + 1.3f), arch.Id + " spans the whole water");
                Assert.That(CityWalls.GateAt(arch.Center), Is.Null, "A grated arch is not a way in for walkers");
            }
            foreach ((Vector2 from, Vector2 to) in CityWalls.Stretches())
                for (float t = 0f; t <= 1f; t += 0.02f)
                    Assert.That(ValleyLayout.StreamDistance(Vector2.Lerp(from, to, t)), Is.GreaterThan(ValleyLayout.StreamHalfWidth),
                        "No stretch of solid wall stands in the water");
        }
    
        [Test]
        public void EveryHalfMetreOfWallStopsSomethingCrossingItAtFootKneeAndHeadHeight()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Paths.Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Physics.SyncTransforms();
            Terrain terrain = Terrain.activeTerrain;
            Transform walls = GameObject.Find("World/Village/Remparts").transform;
            var gaps = new System.Collections.Generic.List<string>();
            int checks = 0;
            foreach ((Vector2 from, Vector2 to) in CityWalls.Stretches())
            {
                Vector2 along = (to - from).normalized, normal = new Vector2(-along.y, along.x);
                float length = Vector2.Distance(from, to);
                for (float d = 0.25f; d < length - 0.25f; d += 0.5f)
                {
                    Vector2 p = from + along * d;
                    float ground = terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
                    foreach (float height in new[] { 0.3f, 1f, 1.7f })
                    {
                        checks++;
                        Vector3 start = new Vector3(p.x - normal.x * 3f, ground + height, p.y - normal.y * 3f);
                        Vector3 direction = new Vector3(normal.x, 0f, normal.y);
                        bool stopped = false;
                        foreach (RaycastHit hit in Physics.RaycastAll(start, direction, 6f, ~0, QueryTriggerInteraction.Ignore))
                            if (hit.collider.transform.IsChildOf(walls)) stopped = true;
                        if (!stopped) gaps.Add(p + " at " + height + " m");
                    }
                }
            }
            Assert.That(checks, Is.GreaterThan(1000));
            Assert.That(gaps, Is.Empty, gaps.Count + " gaps of " + checks + " checks: " + string.Join("; ", gaps.Take(10)));
        }
    }
}
