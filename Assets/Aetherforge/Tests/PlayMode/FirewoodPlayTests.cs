using System.Collections;
using System.Linq;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4C on the real scene, with the real controls: gather branches at the ford, deliver them once.</summary>
    public sealed class FirewoodPlayTests : BrumevalSession
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator BranchesGatheredAtTheFordAreDeliveredToTheInnOnce()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 10f * 60f;
            BranchPickup branch = Object.FindObjectsByType<BranchPickup>(FindObjectsInactive.Exclude).OrderBy(b => b.Id).First();
            Vector3 side = Vector3.ProjectOnPlane(Position - branch.transform.position, Vector3.up).normalized;
            if (side == Vector3.zero) side = Vector3.back;
            yield return StandNear(branch.FocusPoint, side, 1.1f);
            Assert.That(Interactor.Target, Is.SameAs(branch), "The branch is offered, target " + Interactor.Target);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.6f);
            Assert.That(Context.State.Life.Firewood.HeldBy(BranchPickup.Player), Is.GreaterThanOrEqualTo(1), "In the arms");
            Assert.That(branch.IsAvailable, Is.False, "No longer on the ground");

            WoodDelivery box = Object.FindAnyObjectByType<WoodDelivery>();
            Transform room = GameObject.Find("World/Village/Inn/Taproom").transform;
            Vector3 approach = room.TransformPoint(new Vector3(1.15f, 0f, -2.7f));
            yield return StandNear(box.FocusPoint, approach - box.FocusPoint, 1.0f);
            Assert.That(Interactor.Target, Is.SameAs(box), "The wood box is offered, target " + Interactor.Target);
            yield return Tap(Keys.eKey);
            yield return Seconds(0.6f);
            int stock = Context.State.Life.Kitchens.Firewood("inn");
            Assert.That(stock, Is.GreaterThanOrEqualTo(1), "Credited to the kitchen");
            Assert.That(Context.State.Life.Firewood.HeldBy(BranchPickup.Player), Is.Zero, "Not in the arms and in the kitchen at once");
            Assert.That(box.IsAvailable, Is.False, "Nothing left to deliver");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.6f);
            Assert.That(Context.State.Life.Kitchens.Firewood("inn"), Is.EqualTo(stock), "Never credited twice");
        }
    }
}
