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

        public ItemDefinition(ItemId id, string nameKey, string descriptionKey, int maxStack)
        {
            if (id.Value == null) throw new ArgumentException("An item needs an identifier.", nameof(id));
            if (maxStack < 1) throw new ArgumentException("Stack size must be at least one.", nameof(maxStack));
            Id = id;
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

        public bool TryGet(ItemId id, out ItemDefinition definition) => _items.TryGetValue(id, out definition);
    }
}
