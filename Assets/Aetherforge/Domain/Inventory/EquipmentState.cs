using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Domain.Inventory
{
    /// <remarks>MainHand and OffHand (3.2 §4) are appended: saves store slots by number.</remarks>
    public enum EquipmentSlot { Head, Torso, Legs, Feet, Hands, Scarf, Back, MainHand, OffHand }
    public enum EquipmentResult { Success, Empty, NotEquipment, WrongSlot, InventoryFull, RequiredSlot }

    /// <summary>Worn items. An instance is always either worn or in the inventory, never both.</summary>
    public sealed class EquipmentState
    {
        private readonly InventoryState _inventory;
        private readonly ItemCatalog _catalog;
        private readonly HashSet<EquipmentSlot> _required;
        private readonly InventoryStack[] _worn = new InventoryStack[Enum.GetValues(typeof(EquipmentSlot)).Length];

        /// <param name="required">Slots that can be replaced but never left empty.</param>
        public EquipmentState(InventoryState inventory, ItemCatalog catalog, params EquipmentSlot[] required)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _required = new HashSet<EquipmentSlot>(required);
        }

        /// <summary>Raised once after each successful command.</summary>
        public event Action Changed;

        public InventoryStack this[EquipmentSlot slot] => _worn[(int)slot];
        public bool IsRequired(EquipmentSlot slot) => _required.Contains(slot);

        public EquipmentResult Equip(int inventoryIndex, EquipmentSlot? target = null)
        {
            if (inventoryIndex < 0 || inventoryIndex >= _inventory.Slots.Count) return EquipmentResult.Empty;
            InventoryStack item = _inventory.Slots[inventoryIndex];
            if (item.IsEmpty) return EquipmentResult.Empty;
            if (!_catalog.TryGet(item.Item, out ItemDefinition definition) || !(definition.Slot is EquipmentSlot slot)) return EquipmentResult.NotEquipment;
            if (target.HasValue && target.Value != slot) return EquipmentResult.WrongSlot;

            // The two instances trade places, so a full inventory can never lose one.
            InventoryStack previous = _worn[(int)slot];
            _worn[(int)slot] = item;
            _inventory.ReplaceAt(inventoryIndex, previous);
            Changed?.Invoke();
            return EquipmentResult.Success;
        }

        public EquipmentResult Unequip(EquipmentSlot slot)
        {
            InventoryStack item = _worn[(int)slot];
            if (item.IsEmpty) return EquipmentResult.Empty;
            if (_required.Contains(slot)) return EquipmentResult.RequiredSlot;
            int free = _inventory.Slots.ToList().FindIndex(s => s.IsEmpty);
            if (free < 0) return EquipmentResult.InventoryFull;
            _worn[(int)slot] = default;
            _inventory.ReplaceAt(free, item);
            Changed?.Invoke();
            return EquipmentResult.Success;
        }

        /// <summary>Restores a worn instance from a save or a starting outfit. Incompatible items are refused.</summary>
        internal bool Restore(EquipmentSlot slot, InventoryStack item)
        {
            if (!_catalog.TryGet(item.Item, out ItemDefinition definition) || definition.Slot != slot) return false;
            _worn[(int)slot] = item;
            return true;
        }

        internal void Clear() => Array.Clear(_worn, 0, _worn.Length);
        internal void NotifyRestored() => Changed?.Invoke();
    }
}
