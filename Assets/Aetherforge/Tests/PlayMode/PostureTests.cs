using System.Collections;
using System.Collections.Generic;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Movement;
using Aetherforge.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    public sealed class PostureTests : BrumevalSession
    {
        private CharacterController Capsule => Motor.GetComponent<CharacterController>();
        private GameObject _runway;
        private Animator Body => Motor.GetComponentInChildren<CharacterView>().Body.Animator;

        [UnityTest]
        public IEnumerator HoldingCrouchLowersTheBodyAndTheCameraThenReleasesThem()
        {
            yield return StandAt(0f, -6f, 0f);
            float height = Capsule.height, feet = Position.y, eye = View.transform.position.y;
            Press(Keys.leftCtrlKey);
            yield return Seconds(0.6f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            Assert.That(Capsule.height, Is.LessThan(height - 0.4f));
            Assert.That(Position.y, Is.EqualTo(feet).Within(0.03f), "The feet stay where they are");
            Assert.That(Capsule.center.y, Is.EqualTo(Capsule.height * 0.5f).Within(0.06f));
            Assert.That(View.transform.position.y, Is.LessThan(eye - 0.25f));
            Assert.That(Body.GetFloat("Crouch"), Is.GreaterThan(0.95f));
            Assert.That(Motor.GetComponentInChildren<CharacterView>().transform.localScale.y, Is.EqualTo(1f).Within(0.06f), "Never squashed");
            Release(Keys.leftCtrlKey);
            yield return Seconds(0.6f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Standing));
            Assert.That(Capsule.height, Is.EqualTo(height).Within(0.01f));
            Assert.That(View.transform.position.y, Is.EqualTo(eye).Within(0.08f));
        }

        [UnityTest]
        public IEnumerator CrouchedMovementIsSlowAndNeverSprints()
        {
            yield return StandAt(0f, -6f, 0f);
            Press(Keys.leftCtrlKey);
            yield return null;
            Press(Keys.wKey);
            yield return null;
            Press(Keys.leftShiftKey);
            yield return Seconds(0.8f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            Assert.That(Motor.Speed, Is.EqualTo(Motor.Settings.CrouchSpeed).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator ToggleModeKeepsThePostureUntilPressedAgain()
        {
            Context.Settings.Set(SettingId.CrouchToggle, 1f);
            yield return StandAt(0f, -6f, 0f);
            yield return Tap(Keys.leftCtrlKey);
            yield return Seconds(0.5f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            yield return Tap(Keys.leftCtrlKey);
            yield return Seconds(0.5f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Standing));
        }

        [UnityTest]
        public IEnumerator CannotStandUnderALowCeilingAndCanAfterLeavingIt()
        {
            yield return StandAt(0f, -6f, 0f);
            Press(Keys.leftCtrlKey);
            yield return Seconds(0.5f);
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.transform.localScale = new Vector3(3f, 0.2f, 3f);
            ceiling.transform.position = Position + Vector3.up * 1.45f;
            yield return null;
            Release(Keys.leftCtrlKey);
            yield return Seconds(0.5f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            Assert.That(Motor.CannotStand);
            yield return Tap(Keys.spaceKey);
            yield return Seconds(0.3f);
            Assert.That(Capsule.bounds.max.y, Is.LessThan(ceiling.GetComponent<Collider>().bounds.min.y + 0.02f), "Never through the obstacle");

            yield return Hold(2.2f, Keys.wKey);
            yield return Seconds(0.5f);
            Assert.That(Position.z, Is.GreaterThan(-4.3f), "Still able to crawl out");
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Standing));
        }

        [UnityTest]
        public IEnumerator InventoryOpenedWhileCrouchedGivesThePostureBack()
        {
            Context.Settings.Set(SettingId.CrouchToggle, 1f);
            yield return StandAt(0f, -6f, 0f);
            yield return Tap(Keys.leftCtrlKey);
            yield return Seconds(0.4f);
            yield return Tap(Keys.iKey);
            yield return Seconds(0.4f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Inventory));
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            yield return Tap(Keys.iKey);
            yield return Seconds(0.3f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Crouching));
            yield return Tap(Keys.leftCtrlKey);
            yield return Seconds(0.5f);
            Assert.That(Motor.Posture, Is.EqualTo(Posture.Standing));
        }

        [UnityTest]
        public IEnumerator PlantedFeetDoNotSlide()
        {
            yield return StandOnRunway();
            Press(Keys.wKey);
            yield return Seconds(0.8f);
            var slides = new List<float>();
            yield return MeasureSlide(1.2f, slides);
            Report("run", slides);
            Release(Keys.wKey);
            yield return StandOnRunway();
            Set(Pad.leftStick, new Vector2(0f, 0.45f));
            yield return Seconds(0.8f);
            slides.Clear();
            yield return MeasureSlide(2f, slides);
            Set(Pad.leftStick, Vector2.zero);
            Report("walk", slides);
            yield return StandOnRunway();
            Press(Keys.leftCtrlKey);
            yield return null;
            Press(Keys.wKey);
            yield return Seconds(0.8f);
            slides.Clear();
            yield return MeasureSlide(2f, slides);
            Report("crouch", slides);
        }

        [UnityTest]
        public IEnumerator IdentityRunProfilesKeepTheirFeetCalibratedOnFlatGround()
        {
            foreach (string model in new[] { "aubin", "assassin", "black_blacksmith" })
            {
                yield return StandOnRunway();
                var view = Motor.GetComponentInChildren<CharacterView>();
                view.Apply(CharacterLook.Of(Context.Look.With(Looks.Model, model), Context.State.Equipment));
                yield return Seconds(0.35f);
                float leftAtRest = Body.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - Position.y;
                float rightAtRest = Body.GetBoneTransform(HumanBodyBones.RightFoot).position.y - Position.y;
                float contactHeight = Mathf.Max(0.16f, Mathf.Min(leftAtRest, rightAtRest) + 0.045f);
                TestContext.WriteLine($"{model} resting ankles {leftAtRest:F3} and {rightAtRest:F3} m");
                Press(Keys.wKey);
                yield return Seconds(0.8f);
                var slides = new List<float>();
                yield return MeasureSlide(5.2f, slides, contactHeight);
                Assert.That(slides.Count, Is.GreaterThan(5), model);
                Report(model, slides);
                Release(Keys.wKey);
            }
        }

        /// <summary>A long flat floor away from everything, so that only the gait is measured.</summary>
        private IEnumerator StandOnRunway()
        {
            if (_runway == null)
            {
                _runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _runway.transform.localScale = new Vector3(20f, 1f, 80f);
                _runway.transform.position = new Vector3(0f, 79.5f, 0f);
                Physics.SyncTransforms();
            }
            Motor.Teleport(new Vector3(0f, 80.1f, -30f));
            Motor.transform.rotation = Quaternion.identity;
            Look(0f);
            yield return Seconds(0.8f);
            Assert.That(Motor.IsGrounded);
        }

        private void Report(string gait, List<float> slides)
        {
            slides.Sort();
            float median = slides[slides.Count / 2];
            TestContext.WriteLine("SLIDE " + gait + " at " + Motor.Speed.ToString("F2") + " m/s: median " + median.ToString("F2") + " m/s over " + slides.Count + " contacts");
            Assert.That(median, Is.LessThan(0.3f * Motor.Speed), gait + ": a planted foot must move much slower than the body");
        }

        /// <summary>Horizontal speed of the lowest foot while it is on the ground.</summary>
        private IEnumerator MeasureSlide(float duration, List<float> slides, float contactHeight = 0.16f)
        {
            Transform[] feet = { Body.GetBoneTransform(HumanBodyBones.LeftFoot), Body.GetBoneTransform(HumanBodyBones.RightFoot) };
            Vector3[] last = { feet[0].position, feet[1].position };
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                yield return null;
                int low = feet[0].position.y < feet[1].position.y ? 0 : 1;
                Vector3 moved = feet[low].position - last[low];
                if (feet[low].position.y - Position.y < contactHeight) slides.Add(new Vector2(moved.x, moved.z).magnitude / Time.deltaTime);
                last[0] = feet[0].position;
                last[1] = feet[1].position;
            }
        }

        [UnityTest]
        public IEnumerator FeetRestOnASlopeWithoutFloatingOrSinking()
        {
            yield return StandAt(0f, -6f, 0f);
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.transform.localScale = new Vector3(8f, 1f, 8f);
            ramp.transform.SetPositionAndRotation(Position + new Vector3(0f, 0.2f, 4f), Quaternion.Euler(-18f, 0f, 0f));
            Physics.SyncTransforms();
            yield return Hold(1.1f, Keys.wKey);
            Motor.FaceTowards(Position + Vector3.right * 3f);
            yield return Seconds(1.5f);
            Assert.That(Position.y, Is.GreaterThan(0.6f), "Standing on the ramp");
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Vector3 foot = Body.GetBoneTransform(bone).position;
                Assert.That(Physics.Raycast(foot + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f, 1));
                Assert.That(Vector3.Dot(foot - hit.point, hit.normal), Is.InRange(0.02f, 0.17f), bone + " against the slope");
            }
        }

        [UnityTest]
        public IEnumerator FootstepsFollowTheFeetAndNameTheGround()
        {
            var steps = Motor.GetComponent<FootstepAudio>();
            yield return StandOnRunway();
            int before = steps.Steps;
            yield return Seconds(1f);
            Assert.That(steps.Steps, Is.EqualTo(before), "Silent while standing");
            foreach (bool sprint in new[] { false, true })
            {
                yield return StandOnRunway();
                Press(Keys.wKey);
                if (sprint)
                {
                    yield return null;
                    Press(Keys.leftShiftKey);
                }
                yield return Seconds(1f);
                before = steps.Steps;
                int strides = 0;
                bool left = LeftFootAhead();
                for (float t = 0f; t < 4f; t += Time.deltaTime)
                {
                    yield return null;
                    if (LeftFootAhead() == left) continue;
                    left = !left;
                    strides++;
                }
                Release(Keys.wKey);
                if (sprint) Release(Keys.leftShiftKey);
                TestContext.WriteLine("STEPS " + (steps.Steps - before) + " heard for " + strides + " strides, sprint " + sprint);
                Assert.That(steps.Steps - before, Is.EqualTo(strides).Within(1), "One sound for each step");
            }
            Assert.That(steps.LastSurface, Is.EqualTo(GroundSurface.Stone));
        }

        private bool LeftFootAhead() => Vector3.Dot(Body.GetBoneTransform(HumanBodyBones.LeftFoot).position - Body.GetBoneTransform(HumanBodyBones.RightFoot).position, Motor.transform.forward) > 0f;
    }
}
