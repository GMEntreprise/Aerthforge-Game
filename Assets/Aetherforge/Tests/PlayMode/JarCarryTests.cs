using System;
using System.Collections;
using System.Linq;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Carrying a jar (reported 15/12): the jar was wider than the shoulders and the hands did not hold it.
    /// A carried jar is a real jar's size, both hands rest on its sides and the wrists stay natural.
    /// </summary>
    public sealed class JarCarryTests : BrumevalSession
    {
        private PlayerCarrier Carrier => Motor.GetComponent<PlayerCarrier>();
        private Animator Body => Motor.GetComponentInChildren<Aetherforge.Character.CharacterView>().Body.Animator;

        private static float WristBend(Animator body, bool right)
        {
            Vector3 elbow = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm).position;
            Vector3 wrist = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
            Vector3 knuckle = body.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal).position;
            return Vector3.Angle(wrist - elbow, knuckle - wrist);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator AJarIsCarriedInBothHandsAtItsSides()
        {
            WorldObject jar = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Id.StartsWith("object.jar.", StringComparison.Ordinal)).OrderBy(o => (o.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude).First();
            Assert.That(jar.Height, Is.InRange(0.25f, 0.6f), "A jar a person can carry, not a vat");
            Assert.That(jar.Radius, Is.LessThan(0.24f), "Narrower than the shoulders");
            Vector3 at = jar.transform.position + Vector3.back * 1.2f;
            yield return StandAt(at.x, at.z, 0f);
            yield return Seconds(0.5f);
            float restLeft = WristBend(Body, false), restRight = WristBend(Body, true);
            yield return Tap(Keys.eKey);
            Assert.That(Carrier.Held, Is.SameAs(jar));
            Press(Keys.wKey);
            float worstReach = 0f, worstBend = 0f;
            Collider shape = jar.GetComponent<Collider>();
            for (float t = 0f; t < 2f; t += 1f / 60f)
            {
                yield return null;
                if (t < 0.6f) continue; // the hands reach the jar
                foreach (bool right in new[] { false, true })
                {
                    Vector3 hand = Body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
                    worstReach = Mathf.Max(worstReach, Vector3.Distance(hand, shape.ClosestPoint(hand)));
                    worstBend = Mathf.Max(worstBend, WristBend(Body, right) - (right ? restRight : restLeft));
                }
            }
            Release(Keys.wKey);
            Assert.That(worstReach, Is.LessThan(0.08f), "Both hands stay on the jar while walking (" + worstReach.ToString("F3") + " m)");
            Assert.That(worstBend, Is.LessThan(50f), "The wrists are not twisted (" + worstBend.ToString("F0") + "° beyond rest)");
        }
    }
}
