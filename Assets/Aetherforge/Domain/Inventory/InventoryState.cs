using System;
using System.Collections.Generic;

namespace Aetherforge.Domain.Inventory
{
    public enum InventoryResult
    {
        Success,
        InvalidQuantity,
        UnknownItem,
        InsufficientCapacity,
        InsufficientQuantity
    }

    public readonly struct InventoryStack
    {
        public readonly ItemId Item;
        public readonly int Quantity;

        public InventoryStack(ItemId item, int quantity)
        {
            Item = item;
            Quantity = quantity;
        }

        public bool IsEmpty => Quantity == 0;
    }

    /// <summary>Authoritative slots. Every operation is atomic: it fully succeeds or changes nothing.</summary>
    public sealed class InventoryState
    {
        private readonly ItemCatalog _catalog;
        private readonly InventoryStack[] _slots;

        public InventoryState(ItemCatalog catalog, int slotCount)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (slotCount < 1) throw new ArgumentException("An inventory needs at least one slot.", nameof(slotCount));
            _slots = new InventoryStack[slotCount];
            Slots = Array.AsReadOnly(_slots);
        }

        /// <summary>Raised once after each successful mutation.</summary>
        public event Action Changed;

        public IReadOnlyList<InventoryStack> Slots { get; }

        public int QuantityOf(ItemId item)
        {
            int total = 0;
            foreach (InventoryStack slot in _slots)
                if (!slot.IsEmpty && slot.Item.Equals(item)) total += slot.Quantity;
            return total;
        }

        public int CapacityFor(ItemId item)
        {
            if (!_catalog.TryGet(item, out ItemDefinition definition)) return 0;
            long capacity = 0;
            foreach (InventoryStack slot in _slots)
            {
                if (slot.IsEmpty) capacity += definition.MaxStack;
                else if (slot.Item.Equals(item)) capacity += definition.MaxStack - slot.Quantity;
            }
            return (int)Math.Min(capacity, int.MaxValue);
        }

        public InventoryResult Add(ItemId item, int quantity)
        {
            if (quantity <= 0) return InventoryResult.InvalidQuantity;
            if (!_catalog.TryGet(item, out ItemDefinition definition)) return InventoryResult.UnknownItem;
            if (CapacityFor(item) < quantity) return InventoryResult.InsufficientCapacity;

            int left = Fill(item, quantity, definition.MaxStack, existingStacks: true);
            Fill(item, left, definition.MaxStack, existingStacks: false);
            Changed?.Invoke();
            return InventoryResult.Success;
        }

        public InventoryResult Remove(ItemId item, int quantity)
        {
            if (quantity <= 0) return InventoryResult.InvalidQuantity;
            if (!_catalog.TryGet(item, out _)) return InventoryResult.UnknownItem;
            if (QuantityOf(item) < quantity) return InventoryResult.InsufficientQuantity;

            for (int i = _slots.Length - 1; i >= 0 && quantity > 0; i--)
            {
                if (_slots[i].IsEmpty || !_slots[i].Item.Equals(item)) continue;
                int taken = Math.Min(quantity, _slots[i].Quantity);
                int remaining = _slots[i].Quantity - taken;
                _slots[i] = remaining == 0 ? default : new InventoryStack(item, remaining);
                quantity -= taken;
            }
            Changed?.Invoke();
            return InventoryResult.Success;
        }

        private int Fill(ItemId item, int quantity, int maxStack, bool existingStacks)
        {
            for (int i = 0; i < _slots.Length && quantity > 0; i++)
            {
                if (_slots[i].IsEmpty == existingStacks) continue;
                if (existingStacks && !_slots[i].Item.Equals(item)) continue;
                int added = Math.Min(quantity, maxStack - _slots[i].Quantity);
                if (added == 0) continue;
                _slots[i] = new InventoryStack(item, _slots[i].Quantity + added);
                quantity -= added;
            }
            return quantity;
        }
    }
}
