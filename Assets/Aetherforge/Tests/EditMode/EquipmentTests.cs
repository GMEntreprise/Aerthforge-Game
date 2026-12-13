using System;
using System.Linq;
using Aetherforge.Domain.Inventory;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class EquipmentTests
    {
        private static readonly ItemId Shard = new ItemId("resource.aether_shard");
        private static readonly ItemId Scarf = new ItemId("equipment.scarf.traveler");
        private static readonly ItemId Mist = new ItemId("equipment.scarf.brumeval");
        private static readonly ItemId Tunic = new ItemId("equipment.torso.apprentice");
        private InventoryState _inventory;
        private EquipmentState _equipment;

        [SetUp]
        public void SetUp()
        {
            var catalog = new ItemCatalog(new[]
            {
                new ItemDefinition(Shard, "n", "d", 99),
                new ItemDefinition(Scarf, "n", "d", 1, EquipmentSlot.Scarf),
                new ItemDefinition(Mist, "n", "d", 1, EquipmentSlot.Scarf),
                new ItemDefinition(Tunic, "n", "d", 1, EquipmentSlot.Torso)
            });
            _inventory = new InventoryState(catalog, 3);
            _equipment = new EquipmentState(_inventory, catalog, EquipmentSlot.Torso);
        }

        [Test]
        public void EquipmentCannotStack() =>
            Assert.Throws<ArgumentException>(() => new ItemDefinition(Scarf, "n", "d", 5, EquipmentSlot.Scarf));

        [Test]
        public void InstancesAreUnique()
        {
            _inventory.Add(Scarf, 2);
            Assert.That(_inventory.Slots[0].Instance, Is.Not.Null.And.Not.Empty);
            Assert.That(_inventory.Slots[0].Instance, Is.Not.EqualTo(_inventory.Slots[1].Instance));
            _inventory.Add(Shard, 1);
            Assert.That(_inventory.Slots[2].Instance, Is.Null);
        }

        [Test]
        public void EquippingMovesExactlyThatInstance()
        {
            _inventory.Add(Scarf, 2);
            string second = _inventory.Slots[1].Instance;
            Assert.That(_equipment.Equip(1), Is.EqualTo(EquipmentResult.Success));
            Assert.That(_equipment[EquipmentSlot.Scarf].Instance, Is.EqualTo(second));
            Assert.That(_inventory.QuantityOf(Scarf), Is.EqualTo(1));
            Assert.That(_inventory.Slots[1].IsEmpty);
        }

        [Test]
        public void IncompatibleItemsAreRejected()
        {
            _inventory.Add(Shard, 1);
            _inventory.Add(Scarf, 1);
            Assert.That(_equipment.Equip(0), Is.EqualTo(EquipmentResult.NotEquipment));
            Assert.That(_equipment.Equip(1, EquipmentSlot.Torso), Is.EqualTo(EquipmentResult.WrongSlot));
            Assert.That(_equipment.Equip(2), Is.EqualTo(EquipmentResult.Empty));
            Assert.That(_equipment.Equip(99), Is.EqualTo(EquipmentResult.Empty));
            Assert.That(_inventory.QuantityOf(Scarf), Is.EqualTo(1));
        }

        [Test]
        public void ReplacingIsAtomicEvenWithAFullInventory()
        {
            _inventory.Add(Scarf, 1);
            _equipment.Equip(0);
            string old = _equipment[EquipmentSlot.Scarf].Instance;
            _inventory.Add(Mist, 1);
            _inventory.Add(Shard, 198);
            Assert.That(_inventory.CapacityFor(Scarf), Is.Zero);
            Assert.That(_equipment.Equip(0), Is.EqualTo(EquipmentResult.Success));
            Assert.That(_equipment[EquipmentSlot.Scarf].Item, Is.EqualTo(Mist));
            Assert.That(_inventory.Slots[0].Instance, Is.EqualTo(old));
        }

        [Test]
        public void UnequippingReturnsTheSameInstance()
        {
            _inventory.Add(Scarf, 1);
            string id = _inventory.Slots[0].Instance;
            _equipment.Equip(0);
            Assert.That(_equipment.Unequip(EquipmentSlot.Scarf), Is.EqualTo(EquipmentResult.Success));
            Assert.That(_inventory.Slots.Single(s => !s.IsEmpty).Instance, Is.EqualTo(id));
            Assert.That(_equipment[EquipmentSlot.Scarf].IsEmpty);
            Assert.That(_equipment.Unequip(EquipmentSlot.Scarf), Is.EqualTo(EquipmentResult.Empty));
        }

        [Test]
        public void FullInventoryKeepsTheGarmentWorn()
        {
            _inventory.Add(Scarf, 1);
            _equipment.Equip(0);
            _inventory.Add(Shard, 297);
            int changes = 0;
            _equipment.Changed += () => changes++;
            Assert.That(_equipment.Unequip(EquipmentSlot.Scarf), Is.EqualTo(EquipmentResult.InventoryFull));
            Assert.That(_equipment[EquipmentSlot.Scarf].Item, Is.EqualTo(Scarf));
            Assert.That(changes, Is.Zero, "A refused command leaves the appearance alone");
        }

        [Test]
        public void RequiredClothesCanBeReplacedButNotRemoved()
        {
            _inventory.Add(Tunic, 1);
            _equipment.Equip(0);
            Assert.That(_equipment.Unequip(EquipmentSlot.Torso), Is.EqualTo(EquipmentResult.RequiredSlot));
        }

        [Test]
        public void RepeatedCommandsNeverDuplicate()
        {
            _inventory.Add(Scarf, 1);
            for (int i = 0; i < 25; i++)
            {
                _equipment.Equip(i % 3);
                _equipment.Unequip(EquipmentSlot.Scarf);
                int total = _inventory.QuantityOf(Scarf) + (_equipment[EquipmentSlot.Scarf].IsEmpty ? 0 : 1);
                Assert.That(total, Is.EqualTo(1));
            }
        }

        [Test]
        public void ExchangeIsAllOrNothing()
        {
            _inventory.Add(Shard, 297);
            var price = new[] { new ItemAmount(Shard, 1) };
            var reward = new[] { new ItemAmount(Mist, 1) };
            Assert.That(_inventory.Exchange(price, reward), Is.EqualTo(InventoryResult.InsufficientCapacity));
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(297));
            _inventory.Remove(Shard, 98);
            Assert.That(_inventory.Exchange(price, reward), Is.EqualTo(InventoryResult.Success), "Paying the last shard of a stack frees its slot");
            Assert.That(_inventory.QuantityOf(Shard), Is.EqualTo(198));
            Assert.That(_inventory.QuantityOf(Mist), Is.EqualTo(1));
            _inventory.Remove(Shard, 198);
            Assert.That(_inventory.Exchange(price, reward), Is.EqualTo(InventoryResult.InsufficientQuantity));
            Assert.That(_inventory.QuantityOf(Mist), Is.EqualTo(1));
        }
    }
}
