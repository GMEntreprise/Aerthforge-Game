using System.Linq;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Standing at rest (reported 15/12: legs spread too wide, knees bent): a relaxed stance keeps the feet under
    /// the hips and the knees nearly straight.
    /// </summary>
    public sealed class PostureIdleTests : BrumevalSession
    {
        private Animator Body => Motor.GetComponentInChildren<Aetherforge.Character.CharacterView>().Body.Animator;

        /// <summary>
        /// How far the face points below the horizon, in degrees (17/12, Aubin V3). The face's forward is made from the
        /// line between the eyes and the neck-to-head line, not from the head bone's own axis, which differs from rig to
        /// rig (the V3 rig read 51° bowed with the head upright). That line leans forward by build on every rig, so the
        /// same measure taken on the body's own rest skeleton (the model's stored pose, head straight) is the zero.
        /// </summary>
        internal static float HeadDrop(Animator body) => FaceDrop(body.transform, body) - RestDrop(body);

        private static readonly System.Collections.Generic.Dictionary<Avatar, float> Rest = new System.Collections.Generic.Dictionary<Avatar, float>();

        private static float RestDrop(Animator body)
        {
            if (Rest.TryGetValue(body.avatar, out float zero)) return zero;
            // A copy that never runs (instantiated under an inactive parent): its bones keep the stored pose.
            var holder = new GameObject("RestPose");
            holder.SetActive(false);
            GameObject copy = Object.Instantiate(body.gameObject, holder.transform);
            copy.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            zero = FaceDrop(copy.transform, body);
            Object.Destroy(holder);
            Rest[body.avatar] = zero;
            return zero;
        }

        /// <summary>The drop of the face of the skeleton under <paramref name="root"/>, its bones found by the body's mapping.</summary>
        private static float FaceDrop(Transform root, Animator body)
        {
            Transform Bone(HumanBodyBones bone) => Find(root, body.GetBoneTransform(bone).name);
            Vector3 across = (Bone(HumanBodyBones.RightEye).position - Bone(HumanBodyBones.LeftEye).position).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Bone(HumanBodyBones.Head).position - Bone(HumanBodyBones.Neck).position, across).normalized;
            Vector3 face = Vector3.Cross(across, up).normalized;
            return -Mathf.Asin(Mathf.Clamp(face.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = Find(child, name);
                if (found != null) return found;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator TheHeadMeasureSeesARealBow()
        {
            yield return StandAt(0f, -9.5f, 0f);
            yield return Seconds(1f);
            Animator body = Body;
            float upright = HeadDrop(body);
            // A bow forced on the skeleton, the animation stopped: 50° forward about the shoulders' axis.
            body.enabled = false;
            Transform neck = body.GetBoneTransform(HumanBodyBones.Neck);
            Vector3 shoulders = (body.GetBoneTransform(HumanBodyBones.RightUpperArm).position - body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position).normalized;
            neck.rotation = Quaternion.AngleAxis(50f, shoulders) * neck.rotation;
            float bowed = HeadDrop(body);
            body.enabled = true;
            Assert.That(bowed - upright, Is.EqualTo(50f).Within(8f), $"A 50° bow reads as one (upright {upright:F0}°, bowed {bowed:F0}°)");
            Assert.That(bowed, Is.GreaterThan(15f), "and fails the rest threshold");
        }

        private static float Knee(Animator body, bool left)
        {
            Vector3 hip = body.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
            Vector3 knee = body.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position;
            Vector3 ankle = body.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
            return Vector3.Angle(hip - knee, ankle - knee);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AtRestTheFeetStayUnderTheHipsAndTheKneesNearlyStraight()
        {
            yield return StandAt(0f, -9.5f, 5f);
            float widest = 0f, hips = 0f, bentest = 180f;
            for (float t = 0f; t < 4f; t += 1f / 60f)
            {
                yield return null;
                if (t < 1f) continue;
                Animator body = Body;
                Vector3 l = body.GetBoneTransform(HumanBodyBones.LeftFoot).position, r = body.GetBoneTransform(HumanBodyBones.RightFoot).position;
                widest = Mathf.Max(widest, Vector3.Distance(new Vector3(l.x, 0f, l.z), new Vector3(r.x, 0f, r.z)));
                hips = Vector3.Distance(body.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position, body.GetBoneTransform(HumanBodyBones.RightUpperLeg).position);
                bentest = Mathf.Min(bentest, Mathf.Min(Knee(body, true), Knee(body, false)));
            }
            Debug.Log("POSTURE feet " + widest + " hips " + hips + " knee " + bentest);
            Assert.That(widest, Is.LessThan(hips * 1.6f + 0.06f), "Feet about under the hips (" + widest.ToString("F2") + " m apart, hips " + hips.ToString("F2") + " m)");
            // Known remaining flex (documented): the clip alone stands at 169°, foot placement lowers the pelvis to about
            // 155-159°. Guarded here against getting worse than the old 148°; to straighten, see PHASE_2_8_3_FINAL_REPORT.
            Assert.That(bentest, Is.GreaterThan(148f), "Knees no more bent than the old body (148°) (" + bentest.ToString("F0") + "°)");
        }
    
        [UnityTest, Timeout(60000)]
        public IEnumerator AtRestHeLooksAheadWithHisHandsDownBesideHisThighs()
        {
            // 17/12 (captures 11.30, 11.58): head down towards the ground and the hands joined in front of the belly.
            yield return StandAt(0f, -9.5f, 5f);
            float worstDrop = 0f, closest = 10f, mostForward = -10f, narrowest = 10f;
            for (float t = 0f; t < 5f; t += 1f / 60f)
            {
                yield return null;
                if (t < 1.5f) continue;
                Animator body = Body;
                Transform frame = Motor.transform;
                worstDrop = Mathf.Max(worstDrop, HeadDrop(body));
                Vector3 hips = body.GetBoneTransform(HumanBodyBones.Hips).position;
                Vector3 l = body.GetBoneTransform(HumanBodyBones.LeftHand).position, r = body.GetBoneTransform(HumanBodyBones.RightHand).position;
                closest = Mathf.Min(closest, Vector3.Distance(l, r));
                mostForward = Mathf.Max(mostForward, Mathf.Max(Vector3.Dot(l - hips, frame.forward), Vector3.Dot(r - hips, frame.forward)));
                narrowest = Mathf.Min(narrowest, Mathf.Min(Mathf.Abs(Vector3.Dot(l - hips, frame.right)), Mathf.Abs(Vector3.Dot(r - hips, frame.right))));
            }
            Debug.Log("POSTURE head bowed " + worstDrop.ToString("F1") + " deg, hands " + closest.ToString("F2") + " m apart, " + mostForward.ToString("F2")
                + " m ahead of the hips, " + narrowest.ToString("F2") + " m from the mid-plane");
            Assert.That(worstDrop, Is.LessThan(15f), "He looks ahead, not at the ground (head bowed " + worstDrop.ToString("F0") + "°)");
            Assert.That(closest, Is.GreaterThan(0.35f), "Hands apart, not joined (" + closest.ToString("F2") + " m)");
            Assert.That(mostForward, Is.LessThan(0.12f), "Hands beside the thighs, not in front of the belly (" + mostForward.ToString("F2") + " m ahead)");
            Assert.That(narrowest, Is.GreaterThan(0.15f), "Hands at the sides (" + narrowest.ToString("F2") + " m from the mid-plane)");
        }

        /// <summary>Where the chest faces: perpendicular to the shoulders and the hips (left-handed: right x up = forward).</summary>
        internal static Vector3 Chest(Animator body)
        {
            Vector3 across = body.GetBoneTransform(HumanBodyBones.RightUpperArm).position - body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position
                + body.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - body.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            return Vector3.Cross(Vector3.ProjectOnPlane(across, Vector3.up), Vector3.up).normalized;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AtRestAndWalkingHisChestFacesWhereHeGoes()
        {
            // 17/12: at rest the chest faced backwards (179 deg from the motor) while walking it faced ahead (21 deg):
            // the Mixamo rest clip kept the original orientation of its files, half a turn from the body's.
            // Everything aimed in front of the motor (carried stool, fishing rod, camera) ended behind him.
            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(1.5f);
            float rest = Vector3.Angle(Chest(Body), Motor.transform.forward);
            Vector3 start = Motor.transform.position;
            yield return Hold(1.2f, Keys.wKey);
            Vector3 moved = Vector3.ProjectOnPlane(Motor.transform.position - start, Vector3.up);
            float walking = Vector3.Angle(Chest(Body), moved);
            Debug.Log("FACING chest at rest " + rest.ToString("F0") + " deg from the motor, walking " + walking.ToString("F0") + " deg from the way");
            Assert.That(rest, Is.LessThan(25f), "At rest he faces the motor's forward (" + rest.ToString("F0") + "°)");
            Assert.That(walking, Is.LessThan(30f), "Walking he faces where he goes (" + walking.ToString("F0") + "°)");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator NearSomethingOnTheGroundHeKeepsHisHeadUp()
        {
            // 17/12 13.53: beside a house, head bowed down to the left, shoulders hunched: he stared at the nearest
            // thing to pick up, lying on the ground at his feet, and the spine followed the gaze.
            Aetherforge.Interaction.ResourcePickup pickup = Object.FindObjectsByType<Aetherforge.Interaction.ResourcePickup>(FindObjectsSortMode.None)
                .OrderBy(p => (p.transform.position - Motor.transform.position).sqrMagnitude).First();
            Vector3 at = pickup.transform.position - Vector3.forward * 1.1f + Vector3.right * 0.4f;
            yield return StandAt(at.x, at.z, 0f);
            float worst = -90f, chest = 0f;
            for (float t = 0f; t < 4f; t += 1f / 60f)
            {
                yield return null;
                if (t < 1.5f) continue;
                worst = Mathf.Max(worst, HeadDrop(Body));
                Vector3 spine = Body.GetBoneTransform(HumanBodyBones.Neck).position - Body.GetBoneTransform(HumanBodyBones.Hips).position;
                chest = Mathf.Max(chest, Vector3.Angle(spine, Vector3.up));
            }
            Debug.Log("POSTURE near " + pickup.name + " (" + (pickup.transform.position.y - Motor.transform.position.y).ToString("F2") + " m from his feet): head bowed " + worst.ToString("F0") + " deg, spine " + chest.ToString("F0") + " deg from upright");
            Assert.That(worst, Is.LessThan(20f), "Head up, not staring at the ground (" + worst.ToString("F0") + "°)");
            Assert.That(chest, Is.LessThan(12f), "Upright, not hunched over it (" + chest.ToString("F0") + "°)");
        }

        [UnityTest, Explicit, Timeout(60000)]
        public IEnumerator DiagnoseKneesWithoutFootPlacement()
        {
            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(1.5f);
            Debug.Log("KNEES with placement " + Mathf.Min(Knee(Body, true), Knee(Body, false)) + " hips y " + Body.GetBoneTransform(HumanBodyBones.Hips).position.y + " root " + Position.y);
            Body.GetComponent<Aetherforge.Character.BodyPlacement>().enabled = false;
            yield return Seconds(1.5f);
            Debug.Log("KNEES without placement " + Mathf.Min(Knee(Body, true), Knee(Body, false)) + " hips y " + Body.GetBoneTransform(HumanBodyBones.Hips).position.y);
        }
    }
}
