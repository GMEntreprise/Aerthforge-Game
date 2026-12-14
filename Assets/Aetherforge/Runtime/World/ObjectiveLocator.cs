using Aetherforge.Domain.Game;
using Aetherforge.Domain.Quests;
using Aetherforge.Interaction;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>The quest the HUD, the journal and the maps all follow: the one chosen in the journal, else the first active one.</summary>
    public static class QuestTracking
    {
        public static QuestDefinition Current(GameState state)
        {
            QuestDefinition first = null;
            foreach (QuestDefinition quest in state.Quests.All)
            {
                QuestStatus status = state.Quests.StatusOf(quest.Id);
                if (status != QuestStatus.Active && status != QuestStatus.ReadyToTurnIn) continue;
                if (quest.Id == state.TrackedQuest) return quest;
                first ??= quest;
            }
            return first;
        }
    }

    /// <summary>Where, in the world, the current step of a quest takes place: read by every presentation of the objective.</summary>
    public sealed class ObjectiveLocator : MonoBehaviour
    {
        [SerializeField] private Transform _arch;
        [SerializeField] private ResourcePickup _shard;
        [SerializeField] private BridgeGuardian _guardian;

        public Vector3? Where(GameState state)
        {
            QuestDefinition quest = QuestTracking.Current(state);
            if (quest == null) return null;
            switch (state.Quests.StepOf(quest.Id))
            {
                case QuestStep.Explore: return _arch.position;
                case QuestStep.Collect: return _shard != null && _shard.IsAvailable ? _shard.transform.position : _arch.position;
                case QuestStep.Return: return _guardian.transform.position;
                default: return null;
            }
        }
    }
}
