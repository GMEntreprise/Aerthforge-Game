using System.Collections;
using Aetherforge.Domain.Movement;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 1.6C on the real scene, with the real controls: from the bank into the deep pool of the stream, float,
    /// dive with the crouch key, come up, and walk out; the crouch key still crouches on land.
    /// </summary>
    public sealed class SwimPlayTests : BrumevalSession
    {
        private static Vector3 Pool()
        {
            WaterBody water = Object.FindAnyObjectByType<WaterBody>();
            Assert.That(water, Is.Not.Null, "The stream is a body of water");
            // The deepest point of the terrain along the stream, west of the town square.
            Vector3 best = Vector3.zero;
            float lowest = float.MaxValue;
            for (float x = -26f; x <= -15f; x += 0.25f)
                for (float z = 24f; z <= 33f; z += 0.25f)
                {
                    var p = new Vector3(x, 0f, z);
                    float h = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
                    if (h < lowest)
                    {
                        lowest = h;
                        best = new Vector3(x, h, z);
                    }
                }
            return best;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FloatDiveRiseAndWalkOut()
        {
            Vector3 pool = Pool();
            WaterBody water = Object.FindAnyObjectByType<WaterBody>();
            Assert.That(water.Level - pool.y, Is.GreaterThan(2.4f), "Deep enough to dive: " + (water.Level - pool.y) + " m");
            Motor.Teleport(new Vector3(pool.x, water.Level - 1.2f, pool.z));
            yield return Seconds(3f);
            Assert.That(Motor.SwimMode, Is.EqualTo(SwimMode.Surface), "Floating");
            float floating = Position.y;
            Assert.That(water.Level - floating, Is.EqualTo(SwimState.FloatDepth).Within(0.2f), "Head out of the water");

            yield return Hold(1.8f, Keys.leftCtrlKey);
            Assert.That(Motor.SwimMode, Is.EqualTo(SwimMode.Under), "Diving while the crouch key is held");
            Assert.That(Position.y, Is.LessThan(floating - 1f));
            Assert.That(Position.y, Is.GreaterThan(pool.y - 0.05f), "Never through the bottom");
            Assert.That(Motor.Posture, Is.Not.EqualTo(Posture.Crouching), "No crouch pose in the water");

            yield return Hold(3f, Keys.spaceKey);
            Assert.That(Motor.SwimMode, Is.EqualTo(SwimMode.Surface), "Back at the surface");
            Assert.That(Motor.Swim.Breath, Is.GreaterThan(0.8f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheShallowFordIsWadedAndCrouchingStillWorksOnLand()
        {
            // At the ford, south of the bridge: knee deep.
            float x = 9f, z = 0f;
            for (float t = 20f; t < 32f; t += 0.2f)
            {
                float h = Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, t)) + Terrain.activeTerrain.transform.position.y;
                if (h < -1f) { z = t; break; }
            }
            Assert.That(z, Is.Not.Zero, "Found the stream bed");
            yield return StandAt(x, z, 0f);
            yield return Seconds(1f);
            Assert.That(Motor.SwimMode, Is.EqualTo(SwimMode.Wading), "Knee deep: wading, feet on the bed");
            Assert.That(Motor.IsGrounded);
            yield return StandAt(0f, -6f, 0f);
            Press(Keys.leftCtrlKey);
            yield return Seconds(0.6f);
            Assert.That(Motor.SwimMode, Is.EqualTo(SwimMode.Land));
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching), "On land the same key crouches");
            Release(Keys.leftCtrlKey);
        }
    }
}
