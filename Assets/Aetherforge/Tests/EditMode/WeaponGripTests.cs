using System.Linq;
using Aetherforge.Character;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 3.2 §3, captures of 19:04-19:11: the longsword floated beside open fingers and the axe was held by its iron.
    /// The grip is measured on each weapon's real mesh; these check it lands on the handle, the right way round.
    /// </summary>
    public sealed class WeaponGripTests
    {
        private static StartingWeapons.Entry Weapon(string id) =>
            AssetDatabase.LoadAssetAtPath<StartingWeapons>(CharacterModels.WeaponsAsset).Find(id);

        private static Vector3[] Points(GameObject prefab) => prefab.GetComponentsInChildren<MeshFilter>()
            .SelectMany(f => f.sharedMesh.vertices.Select(v => (prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix).MultiplyPoint3x4(v))).ToArray();

        /// <summary>Signed distance from the grip, along the handle → head axis, of the weapon's two ends.</summary>
        private static (float back, float front) Ends(StartingWeapons.Entry w)
        {
            Vector3 axis = w.GripRotation * Vector3.right;
            float[] along = Points(w.Prefab).Select(p => Vector3.Dot(p - w.GripPosition, axis)).ToArray();
            return (along.Min(), along.Max());
        }

        [Test]
        public void TheAxeIsHeldNearTheEndOfItsHaftWithTheHeadAhead()
        {
            StartingWeapons.Entry axe = Weapon("axe");
            (float back, float front) = Ends(axe);
            Assert.That(-back, Is.LessThan(0.2f), "the hand is near the butt of the haft");
            Assert.That(front, Is.GreaterThan(0.45f), "the head is far ahead of the hand");
        }

        [Test]
        public void SwordsAreHeldBetweenGuardAndPommelBladeAhead()
        {
            foreach (string id in new[] { "longsword", "short_sword", "dagger" })
            {
                StartingWeapons.Entry sword = Weapon(id);
                (float back, float front) = Ends(sword);
                Assert.That(-back, Is.InRange(0.03f, 0.2f), id + ": pommel a hand's width behind");
                Assert.That(front, Is.GreaterThan(-back * 1.5f), id + ": the blade is ahead");
            }
        }

        [Test]
        public void TheSpearsAxisFollowsItsDiagonalShaft()
        {
            StartingWeapons.Entry spear = Weapon("spear");
            (float back, float front) = Ends(spear);
            Assert.That(front - back, Is.GreaterThan(2.1f), "measured along the shaft, the 2 m+ spear is not foreshortened by a box axis");
            Assert.That(-back, Is.InRange(0.6f, 1.1f), "held a little behind its middle");
        }

        [Test]
        public void BowsGoToTheLeftHandAndShieldsToTheForearm()
        {
            Assert.That(Weapon("longbow").Hand, Is.EqualTo(WeaponHand.Left));
            Assert.That(Weapon("recurve_bow").Hand, Is.EqualTo(WeaponHand.Left));
            Assert.That(Weapon("round_shield").Hand, Is.EqualTo(WeaponHand.LeftForearm));
            Assert.That(Weapon("longsword").Hand, Is.EqualTo(WeaponHand.Right));
        }

        [Test]
        public void ThePalmFrameMapsTheGripFrameExactly()
        {
            var palm = new WeaponGrip.Palm { Origin = new Vector3(1f, 1.2f, 0.3f), Rotation = Quaternion.Euler(10f, 70f, -20f), Normal = Quaternion.Euler(10f, 70f, -20f) * Vector3.down };
            var grip = new Vector3(0.02f, -0.3f, 0.01f);
            Quaternion gripRotation = Quaternion.Euler(0f, 0f, 90f);
            Pose pose = WeaponGrip.Place(palm, grip, gripRotation, 0.015f, Vector3.one);
            Vector3 handle = pose.position + pose.rotation * grip;
            Assert.That(Vector3.Distance(handle, palm.Origin + palm.Normal * 0.027f), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(pose.rotation * gripRotation, palm.Rotation), Is.LessThan(0.5f));
        }
    }
}
