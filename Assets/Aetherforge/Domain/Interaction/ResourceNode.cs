using System;
using Aetherforge.Domain.Inventory;

namespace Aetherforge.Domain.Interaction
{
    /// <summary>A gatherable world resource. Only GatherInteraction may mark it collected.</summary>
    public sealed class ResourceNode
    {
        public string Id { get; }
        public ItemId Item { get; }
        public int Quantity { get; }
        public bool IsCollected { get; private set; }

        public ResourceNode(string id, ItemId item, int quantity, bool collected = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A resource node needs an identifier.", nameof(id));
            if (quantity < 1) throw new ArgumentException("A resource node must grant at least one item.", nameof(quantity));
            Id = id;
            Item = item;
            Quantity = quantity;
            IsCollected = collected;
        }

        internal void MarkCollected() => IsCollected = true;
    }
}
