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
    public sealed class SavedObject
    {
        public string Id;
        public float X, Y, Z, Yaw;
        public string Surface;
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;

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
        /// <summary>Version 2: furniture and objects moved by the player, residents already met.</summary>
        public SavedObject[] Objects = Array.Empty<SavedObject>();
        public string[] MetResidents = Array.Empty<string>();
        /// <summary>Version 3: the world's day and hour, its weather, the places found, the waypoint and the tutorials.</summary>
        public int Day = 1;
        public float MinuteOfDay = 8f * 60f;
        public int Weather;
        public string[] Discovered = Array.Empty<string>();
        public bool HasWaypoint;
        public float WaypointX, WaypointZ;
        public string[] Tutorials = Array.Empty<string>();
        public bool TutorialsOff;
        public string TrackedQuest;
        public bool HasPosition;
        public float X, Y, Z, Yaw;
        /// <summary>Phase 1.4 (Unity): branches taken or wet (Firewood), bundles already delivered. Absent fields read as empty.</summary>
        public SavedEntry[] Firewood = Array.Empty<SavedEntry>();
        public string[] DeliveredBundles = Array.Empty<string>();
        /// <summary>Phase 1.4 (Unity): windows and shutters that are not closed, by id ("open|shutters").</summary>
        public SavedEntry[] Windows = Array.Empty<SavedEntry>();
        /// <summary>Phase 1.4 (Unity): orders, tills and wages of every venue, and the pantry ("stock|reserved").</summary>
        public SavedEntry[] Orders = Array.Empty<SavedEntry>();
        public SavedEntry[] Pantry = Array.Empty<SavedEntry>();
        /// <summary>Phase 1.4 (Unity): wetness of each garment instance, 0 to 1.</summary>
        public SavedEntry[] Wetness = Array.Empty<SavedEntry>();
        public string[] Events = Array.Empty<string>();
        /// <summary>Phase 1.6B (Unity): town gates, "phase|progress|locked" by id.</summary>
        public SavedEntry[] Gates = Array.Empty<SavedEntry>();
        /// <summary>Phase 1.7 (Unity): horses, "x|z|yaw|trust|fear|rider" by id.</summary>
        public SavedEntry[] Horses = Array.Empty<SavedEntry>();
        /// <summary>3.1E (Unity): tankards, "owner|holder|place|status|ml|drink" by id.</summary>
        public SavedEntry[] Tankards = Array.Empty<SavedEntry>();
        /// <summary>3.1F (Unity): the player's coins, and each shop's stock and till ("item=count;...|till").</summary>
        public int Coins = -1;
        public SavedEntry[] Shops = Array.Empty<SavedEntry>();
        /// <summary>3.2 §9 (Unity): tame or named animals, "x|z|trust|state" by id.</summary>
        public SavedEntry[] Wildlife = Array.Empty<SavedEntry>();
    }

    /// <summary>Upgrades old saves one version at a time. Refuses files written by a newer game.</summary>
    public sealed class SaveMigrator
    {
        public static readonly SaveMigrator Default = new SaveMigrator(SaveData.CurrentVersion, new Action<SaveData>[]
        {
            // 1 → 2: the village remembers moved objects and residents met.
            data =>
            {
                data.Objects = data.Objects ?? Array.Empty<SavedObject>();
                data.MetResidents = data.MetResidents ?? Array.Empty<string>();
            },
            // 2 → 3: a new world clock starts in the morning, under a clear sky, with nothing yet discovered.
            data =>
            {
                data.Day = 1;
                data.MinuteOfDay = 8f * 60f;
                data.Weather = 0;
                data.Discovered = data.Discovered ?? Array.Empty<string>();
                data.Tutorials = data.Tutorials ?? Array.Empty<string>();
            }
        });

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
