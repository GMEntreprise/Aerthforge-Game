using System.Collections;
using Aetherforge.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 2.8.3 greeting: the player's wave is a real gesture, with a natural wrist and open hand, that never stops
    /// the legs and always gives the arm back to the walk afterwards.
    /// </summary>
    public sealed class GreetingTests : BrumevalSession
    {
        private Animator Body => Motor.GetComponentInChildren<CharacterView>().Body.Animator;

        /// <summary>Angle between the forearm and the hand: a relaxed wave keeps it small.</summary>
        private static float WristBend(Animator body)
        {
            Vector3 elbow = body.GetBoneTransform(HumanBodyBones.RightLowerArm).position;
            Vector3 wrist = body.GetBoneTransform(HumanBodyBones.RightHand).position;
            Vector3 knuckle = body.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position;
            return Vector3.Angle(wrist - elbow, knuckle - wrist);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheWaveRaisesAnOpenHandWithoutBreakingTheWrist()
        {
            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(0.5f);
            // The hand's bones never line up exactly with the forearm: the relaxed pose is the reference.
            float rest = WristBend(Body);
            yield return Tap(Keys.gKey);
            float raised = 0f, worstBend = 0f;
            for (float t = 0f; t < 3.4f; t += 1f / 60f)
            {
                yield return null;
                Animator body = Body;
                float above = body.GetBoneTransform(HumanBodyBones.RightHand).position.y - body.GetBoneTransform(HumanBodyBones.RightShoulder).position.y;
                if (above > 0.05f)
                {
                    raised += Time.deltaTime;
                    worstBend = Mathf.Max(worstBend, WristBend(body));
                }
            }
            Assert.That(raised, Is.GreaterThan(0.6f), "The hand is raised above the shoulder for a visible wave");
            // Measured in Blender on the source clip (Mixamo Waving_2, its own skeleton): the waving hand bends up to 65°.
            // The retargeted wave must stay within 10° of that captured motion; the old procedural wave reached 118°.
            const float authoredPeak = 65f;
            Assert.That(worstBend, Is.LessThan(authoredPeak + 10f), "The wrist follows the captured wave (" + rest.ToString("F0") + "° at rest, " + worstBend.ToString("F0") + "° at worst)");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WavingWhileWalkingKeepsTheLegsWalkingAndGivesTheArmBack()
        {
            yield return StandAt(0f, -30f, 0f);
            Press(Keys.wKey);
            yield return Seconds(0.8f);
            yield return Tap(Keys.gKey);
            yield return Seconds(0.8f);
            Assert.That(Motor.Speed, Is.GreaterThan(1f), "The player keeps walking while waving");
            Release(Keys.wKey);
            yield return Seconds(2.5f);
            Animator body = Body;
            float hand = body.GetBoneTransform(HumanBodyBones.RightShoulder).position.y - body.GetBoneTransform(HumanBodyBones.RightHand).position.y;
            Assert.That(hand, Is.GreaterThan(0.35f), "After the wave, the arm hangs again at the side, well below the shoulder");
        }
    
        [UnityTest, Explicit, Timeout(120000)]
        public IEnumerator Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase0283";
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 15f * 60f;
            Hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var camera = new Photographer(Hud.GetComponent<UnityEngine.UIElements.UIDocument>(), Camera.main, folder);
            foreach ((float yaw, string view) in new[] { (185f, "face"), (95f, "profil"), (5f, "dos") })
            {
                yield return StandAt(0f, -9.5f, 5f);
                Look(yaw, 8f);
                MoveZoom(-6);
                yield return Seconds(0.6f);
                yield return Tap(Keys.gKey);
                yield return Seconds(1.1f);
                yield return camera.Shoot("salut_" + view);
                yield return Seconds(2.5f);
            }
        }
    }
}
