using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Dialogue;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Quests;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aetherforge.Session
{
    [Serializable]
    public sealed class QuestEntry
    {
        public string Id, Place, RequiredItem, RewardItem;
        [Min(1)] public int RequiredQuantity = 1, RewardQuantity = 1;

        public QuestDefinition Build() => new QuestDefinition(Id, Place,
            new ItemAmount(new ItemId(RequiredItem), RequiredQuantity), new ItemAmount(new ItemId(RewardItem), RewardQuantity));
    }

    [Serializable]
    public sealed class DialogueChoiceEntry
    {
        public string TextKey, Next;
        public DialogueEffect Effect;
        public DialogueCondition Condition;
    }

    [Serializable]
    public sealed class DialogueNodeEntry
    {
        public string Id, TextKey;
        public DialogueChoiceEntry[] Choices = Array.Empty<DialogueChoiceEntry>();
    }

    /// <summary>Authored content shared by every scene.</summary>
    [CreateAssetMenu(menuName = "Aetherforge/Game Assets")]
    public sealed class GameAssets : ScriptableObject
    {
        public ItemCatalogAsset Items;
        public CharacterLibrary Characters;
        public TextTable French;
        public TextTable English;
        public SoundBank Sounds;
        public InputActionAsset Controls;
        public QuestEntry[] Quests = Array.Empty<QuestEntry>();
        public DialogueNodeEntry[] GuardianDialogue = Array.Empty<DialogueNodeEntry>();

        public IEnumerable<QuestDefinition> BuildQuests() => Quests.Select(q => q.Build());

        public DialogueGraph BuildGuardianDialogue() => new DialogueGraph(GuardianDialogue.Select(n =>
            new DialogueNode(n.Id, n.TextKey, n.Choices.Select(c => new DialogueChoice(c.TextKey, c.Next, c.Effect, c.Condition)).ToArray())));
    }
}
