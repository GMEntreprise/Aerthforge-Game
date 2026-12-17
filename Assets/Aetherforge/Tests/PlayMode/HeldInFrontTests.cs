using System;
using System.Collections;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 17/12 (captures 11.33, 11.58): the stool was carried behind his back with the arms pulled back, the rod held
    /// behind the chest at "Lancer". The contact tests passed (the hands did reach): here the side of the body counts.
    /// </summary>
    public sealed class HeldInFrontTests : BrumevalSession
    {
        private Animator Body => Motor.GetComponentInChildren<Aetherforge.Character.CharacterView>().Body.Animator;
        private Vector3 ChestPoint => (Body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position + Body.GetBoneTransform(HumanBodyBones.RightUpperArm).position) / 2f;

        [UnityTest, Timeout(90000)]
        public IEnumerator AStoolIsCarriedInFrontOfHisChestInBothHands()
        {
            WorldObject stool = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Kind == ObjectKind.Movable && o.transform.position.y > -1f && o.GetComponentInChildren<Seat>() != null)
                .OrderBy(o => (o.transform.position - Motor.transform.position).sqrMagnitude).First();
            Seat seat = stool.GetComponentInChildren<Seat>();
            yield return StandNear(seat.FocusPoint, Vector3.ProjectOnPlane(seat.transform.forward, Vector3.up), 1.1f);
            yield return Seconds(0.3f);
            yield return Tap(Keys.fKey);                                                        // "Déplacer"
            Assert.That(Motor.GetComponent<PlayerCarrier>().Held, Is.SameAs(stool), "Taken");
            float worstAhead = 10f, worstHand = 0f;
            Collider[] shape = stool.GetComponentsInChildren<Collider>();
            for (float t = 0f; t < 2f; t += 1f / 60f)
            {
                yield return null;
                if (t < 0.6f) continue;
                Bounds bounds = stool.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                worstAhead = Mathf.Min(worstAhead, Vector3.Dot(bounds.center - ChestPoint, PostureIdleTests.Chest(Body)));
                foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    Vector3 p = Body.GetBoneTransform(hand).position;
                    worstHand = Mathf.Max(worstHand, shape.Min(c => Vector3.Distance(p, c.ClosestPoint(p))));
                }
            }
            Debug.Log("HELD stool " + stool.Id + ": middle " + worstAhead.ToString("F2") + " m before the chest, hands within " + worstHand.ToString("F2") + " m");
            Assert.That(worstAhead, Is.GreaterThan(0.15f), "The stool is in front of his chest (" + worstAhead.ToString("F2") + " m)");
            Assert.That(worstHand, Is.LessThan(0.12f), "Both hands on it (" + worstHand.ToString("F2") + " m)");
        }

        /// <summary>Where a palm faces: perpendicular to the index and little finger bases (pointing out of the palm).</summary>
        private static Vector3 Palm(Animator body, bool right)
        {
            Vector3 hand = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
            Vector3 index = body.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal).position;
            Vector3 little = body.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal).position;
            Vector3 normal = Vector3.Cross(index - hand, little - hand).normalized;
            return right ? -normal : normal;   // checked at rest: the palms face the thighs (0.95 / 0.99)
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheAppleCrateIsHeldByItsSidesWithTheHeadUp()
        {
            // 17/12 12.38: the crate in front, but the palms open outwards, the fingers past its sides and the head
            // bowed into it (he gazed at the nearest interactable: the crate in his own hands).
            WorldObject crate = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.name.Contains("FarmCrate_Apple") || o.Id.Contains("apples")).OrderBy(o => (o.transform.position - Motor.transform.position).sqrMagnitude).First();
            Vector3 at = crate.transform.position + Vector3.back * 1.0f;
            yield return StandAt(at.x, at.z, 0f);
            yield return Seconds(1f);
            // Sign check at rest: the palms face the thighs, towards the body's mid-plane.
            Vector3 pelvis = Body.GetBoneTransform(HumanBodyBones.Hips).position;
            float restL = Vector3.Dot(Palm(Body, false), Vector3.ProjectOnPlane(pelvis - Body.GetBoneTransform(HumanBodyBones.LeftHand).position, Vector3.up).normalized);
            float restR = Vector3.Dot(Palm(Body, true), Vector3.ProjectOnPlane(pelvis - Body.GetBoneTransform(HumanBodyBones.RightHand).position, Vector3.up).normalized);
            Debug.Log("HELD palms at rest towards the body " + restL.ToString("F2") + " / " + restR.ToString("F2"));
            yield return Tap(Keys.eKey);
            Assert.That(Motor.GetComponent<PlayerCarrier>().Held, Is.SameAs(crate), "Taken: " + crate.name);
            float worstPalm = 1f, worstBow = -90f;
            for (float t = 0f; t < 2.5f; t += 1f / 60f)
            {
                yield return null;
                if (t < 1f) continue;
                Bounds bounds = crate.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                foreach (bool right in new[] { false, true })
                {
                    Vector3 hand = Body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
                    Vector3 inward = Vector3.ProjectOnPlane(bounds.center - hand, Vector3.up).normalized;
                    worstPalm = Mathf.Min(worstPalm, Vector3.Dot(Palm(Body, right), inward));
                }
                Vector3 crown = Body.GetBoneTransform(HumanBodyBones.Head).up;
                worstBow = Mathf.Max(worstBow, Mathf.Atan2(Vector3.Dot(crown, Motor.transform.forward), Vector3.Dot(crown, Vector3.up)) * Mathf.Rad2Deg);
            }
            Debug.Log("HELD crate " + crate.name + ": palms towards it " + worstPalm.ToString("F2") + ", head bowed " + worstBow.ToString("F0") + " deg");
            Assert.That(worstPalm, Is.GreaterThan(0.5f), "Both palms face the crate's sides (" + worstPalm.ToString("F2") + ")");
            Assert.That(worstBow, Is.LessThan(25f), "He looks ahead over the crate, not into it (" + worstBow.ToString("F0") + "°)");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheRodPointsAheadOfHisChestFromReadyToTheCast()
        {
            Game.Inventory.Add(new ItemId(FishingSpot.Rod), 1);
            FishingSpot spot = UnityEngine.Object.FindObjectsByType<FishingSpot>(FindObjectsSortMode.None).Single(s => s.PlaceId == "place.fishing.bridge");
            Vector3 at = spot.transform.position - spot.transform.forward * 0.5f;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(spot.transform.forward).eulerAngles.y);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Transform rod = Motor.transform.Find("FishingGear/FishingRod");
            Renderer[] parts = rod.GetComponentsInChildren<Renderer>();
            float worst = 10f;
            for (float t = 0f; t < 2.5f; t += 1f / 60f)
            {
                if (Math.Abs(t - 1f) < 0.01f) yield return Tap(Keys.eKey);   // cast after a second ready
                yield return null;
                // The rod's far end: the farthest point of its parts from the hand.
                Vector3 hand = Body.GetBoneTransform(HumanBodyBones.RightHand).position;
                Vector3 tip = parts.Select(r => r.bounds).SelectMany(b => new[] { b.min, b.max, new Vector3(b.min.x, b.max.y, b.min.z), new Vector3(b.max.x, b.max.y, b.min.z), new Vector3(b.min.x, b.max.y, b.max.z) })
                    .OrderByDescending(p => (p - hand).sqrMagnitude).First();
                worst = Mathf.Min(worst, Vector3.Dot(tip - ChestPoint, PostureIdleTests.Chest(Body)));
            }
            Debug.Log("HELD rod: tip at least " + worst.ToString("F2") + " m before the chest");
            Assert.That(worst, Is.GreaterThan(0.3f), "The rod points ahead of him, towards the water (" + worst.ToString("F2") + " m)");
        }
    }
}
