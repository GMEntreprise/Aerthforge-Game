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
using Aetherforge.Domain.World;
using Aetherforge.Domain.Activities;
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
    [Serializable]
    public sealed class PlaceEntry
    {
        public string Id, Region;
        public float X, Z, Radius;
        public PlaceKind Kind;
        public bool Hidden;

        public PlaceDefinition Build() => new PlaceDefinition(Id, Region, X, Z, Radius, Kind, Hidden);
    }

    [Serializable]
    public sealed class FishEntry
    {
        public string Item;
        public FishRarity Rarity;
        public Waters Waters;
        public int FromHour = -1, ToHour = -1;
        public float Strength = 0.5f;

        public FishDefinition Build() => new FishDefinition(new Domain.Inventory.ItemId(Item), Rarity, Waters, FromHour, ToHour, null, Strength);
    }

    public sealed class GameAssets : ScriptableObject
    {
        public ItemCatalogAsset Items;
        public CharacterLibrary Characters;
        public TextTable French;
        public TextTable English;
        public TextTable Spanish;
        public SoundBank Sounds;
        public InputActionAsset Controls;
        public QuestEntry[] Quests = Array.Empty<QuestEntry>();
        public DialogueNodeEntry[] GuardianDialogue = Array.Empty<DialogueNodeEntry>();
        /// <summary>Named places of the valley, for discovery, the HUD and the maps.</summary>
        public PlaceEntry[] Places = Array.Empty<PlaceEntry>();
        /// <summary>Top-down picture of the valley, baked from the scene, and the square of ground it covers.</summary>
        public Texture2D Map;
        public float MapMinX = -95f, MapMinZ = -95f, MapSize = 190f;
        public FishEntry[] Fish = Array.Empty<FishEntry>();

        public MapProjection BuildProjection() => new MapProjection(MapMinX, MapMinZ, MapSize);
        public FishTable BuildFish() => new FishTable(Fish.Select(f => f.Build()));

        public IEnumerable<QuestDefinition> BuildQuests() => Quests.Select(q => q.Build());

        public DialogueGraph BuildGuardianDialogue() => new DialogueGraph(GuardianDialogue.Select(n =>
            new DialogueNode(n.Id, n.TextKey, n.Choices.Select(c => new DialogueChoice(c.TextKey, c.Next, c.Effect, c.Condition)).ToArray())));
    }
}
