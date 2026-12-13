using System.Linq;
using Aetherforge.Domain.Game;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.Quests;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class QuestTests
    {
        private const string Whispers = "quest.whispers_of_the_arch", Arch = "place.ancient_arch";
        private static readonly ItemId Shard = new ItemId("resource.aether_shard");
        private static readonly ItemId Mist = new ItemId("equipment.scarf.brumeval");
        private ItemCatalog _catalog;
        private QuestDefinition[] _definitions;
        private GameState _game;

        [SetUp]
        public void SetUp()
        {
            _catalog = new ItemCatalog(new[]
            {
                new ItemDefinition(Shard, "n", "d", 99), new ItemDefinition(Mist, "n", "d", 1, EquipmentSlot.Scarf)
            });
            _definitions = new[] { new QuestDefinition(Whispers, Arch, new ItemAmount(Shard, 1), new ItemAmount(Mist, 1)) };
            _game = New();
        }

        private GameState New() => new GameState(_catalog, 2, _definitions);

        [Test]
        public void CanBeAcceptedOnce()
        {
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Available));
            Assert.That(_game.Quests.Accept(Whispers));
            Assert.That(_game.Quests.Accept(Whispers), Is.False);
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Active));
        }

        [Test]
        public void ProgressesThroughExplorationAndCollection()
        {
            _game.Quests.Accept(Whispers);
            _game.Explore(Arch);
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Active));
            _game.Inventory.Add(Shard, 1);
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.ReadyToTurnIn));
        }

        [Test]
        public void AnAlreadyOwnedShardCounts()
        {
            _game.Explore(Arch);
            _game.Inventory.Add(Shard, 1);
            _game.Quests.Accept(Whispers);
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.ReadyToTurnIn));
        }

        [Test]
        public void MissingResourcesPreventCompletion()
        {
            _game.Quests.Accept(Whispers);
            _game.Explore(Arch);
            Assert.That(_game.Quests.TurnIn(Whispers), Is.EqualTo(TurnInResult.NotReady));
            _game.Inventory.Add(Shard, 1);
            _game.Inventory.Remove(Shard, 1);
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Active));
        }

        [Test]
        public void CompletionTradesOneShardForOneScarfOnlyOnce()
        {
            _game.Quests.Accept(Whispers);
            _game.Explore(Arch);
            _game.Inventory.Add(Shard, 3);
            Assert.That(_game.Quests.TurnIn(Whispers), Is.EqualTo(TurnInResult.Success));
            Assert.That(_game.Quests.TurnIn(Whispers), Is.EqualTo(TurnInResult.NotReady));
            Assert.That(_game.Quests.Accept(Whispers), Is.False);
            Assert.That(_game.Inventory.QuantityOf(Shard), Is.EqualTo(2));
            Assert.That(_game.Inventory.QuantityOf(Mist), Is.EqualTo(1));
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Completed));
        }

        [Test]
        public void UndeliverableRewardChangesNothing()
        {
            _game.Quests.Accept(Whispers);
            _game.Explore(Arch);
            _game.Inventory.Add(Shard, 198);
            Assert.That(_game.Quests.TurnIn(Whispers), Is.EqualTo(TurnInResult.InventoryFull));
            Assert.That(_game.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.ReadyToTurnIn));
            Assert.That(_game.Inventory.QuantityOf(Shard), Is.EqualTo(198));
        }

        [Test]
        public void ObjectivesReportTheirOwnProgress()
        {
            _game.Quests.Accept(Whispers);
            Assert.That(_game.Quests.StepOf(Whispers), Is.EqualTo(QuestStep.Explore));
            _game.Explore(Arch);
            Assert.That(_game.Quests.StepOf(Whispers), Is.EqualTo(QuestStep.Collect));
            _game.Inventory.Add(Shard, 1);
            Assert.That(_game.Quests.StepOf(Whispers), Is.EqualTo(QuestStep.Return));
        }

        [Test]
        public void SavingAndRestoringPreservesTheWholeGame()
        {
            _game.Quests.Accept(Whispers);
            _game.Explore(Arch);
            _game.Inventory.Add(Shard, 2);
            _game.Quests.TurnIn(Whispers);
            _game.Equipment.Equip(_game.Inventory.Slots.ToList().FindIndex(s => s.Item.Equals(Mist)));
            _game.World.Set(WorldFact.Collected, "node.1");
            _game.World.Set(WorldFact.DoorOpen, "door.1");
            var data = new SaveData();
            _game.WriteTo(data);

            GameState restored = New();
            restored.ReadFrom(data);
            Assert.That(restored.Quests.StatusOf(Whispers), Is.EqualTo(QuestStatus.Completed));
            Assert.That(restored.Inventory.QuantityOf(Shard), Is.EqualTo(1));
            Assert.That(restored.Equipment[EquipmentSlot.Scarf].Instance, Is.EqualTo(_game.Equipment[EquipmentSlot.Scarf].Instance));
            Assert.That(restored.World.Has(WorldFact.Collected, "node.1"));
            Assert.That(restored.World.Has(WorldFact.DoorOpen, "door.1"));
            Assert.That(restored.World.Has(WorldFact.Explored, Arch));
            Assert.That(restored.Quests.Accept(Whispers), Is.False);
        }

        [Test]
        public void UnknownItemsInASaveAreSkippedNotFatal()
        {
            var data = new SaveData
            {
                Inventory = new[] { new SavedStack { Slot = 0, Item = "item.removed", Quantity = 4 }, new SavedStack { Slot = 1, Item = Shard.Value, Quantity = 400 }, new SavedStack { Slot = 77, Item = Shard.Value, Quantity = 1 } },
                Equipment = new[] { new SavedStack { Slot = (int)EquipmentSlot.Head, Item = Mist.Value, Quantity = 1, Instance = "x" } }
            };
            _game.ReadFrom(data);
            Assert.That(_game.Inventory.Slots[0].IsEmpty);
            Assert.That(_game.Inventory.QuantityOf(Shard), Is.EqualTo(99), "A stack never exceeds its definition");
            Assert.That(_game.Equipment[EquipmentSlot.Head].IsEmpty);
        }
    }
}
