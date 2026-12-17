using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Stable identifiers of the appearance fields, shared by saves, content and views.</summary>
    public static class Looks
    {
        public const string Body = "body.type", Skin = "skin.tone", Marks = "skin.marks", Face = "face.shape", Brows = "face.brows", Beard = "face.beard",
            Hair = "hair.style", HairColour = "hair.colour", Eyes = "eyes.colour", Height = "shape.height", Build = "shape.build",
            Jaw = "face.jaw", Chin = "face.chin", NoseWidth = "face.nose_width", NoseLength = "face.nose_length", Cheeks = "face.cheeks", Lips = "face.lips",
            TorsoDye = "dye.torso",
            /// <summary>The realistic character worn (17/12): "aubin" or a rigged Tripo character of the catalogue.</summary>
            Model = "body.model",
            /// <summary>The weapon chosen to start with (17/12): "none" or an id of the StartingWeapons asset.</summary>
            Weapon = "start.weapon", LegsDye = "dye.legs", FeetDye = "dye.feet", ScarfDye = "dye.scarf", OutfitPrefix = "outfit.", None = "none", Original = "original";

        public static string OutfitOf(EquipmentSlot slot) => OutfitPrefix + slot.ToString().ToLowerInvariant();
        /// <summary>Clothes have an appearance field; the hand slots (weapons, 3.2 §4) do not.</summary>
        public static bool IsGarment(EquipmentSlot slot) => slot != EquipmentSlot.MainHand && slot != EquipmentSlot.OffHand;
    }

    public enum AppearanceControl { Cards, Swatches, Slider }

    [Serializable]
    public sealed class LookOption
    {
        public string Id;
        public string LabelKey;
        [ColorUsage(false)] public Color Colour = Color.white;
        /// <summary>A pre-rendered picture of the choice (models, weapons), shown in the grid instead of a text card.</summary>
        public Texture2D Thumbnail;
    }

    [Serializable]
    public sealed class LookField
    {
        public string Id;
        public string LabelKey;
        public AppearanceCategory Category;
        public AppearanceControl Control;
        public string Default;
        public LookOption[] Options = Array.Empty<LookOption>();
        public Vector3 Range;
    }

    [Serializable]
    public sealed class LookPreset
    {
        public string LabelKey;
        /// <summary>field=value pairs; everything else keeps its default.</summary>
        public string[] Values;
    }

    /// <summary>How one wearable item looks on a body.</summary>
    [Serializable]
    public sealed class Garment
    {
        public string ItemId;
        public EquipmentSlot Slot;
        public string[] Parts;
        /// <summary>Skin regions that this garment leaves uncovered.</summary>
        public string[] Reveals = Array.Empty<string>();
        /// <summary>Skin regions entirely covered by it.</summary>
        public string[] Hides = Array.Empty<string>();
        /// <summary>Skin regions its cut covers on the slight body only.</summary>
        public string[] HidesOnSlight = Array.Empty<string>();
        public Color Primary = Color.white;
        public Color Secondary = Color.white;
    }

    /// <summary>Everything the character creator offers. An option that is not here does not exist.</summary>
    [CreateAssetMenu(menuName = "Aetherforge/Character Library")]
    public sealed class CharacterLibrary : ScriptableObject
    {
        [SerializeField] private LookField[] _fields = Array.Empty<LookField>();
        [SerializeField] private LookPreset[] _presets = Array.Empty<LookPreset>();
        [SerializeField] private Garment[] _garments = Array.Empty<Garment>();

        private AppearanceSchema _schema;

        public IReadOnlyList<LookField> Fields => _fields;
        public IReadOnlyList<LookPreset> Presets => _presets;
        public IReadOnlyList<Garment> Garments => _garments;

        public AppearanceSchema Schema => _schema ??= new AppearanceSchema(_fields.Select(f => f.Control == AppearanceControl.Slider
            ? AppearanceField.Range(f.Id, f.Category, f.Range.x, f.Range.y, f.Range.z, float.Parse(f.Default, System.Globalization.CultureInfo.InvariantCulture))
            : AppearanceField.Choice(f.Id, f.Category, f.Default, f.Options.Select(o => o.Id).ToArray())));

        private void OnEnable() => _schema = null;

        public Color ColourOf(string field, string option)
        {
            foreach (LookField candidate in _fields)
                if (candidate.Id == field)
                    foreach (LookOption choice in candidate.Options)
                        if (choice.Id == option) return choice.Colour;
            throw new ArgumentException("No colour for " + field + " = " + option);
        }

        /// <summary>Null when an item has no visual: the character then simply goes without it.</summary>
        public Garment GarmentOf(ItemId item) => Array.Find(_garments, g => g.ItemId == item.Value);

        public Appearance Apply(LookPreset preset) => Schema.Create(preset.Values.Select(v => v.Split('='))
            .Select(pair => new KeyValuePair<string, string>(pair[0], pair[1])));
    }

    /// <summary>Resolved look of one character: who they are and what they wear.</summary>
    public sealed class CharacterLook
    {
        private readonly Dictionary<EquipmentSlot, ItemId> _worn = new Dictionary<EquipmentSlot, ItemId>();

        private CharacterLook(Appearance appearance) => Appearance = appearance;

        public Appearance Appearance { get; }
        public IEnumerable<ItemId> Worn => _worn.Values;
        public bool TryGet(EquipmentSlot slot, out ItemId item) => _worn.TryGetValue(slot, out item);

        /// <summary>Same character trying another item on, without touching the equipment.</summary>
        public CharacterLook Wearing(EquipmentSlot slot, ItemId item)
        {
            var look = new CharacterLook(Appearance);
            foreach (KeyValuePair<EquipmentSlot, ItemId> worn in _worn) look._worn[worn.Key] = worn.Value;
            look._worn[slot] = item;
            return look;
        }

        /// <summary>In the valley, clothes come from the equipment.</summary>
        public static CharacterLook Of(Appearance appearance, EquipmentState equipment)
        {
            var look = new CharacterLook(appearance);
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                if (!equipment[slot].IsEmpty) look._worn[slot] = equipment[slot].Item;
            return look;
        }

        /// <summary>In the creator, clothes are the starting outfit chosen in the draft.</summary>
        public static CharacterLook StartingOutfit(Appearance appearance)
        {
            var look = new CharacterLook(appearance);
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                if (!Looks.IsGarment(slot)) continue;
                string item = appearance[Looks.OutfitOf(slot)];
                if (item != Looks.None) look._worn[slot] = new ItemId(item);
            }
            return look;
        }
    }
}
