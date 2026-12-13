using System;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class InteractionTests
    {
        private static readonly ItemId Shard = new ItemId("resource.aether_shard");
        private InventoryState _inventory;
        private ResourceNode _node;
        private GatherInteraction _gather;

        [SetUp]
        public void SetUp()
        {
            var catalog = new ItemCatalog(new[] { new ItemDefinition(Shard, "n", "d", 1) });
            _inventory = new InventoryState(catalog, 1);
            _node = new ResourceNode("node.arch", Shard, 1);
            _gather = new GatherInteraction(_inventory, 2f);
        }

        [Test]
        public void CompletedGatherGrantsExactlyOneAndMarksCollected()
        {
            Assert.That(_gather.Begin(_node, 1f, true), Is.EqualTo(GatherResult.Started));
            Assert.That(_node.IsCollected, Is.False);
            Assert.That(_gather.Complete(), Is.EqualTo(GatherResult.Collected));
            Assert.That(_node.IsCollected, Is.True);
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(1));
        }

        [Test]
        public void OutOfRangeOrOccludedIsRejected()
        {
            Assert.That(_gather.Begin(_node, 2.5f, true), Is.EqualTo(GatherResult.OutOfRange));
            Assert.That(_gather.Begin(_node, float.NaN, true), Is.EqualTo(GatherResult.OutOfRange));
            Assert.That(_gather.Begin(_node, 1f, false), Is.EqualTo(GatherResult.Occluded));
            Assert.That(_gather.IsActive, Is.False);
        }

        [Test]
        public void SpammedCommandsCannotDuplicateTheReward()
        {
            _gather.Begin(_node, 1f, true);
            Assert.That(_gather.Begin(_node, 1f, true), Is.EqualTo(GatherResult.Busy));
            _gather.Complete();
            Assert.That(_gather.Complete(), Is.EqualTo(GatherResult.NotActive));
            Assert.That(_gather.Begin(_node, 1f, true), Is.EqualTo(GatherResult.Unavailable));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(1));
        }

        [Test]
        public void FullInventoryPreservesTheResourceAndAllowsRetry()
        {
            _inventory.Add(Shard, 1);
            _gather.Begin(_node, 1f, true);
            Assert.That(_gather.Complete(), Is.EqualTo(GatherResult.InventoryFull));
            Assert.That(_node.IsCollected, Is.False);
            _inventory.Remove(Shard, 1);
            _gather.Begin(_node, 1f, true);
            Assert.That(_gather.Complete(), Is.EqualTo(GatherResult.Collected));
        }

        [Test]
        public void CancelledGatherGrantsNothing()
        {
            _gather.Begin(_node, 1f, true);
            _gather.Cancel();
            Assert.That(_gather.Complete(), Is.EqualTo(GatherResult.NotActive));
            Assert.That(_inventory.QuantityOf(Shard), Is.Zero);
            Assert.That(_node.IsCollected, Is.False);
        }

        [Test]
        public void TargetScorePrefersCloseAndCentredTargets()
        {
            float near = TargetScoring.Score(0.5f, 2f, 1f, false);
            Assert.That(near, Is.GreaterThan(TargetScoring.Score(1.8f, 2f, 1f, false)));
            Assert.That(near, Is.GreaterThan(TargetScoring.Score(0.5f, 2f, -0.5f, false)));
        }

        [Test]
        public void CurrentTargetIsKeptWhenScoresAreNearlyEqual()
        {
            Assert.That(TargetScoring.Score(1.05f, 2f, 1f, true),
                Is.GreaterThan(TargetScoring.Score(1f, 2f, 1f, false)));
        }

        [Test]
        public void NodeRequiresAValidIdentityAndQuantity()
        {
            Assert.Throws<ArgumentException>(() => new ResourceNode("", Shard, 1));
            Assert.Throws<ArgumentException>(() => new ResourceNode("a", Shard, 0));
        }
    }
}
