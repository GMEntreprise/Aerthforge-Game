using System;

namespace Aetherforge.Domain.Persistence
{
    [Serializable]
    public sealed class SavedEntry
    {
        public string Key;
        public string Value;
    }

    [Serializable]
    public sealed class SavedStack
    {
        public int Slot;
        public string Item;
        public int Quantity;
        public string Instance;
    }

    /// <summary>Plain content of a save file. Public fields only, so that any serializer can handle it.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string ProfileId;
        public string Name;
        public string SavedAtUtc;
        public SavedEntry[] Appearance = Array.Empty<SavedEntry>();
        public SavedStack[] Inventory = Array.Empty<SavedStack>();
        public SavedStack[] Equipment = Array.Empty<SavedStack>();
        public SavedEntry[] Quests = Array.Empty<SavedEntry>();
        public string[] CollectedNodes = Array.Empty<string>();
        public string[] OpenedChests = Array.Empty<string>();
        public string[] OpenDoors = Array.Empty<string>();
        public string[] ExploredPlaces = Array.Empty<string>();
        public bool HasPosition;
        public float X, Y, Z, Yaw;
    }

    /// <summary>Upgrades old saves one version at a time. Refuses files written by a newer game.</summary>
    public sealed class SaveMigrator
    {
        public static readonly SaveMigrator Default = new SaveMigrator(SaveData.CurrentVersion, Array.Empty<Action<SaveData>>());

        private readonly int _current;
        private readonly Action<SaveData>[] _steps;

        /// <param name="steps">Step i upgrades version i + 1 to version i + 2.</param>
        public SaveMigrator(int current, Action<SaveData>[] steps)
        {
            if (steps.Length != current - 1) throw new ArgumentException("Every older version needs exactly one migration step.", nameof(steps));
            _current = current;
            _steps = steps;
        }

        public bool TryUpgrade(SaveData data)
        {
            if (data.Version < 1 || data.Version > _current) return false;
            while (data.Version < _current)
            {
                _steps[data.Version - 1](data);
                data.Version++;
            }
            return true;
        }
    }
}
