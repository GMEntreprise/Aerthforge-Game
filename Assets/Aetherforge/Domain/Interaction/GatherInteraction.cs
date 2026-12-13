using System;
using Aetherforge.Domain.Inventory;

namespace Aetherforge.Domain.Interaction
{
    public enum GatherResult
    {
        Started,
        Collected,
        Busy,
        Unavailable,
        OutOfRange,
        Occluded,
        InventoryFull,
        Rejected,
        NotActive
    }

    /// <summary>Exactly-once gathering transaction: the node is consumed only after the inventory accepts it.</summary>
    public sealed class GatherInteraction
    {
        private readonly InventoryState _inventory;
        private ResourceNode _node;

        public GatherInteraction(InventoryState inventory, float range)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            if (!(range > 0f)) throw new ArgumentException("Interaction range must be positive.", nameof(range));
            Range = range;
        }

        public float Range { get; }
        public bool IsActive => _node != null;

        public GatherResult Begin(ResourceNode node, float distance, bool hasLineOfSight)
        {
            if (IsActive) return GatherResult.Busy;
            if (node == null || node.IsCollected) return GatherResult.Unavailable;
            if (!(distance <= Range)) return GatherResult.OutOfRange;
            if (!hasLineOfSight) return GatherResult.Occluded;
            _node = node;
            return GatherResult.Started;
        }

        public GatherResult Complete()
        {
            if (!IsActive) return GatherResult.NotActive;
            ResourceNode node = _node;
            _node = null;
            if (node.IsCollected) return GatherResult.Unavailable;

            switch (_inventory.Add(node.Item, node.Quantity))
            {
                case InventoryResult.Success:
                    node.MarkCollected();
                    return GatherResult.Collected;
                case InventoryResult.InsufficientCapacity:
                    return GatherResult.InventoryFull;
                default:
                    return GatherResult.Rejected;
            }
        }

        public void Cancel() => _node = null;
    }
}
