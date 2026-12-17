using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.Quests;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Game
{
    /// <summary>Everything that belongs to one adventure, and its conversion to and from a save.</summary>
    public sealed class GameState
    {
        private readonly ItemCatalog _catalog;

        public GameState(ItemCatalog catalog, int inventorySlots, IEnumerable<QuestDefinition> quests)
        {
            _catalog = catalog;
            Inventory = new InventoryState(catalog, inventorySlots);
            Equipment = new EquipmentState(Inventory, catalog, EquipmentSlot.Torso, EquipmentSlot.Legs);
            World = new WorldState();
            Quests = new QuestLog(quests, Inventory, World);
            Objects = new WorldObjects();
            Places = new Reservations();
            Greetings = new GreetingDirector(new GreetingRules());
            Clock = new WorldClock();
            Weather = new WeatherState(new Random());
            Locations = new PlaceRegistry();
            Tutorials = new Activities.TutorialTracker(Activities.TutorialTracker.Standard);
            Life = new Life.TownLife(Places);
        }

        public InventoryState Inventory { get; }
        public EquipmentState Equipment { get; }
        public WorldState World { get; }
        public QuestLog Quests { get; }
        /// <summary>Furniture and portable objects the player can move.</summary>
        public WorldObjects Objects { get; }
        /// <summary>Seats and spots held by the player or a resident. Not saved: nobody sits after loading.</summary>
        public Reservations Places { get; }
        public GreetingDirector Greetings { get; }
        public WorldClock Clock { get; }
        public WeatherState Weather { get; }
        /// <summary>Named places, discoveries and the waypoint.</summary>
        public PlaceRegistry Locations { get; }
        public Activities.TutorialTracker Tutorials { get; }
        /// <summary>Everyday life of the town: firewood, venues and orders, door calls, windows (phases 1.4 to 1.7).</summary>
        public Life.TownLife Life { get; }
        /// <summary>The quest whose objective the HUD, the journal and the map all show.</summary>
        public string TrackedQuest { get; set; }

        public void Explore(string place) => World.Set(WorldFact.Explored, place);

        /// <summary>Dresses a new character. Throws on content errors: a starting outfit is authored, not user data.</summary>
        public void Wear(IEnumerable<ItemId> outfit)
        {
            foreach (ItemId item in outfit)
            {
                if (!_catalog.TryGet(item, out ItemDefinition definition) || !(definition.Slot is EquipmentSlot slot) ||
                    !Equipment.Restore(slot, InventoryStack.Single(item, Guid.NewGuid().ToString("N")))) throw new ArgumentException(item + " cannot be worn.");
            }
            Equipment.NotifyRestored();
        }

        public void WriteTo(SaveData data)
        {
            data.Inventory = Save(Inventory.Slots);
            data.Equipment = Save(((EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot))).Select(s => Equipment[s]).ToArray());
            data.Quests = Quests.Saved.Select(q => new SavedEntry { Key = q.Key, Value = q.Value }).ToArray();
            data.CollectedNodes = World.All(WorldFact.Collected);
            data.OpenedChests = World.All(WorldFact.ChestOpened);
            data.OpenDoors = World.All(WorldFact.DoorOpen);
            data.ExploredPlaces = World.All(WorldFact.Explored);
            Objects.WriteTo(data);
            Greetings.WriteTo(data);
            Clock.WriteTo(data);
            Weather.WriteTo(data);
            Locations.WriteTo(data);
            Tutorials.WriteTo(data);
            Life.WriteTo(data, Clock.Day);
            data.TrackedQuest = TrackedQuest;
        }

        /// <summary>Loads a save. Entries that no longer exist in the game are skipped instead of failing the load.</summary>
        public void ReadFrom(SaveData data)
        {
            World.Restore(WorldFact.Collected, data.CollectedNodes);
            World.Restore(WorldFact.ChestOpened, data.OpenedChests);
            World.Restore(WorldFact.DoorOpen, data.OpenDoors);
            World.Restore(WorldFact.Explored, data.ExploredPlaces);
            Objects.ReadFrom(data);
            Greetings.ReadFrom(data);
            Clock.ReadFrom(data);
            Weather.ReadFrom(data);
            Locations.ReadFrom(data);
            Tutorials.ReadFrom(data);
            Life.ReadFrom(data);
            TrackedQuest = data.TrackedQuest;

            Inventory.Clear();
            Equipment.Clear();
            foreach (SavedStack saved in data.Inventory ?? Array.Empty<SavedStack>())
                if (saved.Slot >= 0 && saved.Slot < Inventory.Slots.Count && TryLoad(saved, out InventoryStack stack)) Inventory.Restore(saved.Slot, stack);
            foreach (SavedStack saved in data.Equipment ?? Array.Empty<SavedStack>())
                if (Enum.IsDefined(typeof(EquipmentSlot), saved.Slot) && TryLoad(saved, out InventoryStack stack)) Equipment.Restore((EquipmentSlot)saved.Slot, stack);

            Quests.Restore((data.Quests ?? Array.Empty<SavedEntry>()).Select(q => new KeyValuePair<string, string>(q.Key, q.Value)));
            Inventory.NotifyRestored();
            Equipment.NotifyRestored();
        }

        private bool TryLoad(SavedStack saved, out InventoryStack stack)
        {
            stack = default;
            if (string.IsNullOrWhiteSpace(saved.Item) || saved.Quantity < 1) return false;
            var item = new ItemId(saved.Item);
            if (!_catalog.TryGet(item, out ItemDefinition definition)) return false;
            stack = definition.Slot.HasValue
                ? InventoryStack.Single(item, string.IsNullOrWhiteSpace(saved.Instance) ? Guid.NewGuid().ToString("N") : saved.Instance)
                : new InventoryStack(item, Math.Min(saved.Quantity, definition.MaxStack));
            return true;
        }

        private static SavedStack[] Save(IReadOnlyList<InventoryStack> stacks) =>
            Enumerable.Range(0, stacks.Count).Where(i => !stacks[i].IsEmpty)
                .Select(i => new SavedStack { Slot = i, Item = stacks[i].Item.Value, Quantity = stacks[i].Quantity, Instance = stacks[i].Instance }).ToArray();
    }
}
