using System.Collections;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.7D on the real scene, with the real controls: Silex at the stable, petted, ridden and left.</summary>
    public sealed class StableTests : BrumevalSession
    {
        private Horse Silex => Object.FindAnyObjectByType<Horse>();

        private IEnumerator BesideSilex()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            Object.FindAnyObjectByType<World.VillageLife>().enabled = false;
            Transform horse = Silex.transform;
            // In the yard, in front of the box, facing the horse's flank.
            Vector3 side = horse.position + horse.forward * 0.2f + horse.right * 1.15f;
            yield return StandAt(side.x, side.z, Quaternion.LookRotation(-horse.right).eulerAngles.y);
        }

        [UnityTest, TestCase(12f, ExpectedResult = null), TestCase(23f, ExpectedResult = null)]
        public IEnumerator SilexIsInHisBoxDayAndNightAndReadyToRide(float hour)
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = hour * 60f;
            yield return Seconds(0.5f);
            Assert.That(Object.FindObjectsByType<Horse>(FindObjectsInactive.Exclude), Has.Length.EqualTo(1), "One Silex");
            Assert.That(Context.State.Life.Stable.Count, Is.EqualTo(1));
            Transform box = GameObject.Find("World/Village/Stable/BoxSilex").transform;
            Assert.That(Vector3.Distance(Silex.transform.position, box.position), Is.LessThan(0.5f), "In his box");
            Assert.That(Silex.State.Rider, Is.Null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PetMountRideAndGetOff()
        {
            yield return BesideSilex();
            Assert.That(Interactor.Target, Is.SameAs(Silex), "Silex is offered, target " + Interactor.Target);
            float trust = Silex.State.Bond.Trust;
            yield return Tap(Keys.fKey);
            Assert.That(Silex.State.Bond.Trust, Is.GreaterThan(trust), "A stroke of the neck");

            yield return Tap(Keys.eKey);
            yield return Seconds(0.5f);
            Assert.That(Silex.IsRidden, "In the saddle; refusal: " + Silex.LastRefusal);
            Assert.That(Motor.transform.IsChildOf(Silex.transform), "Carried by the horse, one mover");
            Vector3 start = Silex.transform.position;
            Look(Silex.transform.eulerAngles.y);
            yield return Hold(3f, Keys.wKey);
            Assert.That(Vector3.Distance(Silex.transform.position, start), Is.GreaterThan(2f), "The horse walks out of the box with the player's keys");
            Assert.That(Silex.transform.position.y, Is.GreaterThan(start.y - 0.5f), "On the ground, not through it");

            yield return Seconds(1f);
            yield return Tap(Keys.eKey);
            yield return Seconds(0.8f);
            Assert.That(Silex.IsRidden, Is.False, "Off the horse; refusal: " + Silex.LastRefusal);
            Assert.That(Motor.transform.parent, Is.Null);
            Assert.That(Motor.enabled && Motor.IsGrounded, "On foot again, with the controls");
            Assert.That(Vector3.Distance(Position, Silex.transform.position), Is.InRange(0.6f, 2f), "Beside the horse");
        }
    }
}
