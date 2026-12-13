using System;
using Aetherforge.Domain.Inventory;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class InventoryTests
    {
        private static readonly ItemId Shard = new ItemId("resource.aether_shard");
        private static readonly ItemId Herb = new ItemId("resource.test_herb");
        private ItemCatalog _catalog;
        private InventoryState _inventory;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _catalog = new ItemCatalog(new[]
            {
                new ItemDefinition(Shard, "item.aether_shard.name", "item.aether_shard.description", 99),
                new ItemDefinition(Herb, "herb", "herb", 10)
            });
            _inventory = new InventoryState(_catalog, 2);
            _changes = 0;
            _inventory.Changed += () => _changes++;
        }

        [Test]
        public void AddingAValidResourceIncreasesTheQuantity()
        {
            Assert.That(_inventory.Add(Shard, 1), Is.EqualTo(InventoryResult.Success));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(1));
            Assert.That(_changes, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-4)]
        public void InvalidQuantitiesAreRejected(int quantity)
        {
            _inventory.Add(Shard, 5);
            Assert.That(_inventory.Add(Shard, quantity), Is.EqualTo(InventoryResult.InvalidQuantity));
            Assert.That(_inventory.Remove(Shard, quantity), Is.EqualTo(InventoryResult.InvalidQuantity));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(5));
        }

        [Test]
        public void UnknownItemsAreRejected()
        {
            Assert.That(_inventory.Add(new ItemId("nope"), 1), Is.EqualTo(InventoryResult.UnknownItem));
            Assert.That(_changes, Is.Zero);
        }

        [Test]
        public void CompatibleStacksMergeAndRespectTheLimit()
        {
            _inventory.Add(Shard, 60);
            _inventory.Add(Shard, 60);
            Assert.That(_inventory.Slots[0].Quantity, Is.EqualTo(99));
            Assert.That(_inventory.Slots[1].Quantity, Is.EqualTo(21));
        }

        [Test]
        public void ImpossibleAdditionIsRejectedWithoutPartialMutation()
        {
            _inventory.Add(Shard, 190);
            _changes = 0;
            Assert.That(_inventory.CapacityFor(Shard), Is.EqualTo(8));
            Assert.That(_inventory.Add(Shard, 9), Is.EqualTo(InventoryResult.InsufficientCapacity));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(190));
            Assert.That(_inventory.Add(Shard, int.MaxValue), Is.EqualTo(InventoryResult.InsufficientCapacity));
            Assert.That(_changes, Is.Zero);
        }

        [Test]
        public void RemovingUnavailableQuantityFailsSafely()
        {
            _inventory.Add(Shard, 2);
            _changes = 0;
            Assert.That(_inventory.Remove(Shard, 3), Is.EqualTo(InventoryResult.InsufficientQuantity));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(2));
            Assert.That(_changes, Is.Zero);
        }

        [Test]
        public void RemovingTheFinalItemClearsOnlyItsSlot()
        {
            _inventory.Add(Herb, 1);
            _inventory.Add(Shard, 1);
            _inventory.Remove(Herb, 1);
            Assert.That(_inventory.Slots[0].IsEmpty, Is.True);
            Assert.That(_inventory.Slots[1].Item, Is.EqualTo(Shard));
        }

        [Test]
        public void CatalogRejectsDuplicatesAndInvalidStackSizes()
        {
            var shard = new ItemDefinition(Shard, "n", "d", 99);
            Assert.Throws<ArgumentException>(() => new ItemCatalog(new[] { shard, shard }));
            Assert.Throws<ArgumentException>(() => new ItemDefinition(Shard, "n", "d", 0));
            Assert.Throws<ArgumentException>(() => new ItemId(" "));
        }
    }
}
