using System;
using System.Collections;
using System.Linq;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Interaction;
using Aetherforge.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Fishing played through the controls: the rod, the cast, the strike, the reel, the catch (phase 2.6).</summary>
    public sealed class FishingTests : BrumevalSession
    {
        private static readonly ItemId Rod = new ItemId(FishingSpot.Rod);

        private FishingSpot Spot(string place) => UnityEngine.Object.FindObjectsByType<FishingSpot>(FindObjectsSortMode.None).Single(s => s.PlaceId == place);
        private FishingController Fishing => Motor.GetComponent<FishingController>();
        private int Fish => Context.Assets.Fish.Sum(f => Game.Inventory.QuantityOf(new ItemId(f.Item)));

        private IEnumerator StandBefore(Component target, float distance)
        {
            Vector3 forward = target.transform.forward;
            Vector3 at = target.transform.position - forward * distance;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(forward).eulerAngles.y);
        }

        private static IEnumerator Until(Func<bool> condition, float seconds, string reason)
        {
            for (float left = seconds; !condition(); left -= Time.deltaTime)
            {
                Assert.That(left, Is.GreaterThan(0f), reason);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator WaitingKeepsOnlyFishingInstructionsAndConnectsTheRodToTheFloat()
        {
            Game.Inventory.Add(Rod, 1);
            yield return StandBefore(Spot("place.fishing.bridge"), 0.5f);
            Assert.That(Hud.Tutorial.Text, Is.Not.Empty);
            yield return Tap(Keys.eKey);
            yield return Tap(Keys.eKey);
            yield return Seconds(1f);
            Assert.That(Fishing.Session.Phase, Is.EqualTo(FishingPhase.Waiting));
            Assert.That(Hud.Tutorial.Text, Is.Empty, "Exploration tutorial during fishing");
            Assert.That(Hud.PromptText, Does.Not.Contain("Ferrer"), "Strike is offered only on a bite");
            Transform gear = Motor.transform.Find("FishingGear");
            LineRenderer line = gear.GetComponent<LineRenderer>();
            Assert.That(line.positionCount, Is.GreaterThan(2), "The slack line follows a curve");
            Assert.That(Vector3.Distance(line.GetPosition(0), gear.Find("FishingRod/Tip").position), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(line.GetPosition(line.positionCount - 1), gear.Find("Float").position), Is.LessThan(0.001f));
            yield return Tap(Keys.escapeKey);
            Assert.That(Hud.Tutorial.Text, Is.Not.Empty);
            Assert.That(Motor.MovementLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator WithoutARodTheBankSaysWhatIsMissing()
        {
            FishingSpot spot = Spot("place.fishing.bridge");
            yield return StandBefore(spot, 0.5f);
            yield return Seconds(0.4f);
            Assert.That(Interactor.Target, Is.SameAs(spot));
            Assert.That(Hud.PromptText, Does.Contain("Il faut une canne à pêche"));
            yield return Tap(Keys.eKey);
            Assert.That(Fishing.IsActive, Is.False);
        }

        [UnityTest]
        public IEnumerator TheRodIsTakenOnceAndAFishIsCaughtOnce()
        {
            Context.Settings.Set(SettingId.FishingAssist, 1f);
            RodRack rack = UnityEngine.Object.FindAnyObjectByType<RodRack>();
            yield return StandBefore(rack, 1.2f);
            yield return Seconds(0.4f);
            Assert.That(Interactor.Target, Is.SameAs(rack));
            yield return Tap(Keys.eKey);
            yield return Seconds(0.6f);
            Assert.That(Game.Inventory.QuantityOf(Rod), Is.EqualTo(1));
            Assert.That(rack.IsAvailable, Is.False, "The rack is empty");

            FishingSpot spot = Spot("place.fishing.bridge");
            yield return StandBefore(spot, 0.5f);
            yield return Seconds(0.4f);
            Assert.That(Interactor.Target, Is.SameAs(spot));
            yield return Tap(Keys.eKey);
            Assert.That(Fishing.IsActive);
            int before = Fish;
            FishingSession session = Fishing.Session;
            for (int cast = 0; cast < 4 && Fish == before; cast++)
            {
                yield return Tap(Keys.eKey);
                Assert.That(session.Phase, Is.EqualTo(FishingPhase.Waiting), "Cast");
                yield return Until(() => session.Phase != FishingPhase.Waiting, 10f, "A bite comes");
                if (session.Phase != FishingPhase.Bite) continue;
                yield return Tap(Keys.eKey);
                Assert.That(session.Phase, Is.EqualTo(FishingPhase.Reeling), "Struck in time");
                // Reel while the line allows it, let go when it is too tight.
                for (float t = 0f; session.Phase == FishingPhase.Reeling && t < 40f; t += Time.deltaTime)
                {
                    if (session.Tension < 0.6f) Press(Keys.eKey);
                    else Release(Keys.eKey);
                    yield return null;
                }
                Release(Keys.eKey);
                yield return Seconds(1.8f);
            }
            Assert.That(Fish, Is.EqualTo(before + 1), "One fish, in the bag, once");
            yield return Seconds(1f);
            Assert.That(Fish, Is.EqualTo(before + 1), "Never twice");
            yield return Tap(Keys.escapeKey);
            Assert.That(Fishing.IsActive, Is.False, "Escape puts the rod away");
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "...without opening the pause menu");
        }
    }
}
