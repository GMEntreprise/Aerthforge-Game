using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    public sealed class PlayerTests : BrumevalSession
    {
        [UnityTest]
        public IEnumerator SpawnsAboveTheTerrainAndSettles()
        {
            float ground = Terrain.activeTerrain.SampleHeight(Position) + Terrain.activeTerrain.transform.position.y;
            Assert.That(Position.y, Is.EqualTo(ground).Within(0.12f));
            Assert.That(Motor.IsGrounded);
            yield break;
        }

        [UnityTest]
        public IEnumerator StaysPerfectlyStillWithoutInput()
        {
            yield return Seconds(0.5f);
            Vector3 start = Position;
            yield return Seconds(2f);
            Assert.That(Vector3.Distance(start, Position), Is.LessThan(0.005f));
        }

        [UnityTest]
        public IEnumerator RunsTowardsTheCameraHeadingThenStops()
        {
            Vector3 start = Position;
            Press(Keys.wKey);
            yield return Seconds(1.5f);
            Assert.That(Motor.Speed, Is.EqualTo(4.5f).Within(0.1f));
            Release(Keys.wKey);
            Assert.That(Position.z - start.z, Is.GreaterThan(4.5f));
            Assert.That(Mathf.Abs(Position.x - start.x), Is.LessThan(0.5f));
            yield return Seconds(0.4f);
            Assert.That(Motor.Speed, Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator SprintsFasterAndWalksWithAPartialStick()
        {
            Press(Keys.wKey);
            yield return null;
            Press(Keys.leftShiftKey);
            yield return Seconds(1f);
            Assert.That(Motor.Speed, Is.EqualTo(6.5f).Within(0.1f));
            Release(Keys.wKey);
            yield return null;
            Release(Keys.leftShiftKey);
            yield return Seconds(0.5f);
            Set(Pad.leftStick, new Vector2(0f, 0.45f));
            yield return Seconds(0.6f);
            Assert.That(Motor.Speed, Is.InRange(0.5f, 3f));
        }

        [UnityTest]
        public IEnumerator JumpsAboutOneMetreAndLands()
        {
            yield return StandAt(0f, -6f, 0f);
            float ground = Position.y, peak = ground;
            yield return Tap(Keys.spaceKey);
            for (int i = 0; i < 80; i++)
            {
                peak = Mathf.Max(peak, Position.y);
                yield return null;
            }
            Assert.That(peak - ground, Is.EqualTo(1.15f).Within(0.12f));
            Assert.That(Motor.IsGrounded);
            Assert.That(Position.y, Is.EqualTo(ground).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator ClimbsTheStoneStepsToTheViewpoint()
        {
            yield return StandAt(-28f, -10.6f, 231.8f);
            float start = Position.y;
            yield return Hold(3.2f, Keys.wKey);
            Assert.That(Position.y - start, Is.GreaterThan(3.5f), "Reached " + Position);
        }

        [UnityTest]
        public IEnumerator CrossesTheBridgeOnItsDeck()
        {
            yield return StandAt(4f, 18f, 0f);
            float highest = -10f;
            Press(Keys.wKey);
            for (int i = 0; i < 220; i++)
            {
                if (Mathf.Abs(Position.z - 26f) < 0.5f) highest = Mathf.Max(highest, Position.y);
                yield return null;
            }
            Release(Keys.wKey);
            Assert.That(Position.z, Is.GreaterThan(31f), "Stopped at " + Position);
            Assert.That(highest, Is.GreaterThan(0.4f));
        }

        [UnityTest]
        public IEnumerator CannotClimbASteepSlope()
        {
            yield return StandAt(0f, -6f, 180f);
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.transform.localScale = new Vector3(6f, 1f, 10f);
            ramp.transform.SetPositionAndRotation(Position + new Vector3(0f, 0f, -5f), Quaternion.Euler(60f, 0f, 0f));
            float start = Position.y;
            yield return Hold(2f, Keys.wKey);
            Assert.That(Position.y - start, Is.LessThan(0.6f));
        }

        [UnityTest]
        public IEnumerator CannotWalkThroughAHouse()
        {
            yield return StandAt(10f, 1.5f, 90f);
            yield return Hold(2.5f, Keys.wKey);
            Assert.That(Position.x, Is.LessThan(13.8f));
        }

        [UnityTest]
        public IEnumerator CannotLeaveThePlayableValley()
        {
            yield return StandAt(-1.8f, -57f, 180f);
            yield return Hold(4f, Keys.wKey, Keys.leftShiftKey);
            Assert.That(new Vector2(Position.x, Position.z).magnitude, Is.LessThan(67f));
        }

        [UnityTest]
        public IEnumerator CameraFollowsAndKeepsItsDistanceInTheOpen()
        {
            yield return Hold(2f, Keys.wKey);
            yield return Seconds(1f);
            float distance = Vector3.Distance(View.transform.position, Position + Vector3.up * 1.55f);
            Assert.That(distance, Is.EqualTo(4.5f).Within(0.4f));
        }

        [UnityTest]
        public IEnumerator CameraStaysInFrontOfAWall()
        {
            // Back against the workshop façade, looking away from it.
            yield return StandAt(11.6f, 1.2f, 270f);
            yield return Seconds(1f);
            Vector3 head = Position + Vector3.up * 1.55f;
            Assert.That(Physics.Linecast(head, View.transform.position, 1, QueryTriggerInteraction.Ignore), Is.False);
            Assert.That(Vector3.Distance(head, View.transform.position), Is.LessThan(4f));
        }
    }
}
