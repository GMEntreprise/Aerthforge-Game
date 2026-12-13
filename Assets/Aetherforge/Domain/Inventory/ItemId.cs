using System;

namespace Aetherforge.Domain.Inventory
{
    /// <summary>Stable item identity, safe to persist.</summary>
    public readonly struct ItemId : IEquatable<ItemId>
    {
        public readonly string Value;

        public ItemId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Item identifiers cannot be empty.", nameof(value));
            Value = value;
        }

        public bool Equals(ItemId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is ItemId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
    }
}
