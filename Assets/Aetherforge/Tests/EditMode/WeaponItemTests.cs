using Aetherforge.Domain.Inventory;
using Aetherforge.EditorTools;
using Aetherforge.Inventory;
using NUnit.Framework;
using UnityEditor;

namespace Aetherforge.Tests
{
    /// <summary>3.2 §4: the starting weapons are items of the inventory, worn in the main or off hand.</summary>
    public sealed class WeaponItemTests
    {
        private static ItemCatalogAsset Items => AssetDatabase.LoadAssetAtPath<ItemCatalogAsset>(ContentSetup.Items);

        [Test]
        public void EveryStartingWeaponIsAWearableItemOfItsHand()
        {
            foreach ((string id, string _, string kind, float _) in CharacterModels.Weapons)
            {
                ItemEntry entry = Items.Entry(new ItemId("equipment.weapon." + id));
                Assert.That(entry.Wearable, id);
                Assert.That(entry.Slot, Is.EqualTo(kind == "bouclier" ? EquipmentSlot.OffHand : EquipmentSlot.MainHand), id);
                Assert.That(entry.Icon, Is.Not.Null, id + " is pictured from its model");
            }
        }

        [Test]
        public void AWeaponIsWornOnceAndComesBackToTheBagWhenRemoved()
        {
            var catalog = Items.Build();
            var inventory = new InventoryState(catalog, 12);
            var equipment = new EquipmentState(inventory, catalog);
            var sword = new ItemId("equipment.weapon.longsword");
            Assert.That(inventory.Add(sword, 1), Is.EqualTo(InventoryResult.Success));
            Assert.That(equipment.Equip(0), Is.EqualTo(EquipmentResult.Success));
            Assert.That(equipment[EquipmentSlot.MainHand].Item, Is.EqualTo(sword), "a sword goes to the main hand");
            Assert.That(inventory.QuantityOf(sword), Is.Zero, "worn, not also in the bag");
            Assert.That(equipment.Unequip(EquipmentSlot.MainHand), Is.EqualTo(EquipmentResult.Success));
            Assert.That(equipment[EquipmentSlot.MainHand].IsEmpty);
            Assert.That(inventory.QuantityOf(sword), Is.EqualTo(1));
        }
    }
}
