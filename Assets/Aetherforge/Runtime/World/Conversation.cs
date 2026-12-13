using System;
using Aetherforge.CameraRig;
using Aetherforge.Domain.Dialogue;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Quests;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>Runs the authored dialogue with the guardian and applies its effects to the quest log.</summary>
    public sealed class Conversation : MonoBehaviour
    {
        private const string Quest = "quest.whispers_of_the_arch";

        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private GameFlow _flow;

        [SerializeField] private PlayerCameraController _camera;

        private BridgeGuardian _speaker;

        public event Action<BridgeGuardian> Started;

        /// <summary>Text key of the reason why an effect was refused.</summary>
        public event Action<string> Refused;

        public DialogueRunner Runner { get; private set; }

        private static QuestLog Quests => GameContext.Current.State.Quests;

        private void Awake() => Runner = new DialogueRunner(GameContext.Current.Assets.BuildGuardianDialogue(), IsMet, Apply);

        private void OnEnable()
        {
            _interactor.Completed += OnInteraction;
            _flow.ModeChanged += OnModeChanged;
            Runner.Ended += OnEnded;
        }

        private void OnDisable()
        {
            _interactor.Completed -= OnInteraction;
            _flow.ModeChanged -= OnModeChanged;
            Runner.Ended -= OnEnded;
        }

        private void OnInteraction(IInteractable target, InteractionReport report)
        {
            if (!(target is BridgeGuardian guardian)) return;
            _speaker = guardian;
            if (!_flow.Enter(GameMode.Dialogue))
            {
                guardian.EndDialogue();
                return;
            }
            _camera.Frame(guardian.transform);
            Started?.Invoke(guardian);
            Runner.Start(Opening());
        }

        private static string Opening()
        {
            switch (Quests.StatusOf(Quest))
            {
                case QuestStatus.Available: return "intro";
                case QuestStatus.Active: return "active";
                case QuestStatus.ReadyToTurnIn: return "ready";
                default: return "after";
            }
        }

        private static bool IsMet(DialogueCondition condition)
        {
            QuestStatus status = Quests.StatusOf(Quest);
            switch (condition)
            {
                case DialogueCondition.QuestAvailable: return status == QuestStatus.Available;
                case DialogueCondition.QuestActive: return status == QuestStatus.Active;
                case DialogueCondition.QuestReady: return status == QuestStatus.ReadyToTurnIn;
                case DialogueCondition.QuestCompleted: return status == QuestStatus.Completed;
                default: return true;
            }
        }

        private bool Apply(DialogueEffect effect)
        {
            if (effect == DialogueEffect.AcceptQuest) return Quests.Accept(Quest);
            TurnInResult result = Quests.TurnIn(Quest);
            if (result == TurnInResult.InventoryFull) Refused?.Invoke("inventory.full");
            return result == TurnInResult.Success;
        }

        private void OnModeChanged(GameMode previous, GameMode mode)
        {
            if (previous == GameMode.Dialogue) Runner.Cancel();
        }

        private void OnEnded()
        {
            _speaker.EndDialogue();
            _camera.Frame(null);
            if (_flow.Mode == GameMode.Dialogue) _flow.Back();
        }
    }
}
