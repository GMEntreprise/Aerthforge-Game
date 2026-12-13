using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <summary>Unique identity of a piece of equipment; null for stackable resources.</summary>
        public readonly string Instance;

        public InventoryStack(ItemId item, int quantity) : this(item, quantity, null)
        {
        }

        private InventoryStack(ItemId item, int quantity, string instance)
        {
            Item = item;
            Quantity = quantity;
            Instance = instance;
        }

        public static InventoryStack Single(ItemId item, string instance) => new InventoryStack(item, 1, instance);
        public bool IsEmpty => Quantity == 0;
    }

    public readonly struct ItemAmount
    {
        public readonly ItemId Item;
        public readonly int Quantity;

        public ItemAmount(ItemId item, int quantity)
        {
            if (quantity < 1) throw new ArgumentException("An amount must be at least one.", nameof(quantity));
            Item = item;
            Quantity = quantity;
        }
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

        /// <summary>Pays and receives in one operation. Every check happens on a copy, so a refusal changes nothing.</summary>
        public InventoryResult Exchange(IReadOnlyList<ItemAmount> given, IReadOnlyList<ItemAmount> received)
        {
            var trial = new InventoryState(_catalog, _slots.Length);
            Array.Copy(_slots, trial._slots, _slots.Length);
            foreach ((ItemAmount amount, bool remove) in given.Select(a => (a, true)).Concat(received.Select(a => (a, false))))
            {
                InventoryResult result = remove ? trial.Remove(amount.Item, amount.Quantity) : trial.Add(amount.Item, amount.Quantity);
                if (result != InventoryResult.Success) return result;
            }
            Array.Copy(trial._slots, _slots, _slots.Length);
            Changed?.Invoke();
            return InventoryResult.Success;
        }

        /// <summary>Used by equipment: one notification for the whole swap.</summary>
        internal void ReplaceAt(int index, InventoryStack stack)
        {
            _slots[index] = stack;
            Changed?.Invoke();
        }

        internal void Restore(int index, InventoryStack stack) => _slots[index] = stack;
        internal void Clear() => Array.Clear(_slots, 0, _slots.Length);
        internal void NotifyRestored() => Changed?.Invoke();

        private int Fill(ItemId item, int quantity, int maxStack, bool existingStacks)
        {
            for (int i = 0; i < _slots.Length && quantity > 0; i++)
            {
                if (_slots[i].IsEmpty == existingStacks) continue;
                if (existingStacks && !_slots[i].Item.Equals(item)) continue;
                int added = Math.Min(quantity, maxStack - _slots[i].Quantity);
                if (added == 0) continue;
                _slots[i] = _catalog.TryGet(item, out ItemDefinition definition) && definition.Slot.HasValue
                    ? InventoryStack.Single(item, Guid.NewGuid().ToString("N"))
                    : new InventoryStack(item, _slots[i].Quantity + added);
                quantity -= added;
            }
            return quantity;
        }
    }
}
