using System.Collections;
using Aetherforge.Domain.Inventory;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    public sealed class GatheringTests : BrumevalSession
    {
        [UnityTest]
        public IEnumerator DisablingPickupDuringGatheringReleasesPlayerAndPreservesShard()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            Assert.That(Interactor.IsGathering);
            Pickup.gameObject.SetActive(false);
            yield return null;
            yield return null;
            Assert.That(Interactor.IsGathering, Is.False);
            Assert.That(Motor.MovementLocked, Is.False);
            Assert.That(Shards, Is.Zero);
            Pickup.gameObject.SetActive(true);
            yield return Seconds(0.1f);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator OpeningInventoryDuringGatheringCancelsReward()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            Assert.That(Interactor.IsGathering);
            yield return Tap(Keys.iKey);
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.Zero);
            Assert.That(Pickup.IsAvailable);
            Assert.That(Interactor.IsGathering, Is.False);
        }

        [UnityTest]
        public IEnumerator PromptAppearsInRangeAndDisappearsOutside()
        {
            Assert.That(Hud.IsPromptVisible, Is.False);
            yield return StandAtShard();
            Assert.That(Hud.IsPromptVisible);
            Assert.That(Hud.PromptText, Is.EqualTo("E Ramasser l'Éclat d'Aether"));
            yield return StandAt(0f, -6f, 0f);
            Assert.That(Hud.IsPromptVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator PromptNamesTheButtonOfTheDeviceInUse()
        {
            yield return StandAtShard();
            string keyboard = Hud.PromptText;
            Set(Pad.rightStick, new Vector2(0.05f, 0.9f));
            yield return Seconds(0.1f);
            Set(Pad.rightStick, Vector2.zero);
            yield return Seconds(0.1f);
            Assert.That(Hud.PromptText, Is.Not.EqualTo(keyboard));
            Assert.That(Hud.PromptText, Does.EndWith("Ramasser l'Éclat d'Aether"));
        }

        [UnityTest]
        public IEnumerator CollectingGivesExactlyOneShardAndRemovesIt()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            Assert.That(Interactor.IsGathering);
            Assert.That(Shards, Is.Zero, "The reward belongs to the end of the gesture");
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.EqualTo(1));
            Assert.That(Pickup.IsAvailable, Is.False);
            Assert.That(Hud.IsPromptVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator HammeringTheKeyNeverDuplicates()
        {
            yield return StandAtShard();
            for (int i = 0; i < 90; i++) yield return Tap(Keys.eKey);
            Assert.That(Shards, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PlayerCannotMoveWhileGatheringAndCanAfterwards()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            Vector3 start = Position;
            yield return Hold(0.5f, Keys.sKey);
            Assert.That(Vector3.Distance(start, Position), Is.LessThan(0.05f));
            yield return Seconds(0.8f);
            yield return Hold(0.6f, Keys.sKey);
            Assert.That(Vector3.Distance(start, Position), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator CannotCollectThroughAWall()
        {
            yield return StandAtShard();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(Position, Pickup.transform.position, 0.55f) + Vector3.up;
            wall.transform.localScale = new Vector3(4f, 4f, 0.1f);
            yield return Seconds(0.2f);
            Assert.That(Hud.IsPromptVisible, Is.False);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FullInventoryKeepsTheShardInTheWorldUntilThereIsRoom()
        {
            int capacity = Game.Inventory.Slots.Count * 99;
            Assert.That(Game.Inventory.Add(Shard, capacity), Is.EqualTo(InventoryResult.Success));
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.EqualTo(capacity));
            Assert.That(Pickup.IsAvailable);

            Assert.That(Game.Inventory.Remove(Shard, 5), Is.EqualTo(InventoryResult.Success));
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Assert.That(Shards, Is.EqualTo(capacity - 4));
            Assert.That(Pickup.IsAvailable, Is.False);
        }
    }
}
