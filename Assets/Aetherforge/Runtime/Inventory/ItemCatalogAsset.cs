using System;
using System.Linq;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Inventory
{
    public enum Rarity { Common, Uncommon, Rare }

    [Serializable]
    public sealed class ItemEntry
    {
        public string Id;
        public string NameKey;
        public string DescriptionKey;
        [Min(1)] public int MaxStack = 99;
        public Texture2D Icon;
        public Rarity Rarity;
        /// <summary>Longer text shown when the item is examined.</summary>
        public string LoreKey;
        public bool Wearable;
        public EquipmentSlot Slot;
    }

    [CreateAssetMenu(menuName = "Aetherforge/Item Catalog")]
    public sealed class ItemCatalogAsset : ScriptableObject
    {
        [SerializeField] private ItemEntry[] _items = Array.Empty<ItemEntry>();
        [SerializeField, Min(1)] private int _inventorySlots = 12;

        public int InventorySlots => _inventorySlots;

        /// <summary>Throws when identifiers are duplicated or stack sizes are invalid.</summary>
        public ItemCatalog Build() => new ItemCatalog(_items.Select(item =>
            new ItemDefinition(new ItemId(item.Id), item.NameKey, item.DescriptionKey, item.MaxStack, item.Wearable ? item.Slot : (EquipmentSlot?)null)));

        public ItemEntry Entry(ItemId id) => Array.Find(_items, item => item.Id == id.Value) ?? throw new ArgumentException("Unknown item: " + id);
        public Texture2D IconOf(ItemId id) => Entry(id).Icon;
    }
}
