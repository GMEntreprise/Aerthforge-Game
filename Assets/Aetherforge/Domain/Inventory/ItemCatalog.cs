using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Inventory
{
    /// <summary>Immutable item metadata. Texts are localisation keys, never display strings.</summary>
    public sealed class ItemDefinition
    {
        public ItemId Id { get; }
        public string NameKey { get; }
        public string DescriptionKey { get; }
        public int MaxStack { get; }
        /// <summary>Where the item is worn; null for resources.</summary>
        public EquipmentSlot? Slot { get; }

        public ItemDefinition(ItemId id, string nameKey, string descriptionKey, int maxStack, EquipmentSlot? slot = null)
        {
            if (id.Value == null) throw new ArgumentException("An item needs an identifier.", nameof(id));
            if (maxStack < 1) throw new ArgumentException("Stack size must be at least one.", nameof(maxStack));
            if (slot.HasValue && maxStack != 1) throw new ArgumentException("Equipment does not stack.", nameof(maxStack));
            Id = id;
            Slot = slot;
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
            MaxStack = maxStack;
        }
    }

    public sealed class ItemCatalog
    {
        private readonly Dictionary<ItemId, ItemDefinition> _items = new Dictionary<ItemId, ItemDefinition>();

        public ItemCatalog(IEnumerable<ItemDefinition> definitions)
        {
            foreach (ItemDefinition definition in definitions)
            {
                if (_items.ContainsKey(definition.Id)) throw new ArgumentException("Duplicate item identifier: " + definition.Id);
                _items.Add(definition.Id, definition);
            }
        }

        public IEnumerable<ItemDefinition> All => _items.Values;

        public bool TryGet(ItemId id, out ItemDefinition definition) => _items.TryGetValue(id, out definition);
    }
}
