using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 2.8.3: Bethel is entered through its gates only. Sprinting and jumping at the wall from outside leaves the
    /// player outside; the north gate on the road to the arch lets the player through. Positions follow CityWalls.
    /// </summary>
    public sealed class CityWallTests : BrumevalSession
    {
        private IEnumerator RunAt(float x, float z, float yaw, float seconds)
        {
            yield return StandAt(x, z, yaw);
            Press(Keys.wKey);
            Press(Keys.leftShiftKey);
            for (float t = 0f; t < seconds; t += 0.5f)
            {
                yield return Tap(Keys.spaceKey);
                yield return Seconds(0.45f);
            }
            Release(Keys.leftShiftKey);
            Release(Keys.wKey);
            yield return Seconds(0.3f);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator SprintingAndJumpingAtTheEastWallLeavesThePlayerOutside()
        {
            // The east wall runs from (34, 6) to (34, 22): run west at it from the fields.
            yield return RunAt(42f, 14f, 270f, 4f);
            Assert.That(Position.x, Is.GreaterThan(34.5f), "Still outside the east wall");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator SprintingAndJumpingAtTheSouthWestWallLeavesThePlayerOutside()
        {
            // Between the south-west corner (-28, -25) and (-15, -23): run north at it, east of the Watchers' Gate road.
            yield return RunAt(-21f, -32f, 0f, 4f);
            Assert.That(Position.z, Is.LessThan(-24.5f), "Still outside the south-west wall");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator WadingDownTheRiverStopsAtTheIronGrate()
        {
            // Reported 15/12: the river ran into a solid wall. It now flows through a grated arch at about x = 34.
            yield return RunAt(26f, 28.5f, 70f, 5f);
            Assert.That(Position.x, Is.LessThan(33.6f), "The grate keeps the player inside, in the water as on the bank");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheNorthGateLetsThePlayerIntoTown()
        {
            // From the road to the arch, south through the north gate, towards the bridge.
            yield return StandAt(5.5f, 39f, 200f);
            Press(Keys.wKey);
            yield return Seconds(4f);
            Release(Keys.wKey);
            Assert.That(Position.z, Is.LessThan(33f), "Through the north gate, inside the walls");
        }
    
        [UnityTest, Explicit, Timeout(180000)]
        public IEnumerator Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase0283";
            Context.State.Clock.Paused = true;
            Context.State.Weather.Paused = true;
            Hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var camera = new Photographer(Hud.GetComponent<UnityEngine.UIElements.UIDocument>(), Camera.main, folder);
            Context.State.Clock.MinuteOfDay = 16f * 60f;
            foreach ((float x, float z, float yaw, float pitch, string name) in new[]
            {
                (-1.5f, -38f, 0f, 10f, "remparts_01_entree"), (44f, 4f, 285f, 12f, "remparts_02_mur_est"), (-46f, 2f, 85f, 12f, "remparts_03_mur_ouest"),
                (6f, 44f, 195f, 10f, "remparts_04_porte_nord"), (-40f, -20f, 55f, 16f, "remparts_05_vue_heights")
            })
            {
                yield return StandAt(x, z, yaw);
                Look(yaw, pitch);
                MoveZoom(-8);
                yield return Seconds(1.2f);
                yield return camera.Shoot(name);
            }
            Context.State.Clock.MinuteOfDay = 22.5f * 60f;
            yield return StandAt(-1.5f, -38f, 0f);
            Look(0f, 10f);
            MoveZoom(-8);
            yield return Seconds(1.2f);
            yield return camera.Shoot("remparts_06_entree_nuit");
        }
    }
}
