using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// 3.2 §3: a weapon held in the palm. The palm frame is built from the real bones every frame (after the clip):
    /// x across the knuckles towards the index, z along the fingers, y = z × x. A weapon's grip frame (in its own space,
    /// WeaponGripAnalysis) is matched to it: world pose of the weapon = palm pose × inverse(grip). One system drives the
    /// weapon; the fingers are then closed around the handle. Nothing here feeds back into the hand.
    /// </summary>
    public static class WeaponGrip
    {
        public struct Palm
        {
            public Vector3 Origin;
            public Quaternion Rotation;
            /// <summary>Out of the palm, the side the fingers close towards.</summary>
            public Vector3 Normal;
        }

        public static bool TryPalm(Animator animator, bool right, out Palm palm)
        {
            palm = default;
            Transform hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform middle = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
            Transform index = animator.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            Transform little = animator.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            if (hand == null || middle == null || index == null || little == null) return false;
            Vector3 fingers = (middle.position - hand.position).normalized;
            Vector3 across = Vector3.ProjectOnPlane(index.position - little.position, fingers).normalized;
            Vector3 up = Vector3.Cross(fingers, across);
            palm.Rotation = Quaternion.LookRotation(fingers, up);
            // Humanoid convention: the right palm is fingers × across, the left one its opposite.
            palm.Normal = right ? up : -up;
            palm.Origin = Vector3.Lerp(hand.position, middle.position, 0.82f);
            return true;
        }

        internal static bool TryHold(Animator animator, StartingWeapons.Entry entry, Vector3 scale, out Pose pose)
        {
            pose = default;
            if (entry.Hand == WeaponHand.LeftForearm)
            {
                if (!TryForearm(animator, out Palm arm)) return false;
                pose = Place(arm, entry.GripPosition, entry.GripRotation, entry.Radius, scale);
                if (TryPalm(animator, false, out Palm strap)) CloseFingers(animator, false, strap, 0.8f);
                return true;
            }

            bool right = entry.Hand == WeaponHand.Right;
            if (!TryPalm(animator, right, out Palm palm)) return false;
            CloseFingers(animator, right, palm);
            pose = Place(palm, entry.GripPosition, entry.GripRotation, entry.Radius, scale);
            if (entry.Kind == "arc")
            {
                // Stabilise the bow's tall silhouette while following the actual hand. Roll around the palm's
                // normal only, so neither the grip centre nor the bow plane leave the hand.
                Vector3 axis = pose.rotation * (entry.GripRotation * Vector3.right);
                Vector3 upright = Vector3.ProjectOnPlane(Vector3.up, palm.Normal);
                if (upright.sqrMagnitude > 0.02f)
                {
                    if (Vector3.Dot(upright, axis) < 0f) upright = -upright;
                    float roll = Mathf.Clamp(Vector3.SignedAngle(axis, upright, palm.Normal), -45f, 45f);
                    Quaternion rotation = Quaternion.AngleAxis(roll, palm.Normal) * pose.rotation;
                    Vector3 grip = Vector3.Scale(scale, entry.GripPosition);
                    pose = new Pose(pose.position + pose.rotation * grip - rotation * grip, rotation);
                }
            }
            return true;
        }

        /// <summary>Where the weapon's root goes so that its grip frame lies in the palm, the handle resting on the fingers.</summary>
        public static Pose Place(Palm palm, Vector3 gripPosition, Quaternion gripRotation, float radius, Vector3 scale)
        {
            Quaternion rotation = palm.Rotation * Quaternion.Inverse(gripRotation);
            Vector3 handle = palm.Origin + palm.Normal * (radius + 0.012f);
            return new Pose(handle - rotation * Vector3.Scale(scale, gripPosition), rotation);
        }

        /// <summary>
        /// A shield's frame on the left forearm: its face towards where the body faces (the back of the hand faced
        /// sideways at rest and showed the shield's rim, 19:33), its long axis upright.
        /// </summary>
        public static bool TryForearm(Animator animator, out Palm frame)
        {
            frame = default;
            Transform lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (lower == null || hand == null || left == null || right == null) return false;
            Vector3 forward = Vector3.Cross(right.position - left.position, Vector3.up).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, forward).normalized;
            frame.Rotation = Quaternion.LookRotation(Vector3.Cross(up, forward), forward);
            frame.Normal = forward;
            frame.Origin = Vector3.Lerp(lower.position, hand.position, 0.55f);
            return true;
        }

        private static readonly HumanBodyBones[][] RightFingers =
        {
            new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
            new[] { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
            new[] { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
            new[] { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal }
        };
        private static readonly HumanBodyBones[][] LeftFingers =
        {
            new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
            new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            new[] { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
            new[] { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal }
        };
        /// <summary>
        /// Direction of each phalanx round a handle about 3 cm thick, measured from the palm's finger direction towards
        /// the palm (degrees, cumulative): the proximal one leaves the palm, the next two wrap behind the handle.
        /// </summary>
        private static readonly float[] Wrap = { 70f, 158f, 205f };

        /// <summary>
        /// Closes the four fingers round the handle and brings the thumb over them. Each phalanx is set to a target
        /// direction in the palm frame, whatever the clip did, so a clip that already makes a fist is not curled twice.
        /// Call after the clip, before placing the weapon.
        /// </summary>
        public static void CloseFingers(Animator animator, bool right, Palm palm, float amount = 1f)
        {
            Vector3 fingers = palm.Rotation * Vector3.forward;
            Vector3 axis = Vector3.Cross(fingers, palm.Normal).normalized;
            foreach (HumanBodyBones[] chain in right ? RightFingers : LeftFingers)
                for (int i = 0; i < chain.Length; i++)
                {
                    Transform bone = animator.GetBoneTransform(chain[i]);
                    if (bone == null || bone.childCount == 0) continue;
                    Vector3 along = Vector3.ProjectOnPlane(bone.GetChild(0).position - bone.position, axis);
                    if (along.sqrMagnitude < 1e-8f) continue;
                    float current = Vector3.SignedAngle(fingers, along, axis);
                    float delta = Mathf.DeltaAngle(current, Wrap[i]) * amount;
                    bone.rotation = Quaternion.AngleAxis(delta, axis) * bone.rotation;
                }
            Transform thumb = animator.GetBoneTransform(right ? HumanBodyBones.RightThumbIntermediate : HumanBodyBones.LeftThumbIntermediate);
            if (thumb != null && thumb.childCount > 0)
            {
                Vector3 along = (thumb.GetChild(0).position - thumb.position).normalized;
                Vector3 across = palm.Rotation * Vector3.right;
                Vector3 wrapped = (-across * 0.68f + palm.Normal * 0.60f + fingers * 0.42f).normalized;
                thumb.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(along, wrapped), amount) * thumb.rotation;
            }
        }
    }
}
