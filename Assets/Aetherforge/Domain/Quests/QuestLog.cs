using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Quests
{
    public enum QuestStatus { Available, Active, ReadyToTurnIn, Completed }
    public enum QuestStep { Explore, Collect, Return, Done }
    public enum TurnInResult { Success, NotReady, InventoryFull }

    /// <summary>Explore a place, bring something back, receive a reward.</summary>
    public sealed class QuestDefinition
    {
        public QuestDefinition(string id, string place, ItemAmount required, ItemAmount reward)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(place)) throw new ArgumentException("A quest needs an identifier and a place.");
            Id = id;
            Place = place;
            Required = required;
            Reward = reward;
        }

        public string Id { get; }
        public string Place { get; }
        public ItemAmount Required { get; }
        public ItemAmount Reward { get; }
    }

    /// <summary>
    /// Stores only what cannot be deduced: accepted and completed quests. Progress is read from the
    /// inventory and the world, so resources found beforehand count and nothing can drift apart.
    /// </summary>
    public sealed class QuestLog
    {
        private readonly Dictionary<string, QuestDefinition> _definitions;
        private readonly InventoryState _inventory;
        private readonly WorldState _world;
        private readonly HashSet<string> _accepted = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _completed = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, QuestStep> _announced = new Dictionary<string, QuestStep>(StringComparer.Ordinal);

        public QuestLog(IEnumerable<QuestDefinition> definitions, InventoryState inventory, WorldState world)
        {
            _definitions = definitions.ToDictionary(d => d.Id, StringComparer.Ordinal);
            _inventory = inventory;
            _world = world;
            _inventory.Changed += Announce;
            _world.Changed += (_, _) => Announce();
            Remember();
        }

        /// <summary>Raised when a quest is accepted, advances, regresses or completes.</summary>
        public event Action<QuestDefinition> Changed;

        public IEnumerable<QuestDefinition> All => _definitions.Values;

        public QuestStatus StatusOf(string id)
        {
            Definition(id);
            if (_completed.Contains(id)) return QuestStatus.Completed;
            if (!_accepted.Contains(id)) return QuestStatus.Available;
            return StepOf(id) == QuestStep.Return ? QuestStatus.ReadyToTurnIn : QuestStatus.Active;
        }

        public QuestStep StepOf(string id)
        {
            QuestDefinition quest = Definition(id);
            if (_completed.Contains(id)) return QuestStep.Done;
            if (!_world.Has(WorldFact.Explored, quest.Place)) return QuestStep.Explore;
            return _inventory.QuantityOf(quest.Required.Item) < quest.Required.Quantity ? QuestStep.Collect : QuestStep.Return;
        }

        public bool Accept(string id)
        {
            QuestDefinition quest = Definition(id);
            if (_completed.Contains(id) || !_accepted.Add(id)) return false;
            Remember();
            Changed?.Invoke(quest);
            return true;
        }

        public TurnInResult TurnIn(string id)
        {
            QuestDefinition quest = Definition(id);
            if (StatusOf(id) != QuestStatus.ReadyToTurnIn) return TurnInResult.NotReady;
            // Completed before the exchange notifies its listeners, and withdrawn when the exchange is refused.
            _completed.Add(id);
            Remember();
            if (_inventory.Exchange(new[] { quest.Required }, new[] { quest.Reward }) != InventoryResult.Success)
            {
                _completed.Remove(id);
                Remember();
                return TurnInResult.InventoryFull;
            }
            Changed?.Invoke(quest);
            return TurnInResult.Success;
        }

        internal IEnumerable<KeyValuePair<string, string>> Saved =>
            _accepted.OrderBy(id => id, StringComparer.Ordinal).Select(id => new KeyValuePair<string, string>(id, _completed.Contains(id) ? "completed" : "accepted"));

        internal void Restore(IEnumerable<KeyValuePair<string, string>> saved)
        {
            _accepted.Clear();
            _completed.Clear();
            foreach (KeyValuePair<string, string> entry in saved)
            {
                if (entry.Key == null || !_definitions.ContainsKey(entry.Key)) continue;
                _accepted.Add(entry.Key);
                if (entry.Value == "completed") _completed.Add(entry.Key);
            }
            Remember();
        }

        private QuestDefinition Definition(string id) =>
            _definitions.TryGetValue(id, out QuestDefinition quest) ? quest : throw new ArgumentException("Unknown quest: " + id);

        private void Remember()
        {
            foreach (string id in _definitions.Keys) _announced[id] = StepOf(id);
        }

        private void Announce()
        {
            foreach (QuestDefinition quest in _definitions.Values)
            {
                QuestStep step = StepOf(quest.Id);
                if (step == _announced[quest.Id]) continue;
                _announced[quest.Id] = step;
                if (_accepted.Contains(quest.Id)) Changed?.Invoke(quest);
            }
        }
    }
}
