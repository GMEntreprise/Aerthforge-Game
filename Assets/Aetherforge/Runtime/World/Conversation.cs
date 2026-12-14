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
    /// <summary>
    /// Runs a conversation: the authored one with the guardian, whose effects go to the quest log, or the everyday
    /// one with a resident. The camera frames the speaker and is given back at the end, however it ends.
    /// </summary>
    public sealed class Conversation : MonoBehaviour
    {
        private const string Quest = "quest.whispers_of_the_arch";

        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private GameFlow _flow;

        [SerializeField] private PlayerCameraController _camera;

        private DialogueRunner _guardian;
        private ISpeaker _speaker;

        public event Action<ISpeaker> Started;
        public event Action<DialogueNode> NodeEntered;
        public event Action Ended;

        /// <summary>Text key of the reason why an effect was refused.</summary>
        public event Action<string> Refused;

        /// <summary>The conversation in progress, or the last one.</summary>
        public DialogueRunner Runner { get; private set; }
        public ISpeaker Speaker => _speaker;

        private static QuestLog Quests => GameContext.Current.State.Quests;

        private void Awake() => _guardian = new DialogueRunner(GameContext.Current.Assets.BuildGuardianDialogue(), IsMet, Apply);

        private void OnEnable()
        {
            _interactor.Completed += OnInteraction;
            _flow.ModeChanged += OnModeChanged;
        }

        private void OnDisable()
        {
            _interactor.Completed -= OnInteraction;
            _flow.ModeChanged -= OnModeChanged;
            Use(null);
        }

        private void OnInteraction(IInteractable target, InteractionReport report)
        {
            switch (target)
            {
                case BridgeGuardian guardian:
                    Begin(guardian, _guardian, Opening());
                    break;
                case VillageResident resident:
                    Begin(resident, new DialogueRunner(ResidentDialogue.Build(resident.Id), _ => true, _ => true), ResidentDialogue.Opening);
                    break;
            }
        }

        private void Begin(ISpeaker speaker, DialogueRunner runner, string opening)
        {
            if (!_flow.Enter(GameMode.Dialogue))
            {
                speaker.EndDialogue();
                return;
            }
            _speaker = speaker;
            Use(runner);
            _camera.Frame(speaker.transform);
            Started?.Invoke(speaker);
            runner.Start(opening);
        }

        private void Use(DialogueRunner runner)
        {
            if (Runner != null)
            {
                Runner.NodeEntered -= OnNode;
                Runner.Ended -= OnEnded;
            }
            if (runner == null) return;
            Runner = runner;
            Runner.NodeEntered += OnNode;
            Runner.Ended += OnEnded;
        }

        private void OnNode(DialogueNode node) => NodeEntered?.Invoke(node);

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
            if (previous == GameMode.Dialogue) Runner?.Cancel();
        }

        private void OnEnded()
        {
            _speaker?.EndDialogue();
            _speaker = null;
            _camera.Frame(null);
            Ended?.Invoke();
            if (_flow.Mode == GameMode.Dialogue) _flow.Back();
        }
    }
}
