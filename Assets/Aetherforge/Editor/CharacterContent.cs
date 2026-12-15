using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Inventory;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Authored appearance options and wearable items. Texts of the options are registered at the same time.</summary>
    internal static class CharacterContent
    {
        public const string Library = Paths.Settings + "/CharacterLibrary.asset";

        /// <summary>Elwen: her own face, colours and outfit, made from the same parts as the player.</summary>
        public static readonly string[] Elwen =
        {
            "body.type=slight", "skin.tone=honey", "skin.marks=freckles", "face.shape=slender", "face.brows=thin", "hair.style=ponytail", "hair.colour=auburn", "eyes.colour=green",
            "shape.height=0.98", "outfit.torso=equipment.torso.artisan", "outfit.legs=equipment.legs.apprentice", "outfit.feet=equipment.feet.artisan", "outfit.hands=equipment.hands.artisan",
            "outfit.scarf=none", "dye.torso=teal", "dye.legs=slate"
        };

        public sealed class Item
        {
            public string Id, Icon, French, English, FrenchText, EnglishText, FrenchLore, EnglishLore;
            public EquipmentSlot Slot;
            public Rarity Rarity;
            public string[] Parts, Reveals = { }, Hides = { }, HidesOnSlight = { };
            public string Primary, Secondary;
        }

        public static readonly Item[] Items =
        {
            new Item { Id = "equipment.torso.apprentice", Slot = EquipmentSlot.Torso, Parts = new[] { "Apprentice_Torso" }, Icon = "Apprentice_Torso", Primary = "#5278A2", Secondary = "#805E43",
                French = "Tunique de l'apprenti", English = "Apprentice's tunic", FrenchText = "Une tunique bleue, solide et bien coupée.", EnglishText = "A sturdy, well-cut blue tunic.",
                FrenchLore = "Le bleu de Béthel se tire d'une fleur qui ne pousse qu'au bord du ruisseau. On l'offre à ceux qui commencent leur apprentissage.", EnglishLore = "Bethel blue comes from a flower that only grows by the stream. It is given to those who begin their apprenticeship." },
            new Item { Id = "equipment.torso.artisan", Slot = EquipmentSlot.Torso, Parts = new[] { "Artisan_Torso" }, Reveals = new[] { "Skin_Chest", "Skin_Forearms" }, HidesOnSlight = new[] { "Skin_Chest" }, Icon = "Artisan_Torso", Primary = "#C1B58F", Secondary = "#7F5228",
                French = "Chemise de l'artisan", English = "Artisan's shirt", FrenchText = "Une chemise de lin légère, aux manches retroussées.", EnglishText = "A light linen shirt with rolled sleeves.",
                FrenchLore = "Dans les ateliers du village, on reconnaît les bonnes chemises à leurs reprises.", EnglishLore = "In the village workshops, a good shirt is known by its mending." },
            new Item { Id = "equipment.legs.apprentice", Slot = EquipmentSlot.Legs, Parts = new[] { "Apprentice_Legs" }, Icon = "Apprentice_Legs", Primary = "#806650", Secondary = "#806650",
                French = "Pantalon de l'apprenti", English = "Apprentice's trousers", FrenchText = "Un pantalon souple, fait pour les longues marches.", EnglishText = "Supple trousers made for long walks.",
                FrenchLore = "Les genoux sont renforcés : les apprentis passent beaucoup de temps à observer le sol.", EnglishLore = "The knees are reinforced: apprentices spend a lot of time studying the ground." },
            new Item { Id = "equipment.legs.artisan", Slot = EquipmentSlot.Legs, Parts = new[] { "Artisan_Legs" }, Icon = "Artisan_Legs", Primary = "#C1B58F", Secondary = "#D8C39A",
                French = "Pantalon de toile", English = "Canvas trousers", FrenchText = "Une toile ample et confortable.", EnglishText = "Loose, comfortable canvas.",
                FrenchLore = "Tissé par la maison près du pont, avec une poche intérieure pour les petits outils.", EnglishLore = "Woven by the house near the bridge, with an inner pocket for small tools." },
            new Item { Id = "equipment.feet.apprentice", Slot = EquipmentSlot.Feet, Parts = new[] { "Apprentice_Feet" }, Icon = "Apprentice_Feet", Primary = "#5278A2", Secondary = "#77553C",
                French = "Bottes de l'apprenti", English = "Apprentice's boots", FrenchText = "De bonnes bottes de cuir à revers.", EnglishText = "Good leather boots with a turned cuff.",
                FrenchLore = "Le cuir garde la marque de chaque chemin. Celles-ci en attendent encore beaucoup.", EnglishLore = "The leather keeps the mark of every path. This pair is still waiting for many." },
            new Item { Id = "equipment.feet.artisan", Slot = EquipmentSlot.Feet, Parts = new[] { "Artisan_Feet" }, Icon = "Artisan_Feet", Primary = "#C1B58F", Secondary = "#7F5228",
                French = "Bottines d'atelier", English = "Workshop shoes", FrenchText = "Des bottines basses, faciles à enfiler.", EnglishText = "Low shoes, easy to slip on.",
                FrenchLore = "La semelle ne glisse pas sur la pierre mouillée de la fontaine.", EnglishLore = "The sole does not slip on the wet stones of the fountain." },
            new Item { Id = "equipment.hands.artisan", Slot = EquipmentSlot.Hands, Parts = new[] { "Gloves" }, Hides = new[] { "Skin_Hands", "Skin_Forearms" }, Icon = "Gloves", Primary = "#5491FF", Secondary = "#9B6C42",
                French = "Gants de l'artisan", English = "Artisan's gloves", FrenchText = "Des gants de cuir à boucles, usés juste ce qu'il faut.", EnglishText = "Buckled leather gloves, worn just enough.",
                FrenchLore = "Une initiale est gravée à l'intérieur du poignet gauche. Elle est devenue illisible.", EnglishLore = "An initial is engraved inside the left wrist. It can no longer be read." },
            new Item { Id = "equipment.hands.mitts", Slot = EquipmentSlot.Hands, Parts = new[] { "Gloves_Mitts" }, Hides = new[] { "Skin_Hands" }, Icon = "Gloves", Primary = "#5491FF", Secondary = "#7A5232",
                French = "Mitaines de cuir", English = "Leather mitts", FrenchText = "Des mitaines souples qui laissent les poignets libres.", EnglishText = "Supple mitts that leave the wrists free.",
                FrenchLore = "Taillées dans les chutes des gants de l'atelier.", EnglishLore = "Cut from the offcuts of the workshop gloves." },
            new Item { Id = "equipment.hands.bracers", Slot = EquipmentSlot.Hands, Parts = new[] { "Gloves_Bracers" }, Hides = new[] { "Skin_Forearms" }, Icon = "Gloves", Primary = "#5491FF", Secondary = "#6B4A2E",
                French = "Brassards de voyage", English = "Travel bracers", FrenchText = "Des brassards lacés qui protègent les avant-bras.", EnglishText = "Laced bracers that guard the forearms.",
                FrenchLore = "Les passeurs du col les portent pour écarter les ronces.", EnglishLore = "The pass guides wear them to push brambles aside." },
            new Item { Id = "equipment.head.hood", Slot = EquipmentSlot.Head, Parts = new[] { "Hood" }, Icon = "Hood", Primary = "#5491FF", Secondary = "#9B6C42",
                French = "Capuche de voyage", English = "Travelling hood", FrenchText = "Elle protège du vent et de la brume du matin.", EnglishText = "It keeps out the wind and the morning mist.",
                FrenchLore = "Les anciens disent que la brume de la vallée parle à ceux qui gardent la tête couverte.", EnglishLore = "The elders say the valley mist speaks to those who keep their head covered." },
            new Item { Id = "equipment.scarf.traveler", Slot = EquipmentSlot.Scarf, Parts = new[] { "Scarf_Traveler" }, Icon = "Scarf_Traveler", Primary = "#A6653D", Secondary = "#A6653D",
                French = "Écharpe du voyageur", English = "Traveller's scarf", FrenchText = "Une longue écharpe de laine rousse.", EnglishText = "A long russet wool scarf.",
                FrenchLore = "Elle a traversé plus de cols que son propriétaire.", EnglishLore = "It has crossed more mountain passes than its owner." },
            new Item { Id = "equipment.scarf.brumeval", Slot = EquipmentSlot.Scarf, Parts = new[] { "Scarf_Brumeval" }, Icon = "Scarf_Brumeval", Primary = "#3E6FB8", Secondary = "#3E6FB8", Rarity = Rarity.Rare,
                French = "Écharpe de Béthel", English = "Scarf of Bethel", FrenchText = "Une écharpe bleue bordée de fil d'or, offerte par Elwen.", EnglishText = "A blue scarf edged with gold thread, given by Elwen.",
                FrenchLore = "Le motif reprend les runes de la vieille arche. Près des pierres, le fil semble tiédir.", EnglishLore = "The pattern follows the runes of the old arch. Near the stones, the thread seems to warm." },
            new Item { Id = "equipment.back.satchel", Slot = EquipmentSlot.Back, Parts = new[] { "Satchel" }, Icon = "Satchel", Primary = "#7A4F31", Secondary = "#7A4F31", Rarity = Rarity.Uncommon,
                French = "Sac de voyage", English = "Travel satchel", FrenchText = "Un sac de cuir porté sur la hanche.", EnglishText = "A leather bag worn at the hip.",
                FrenchLore = "Il reste dans le fond une carte pliée en huit, trop usée pour être lue.", EnglishLore = "A map folded in eight lies at the bottom, too worn to be read." }
        };

        private static readonly (string id, string fr, string en, string hex)[] Skins =
        {
            ("porcelain", "Porcelaine", "Porcelain", "#E0B79C"), ("ivory", "Ivoire", "Ivory", "#D3A585"), ("rose", "Rosé", "Rose", "#C99079"), ("sand", "Sable", "Sand", "#BE8F6A"),
            ("wheat", "Blé", "Wheat", "#A97652"), ("honey", "Miel", "Honey", "#A66E42"), ("olive", "Olive", "Olive", "#93704A"), ("amber", "Ambre", "Amber", "#8F5A35"),
            ("copper", "Cuivre", "Copper", "#7E4A2E"), ("chestnut", "Châtaigne", "Chestnut", "#6B4029"), ("cocoa", "Cacao", "Cocoa", "#573321"), ("umber", "Terre d'ombre", "Umber", "#46291C"),
            ("ebony", "Ébène", "Ebony", "#352019"), ("night", "Nuit", "Night", "#271815")
        };

        private static readonly (string id, string fr, string en, string hex)[] Hairs =
        {
            ("ink", "Encre", "Ink", "#221E22"), ("brown", "Brun", "Brown", "#4A3023"), ("chestnut", "Châtain", "Chestnut", "#6B4630"), ("hazel", "Noisette", "Hazel", "#8A6242"),
            ("auburn", "Auburn", "Auburn", "#7C3A22"), ("copper", "Cuivré", "Copper", "#B0582C"), ("honey", "Miel", "Honey", "#B98A4E"), ("wheat", "Blé", "Wheat", "#D6B57C"),
            ("ash", "Cendré", "Ash", "#8D857C"), ("silver", "Argent", "Silver", "#C9CCD2"), ("mist", "Brume bleue", "Blue mist", "#5E7C9E"), ("moss", "Mousse", "Moss", "#5F7350")
        };

        private static readonly (string id, string fr, string en, string hex)[] Irises =
        {
            ("brown", "Brun", "Brown", "#8A5022"), ("hazel", "Noisette", "Hazel", "#A97A3A"), ("amber", "Ambre", "Amber", "#D6912B"), ("green", "Vert", "Green", "#5F9A55"), ("sage", "Sauge", "Sage", "#8FA77C"),
            ("blue", "Bleu", "Blue", "#4F8FCB"), ("ice", "Glacier", "Glacier", "#A5CBE0"), ("grey", "Gris", "Grey", "#8C98A3"), ("violet", "Violet", "Violet", "#8C6FC0"), ("aether", "Aether", "Aether", "#4FD0D8")
        };

        private static readonly (string id, string fr, string en, string hex)[] Dyes =
        {
            ("original", "D'origine", "Original", "#FFFFFF"), ("midnight", "Nuit", "Midnight", "#4C63A8"), ("teal", "Sarcelle", "Teal", "#4FA8A2"), ("forest", "Forêt", "Forest", "#6FA35C"), ("moss", "Mousse", "Moss", "#A3A358"),
            ("ochre", "Ocre", "Ochre", "#E0A040"), ("rust", "Rouille", "Rust", "#CC6A3C"), ("burgundy", "Bordeaux", "Burgundy", "#B0414E"), ("plum", "Prune", "Plum", "#96689E"), ("slate", "Ardoise", "Slate", "#8794A8"), ("ivory", "Ivoire", "Ivory", "#EFE2C8")
        };

        private static readonly (string id, string fr, string en, string hex)[] Leathers =
        {
            ("original", "D'origine", "Original", "#FFFFFF"), ("tan", "Fauve", "Tan", "#BE8A55"), ("chestnut", "Châtaigne", "Chestnut", "#8A5233"), ("dark", "Brun foncé", "Dark brown", "#5C4030"), ("black", "Noir", "Black", "#45414A"),
            ("grey", "Gris", "Grey", "#948E88"), ("red", "Cerise", "Cherry", "#9A4438"), ("green", "Vert de gris", "Verdigris", "#6C8468")
        };

        private static readonly (string key, string fr, string en, string[] values)[] Presets =
        {
            ("preset.brumeval", "Apprenti de Béthel", "Apprentice of Bethel", new string[0]),
            ("preset.workshop", "Mains d'atelier", "Workshop hands", new[] { "body.type=slight", "skin.tone=copper", "face.shape=soft", "hair.style=buns", "hair.colour=ink", "eyes.colour=hazel", "outfit.torso=equipment.torso.artisan",
                "outfit.legs=equipment.legs.artisan", "outfit.feet=equipment.feet.artisan", "outfit.hands=equipment.hands.artisan", "outfit.scarf=none", "dye.legs=slate" }),
            ("preset.autumn", "Sentier d'automne", "Autumn path", new[] { "body.type=slight", "skin.tone=rose", "skin.marks=freckles", "face.shape=natural", "hair.style=long", "hair.colour=copper", "eyes.colour=green",
                "dye.torso=forest", "dye.scarf=ochre", "outfit.back=equipment.back.satchel" }),
            ("preset.watch", "Veille de nuit", "Night watch", new[] { "skin.tone=ebony", "face.shape=angular", "face.beard=full", "hair.style=shaved", "hair.colour=ink", "eyes.colour=amber", "shape.height=1.03", "shape.build=0.6",
                "outfit.head=equipment.head.hood", "outfit.hands=equipment.hands.artisan", "dye.torso=slate", "dye.scarf=burgundy", "dye.feet=black" }),
            ("preset.herbs", "Cueillette", "Herb gatherer", new[] { "skin.tone=olive", "face.shape=slender", "hair.style=curly", "hair.colour=brown", "eyes.colour=sage", "shape.height=0.98", "outfit.torso=equipment.torso.artisan",
                "dye.torso=moss", "dye.scarf=ivory", "outfit.back=equipment.back.satchel" })
        };

        public static void Create(List<(string key, string fr, string en)> texts)
        {
            CharacterLibrary library = Paths.LoadOrCreate(Library, ScriptableObject.CreateInstance<CharacterLibrary>);
            LookField[] fields = Fields(texts).ToArray();
            LookPreset[] presets = Presets.Select(p => { texts.Add((p.key, p.fr, p.en)); return new LookPreset { LabelKey = p.key, Values = p.values }; }).ToArray();
            Garment[] garments = Items.Select(i => new Garment
            {
                ItemId = i.Id, Slot = i.Slot, Parts = i.Parts, Reveals = i.Reveals, Hides = i.Hides, HidesOnSlight = i.HidesOnSlight, Primary = MaterialLibrary.Hex(i.Primary), Secondary = MaterialLibrary.Hex(i.Secondary)
            }).ToArray();
            Set(library, "_fields", fields);
            Set(library, "_presets", presets);
            Set(library, "_garments", garments);
            EditorUtility.SetDirty(library);
        }

        private static void Set(CharacterLibrary library, string field, object value) =>
            typeof(CharacterLibrary).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(library, value);

        private static IEnumerable<LookField> Fields(List<(string, string, string)> texts)
        {
            LookField Field(string id, string fr, string en, AppearanceCategory category, AppearanceControl control, string fallback, IEnumerable<(string id, string fr, string en, string hex)> options)
            {
                texts.Add((id, fr, en));
                return new LookField
                {
                    Id = id, LabelKey = id, Category = category, Control = control, Default = fallback,
                    Options = options.Select(o =>
                    {
                        string key = id + "." + o.id;
                        texts.Add((key, o.fr, o.en));
                        return new LookOption { Id = o.id, LabelKey = key, Colour = MaterialLibrary.Hex(o.hex) };
                    }).ToArray()
                };
            }
            LookField Cards(string id, string fr, string en, AppearanceCategory category, string fallback, params (string id, string fr, string en)[] options) =>
                Field(id, fr, en, category, AppearanceControl.Cards, fallback, options.Select(o => (o.id, o.fr, o.en, "#FFFFFF")));
            LookField Slider(string id, string fr, string en, AppearanceCategory category, Vector3 range, float fallback)
            {
                texts.Add((id, fr, en));
                return new LookField { Id = id, LabelKey = id, Category = category, Control = AppearanceControl.Slider, Range = range, Default = fallback.ToString("0.###", CultureInfo.InvariantCulture) };
            }
            LookField Outfit(EquipmentSlot slot, string fr, string en, AppearanceCategory category, string fallback)
            {
                bool optional = slot != EquipmentSlot.Torso && slot != EquipmentSlot.Legs;
                string id = Looks.OutfitOf(slot);
                texts.Add((id, fr, en));
                // The reward of the first quest is not offered as a starting piece.
                IEnumerable<LookOption> options = Items.Where(i => i.Slot == slot && i.Id != "equipment.scarf.brumeval").Select(i => new LookOption { Id = i.Id, LabelKey = i.Id });
                if (optional) options = options.Append(new LookOption { Id = Looks.None, LabelKey = "option.none" });
                return new LookField { Id = id, LabelKey = id, Category = category, Control = AppearanceControl.Cards, Default = fallback, Options = options.ToArray() };
            }

            yield return Field(Looks.Skin, "Teint", "Skin tone", AppearanceCategory.Skin, AppearanceControl.Swatches, "wheat", Skins);
            yield return Field(Looks.Marks, "Marques", "Marks", AppearanceCategory.Skin, AppearanceControl.Cards, Looks.None, new[]
            {
                (Looks.None, "Aucune", "None", "#FFFFFF"), ("freckles", "Taches de rousseur", "Freckles", "#8A4A2A"), ("scar", "Cicatrice", "Scar", "#C98A78"), ("star", "Étoile", "Star", "#E8D28A"), ("stripes", "Traits d'Aether", "Aether lines", "#4FA6C8")
            });
            yield return Cards(Looks.Face, "Forme du visage", "Face shape", AppearanceCategory.Face, "natural", ("natural", "Naturel", "Natural"), ("soft", "Doux", "Soft"), ("angular", "Anguleux", "Angular"), ("slender", "Fin", "Slender"), ("broad", "Large", "Broad"), ("marked", "Marqué", "Marked"));
            yield return Cards(Looks.Brows, "Sourcils", "Eyebrows", AppearanceCategory.Face, "natural", ("natural", "Naturels", "Natural"), ("thick", "Épais", "Thick"), ("thin", "Fins", "Thin"),
                ("arched", "Arqués", "Arched"), ("straight", "Droits", "Straight"));
            // Proportions of the face, sculpted as blend shapes; 0 is the chosen face shape unchanged.
            yield return Slider(Looks.Jaw, "Largeur de la mâchoire", "Jaw width", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Slider(Looks.Chin, "Menton", "Chin", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Slider(Looks.Cheeks, "Pommettes", "Cheekbones", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Slider(Looks.NoseWidth, "Largeur du nez", "Nose width", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Slider(Looks.NoseLength, "Longueur du nez", "Nose length", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Slider(Looks.Lips, "Lèvres", "Lips", AppearanceCategory.Face, new Vector3(-1f, 1f, 0.05f), 0f);
            yield return Cards(Looks.Beard, "Barbe", "Beard", AppearanceCategory.Face, Looks.None, (Looks.None, "Aucune", "None"), ("full", "Courte", "Short"),
                ("goatee", "Bouc", "Goatee"), ("moustache", "Moustache", "Moustache"), ("stubble", "Barbe naissante", "Stubble"));
            yield return Cards(Looks.Hair, "Coiffure", "Hairstyle", AppearanceCategory.Hair, "short", ("short", "Courte", "Short"), ("medium", "Mi-longue", "Medium"), ("wavy", "Ondulée", "Wavy"), ("curly", "Bouclée", "Curly"), ("long", "Longue", "Long"),
                ("ponytail", "Queue de cheval", "Ponytail"), ("buns", "Chignons", "Buns"), ("shaved", "Rasée", "Shaved"), ("bald", "Sans cheveux", "Bald"));
            yield return Field(Looks.HairColour, "Couleur", "Colour", AppearanceCategory.Hair, AppearanceControl.Swatches, "chestnut", Hairs);
            yield return Field(Looks.Eyes, "Iris", "Iris", AppearanceCategory.Eyes, AppearanceControl.Swatches, "brown", Irises);
            yield return Cards(Looks.Body, "Morphologie", "Body", AppearanceCategory.Silhouette, "broad", ("broad", "Carrure large", "Broad frame"), ("slight", "Carrure fine", "Slight frame"));
            yield return Slider(Looks.Height, "Taille", "Height", AppearanceCategory.Silhouette, new Vector3(0.95f, 1.05f, 0.01f), 1f);
            yield return Slider(Looks.Build, "Corpulence", "Build", AppearanceCategory.Silhouette, new Vector3(0f, 1f, 0.05f), 0f);
            yield return Outfit(EquipmentSlot.Torso, "Haut", "Top", AppearanceCategory.Outfit, "equipment.torso.apprentice");
            yield return Field(Looks.TorsoDye, "Teinture du haut", "Top dye", AppearanceCategory.Outfit, AppearanceControl.Swatches, Looks.Original, Dyes);
            yield return Outfit(EquipmentSlot.Legs, "Bas", "Bottom", AppearanceCategory.Outfit, "equipment.legs.apprentice");
            yield return Field(Looks.LegsDye, "Teinture du bas", "Bottom dye", AppearanceCategory.Outfit, AppearanceControl.Swatches, Looks.Original, Dyes);
            yield return Outfit(EquipmentSlot.Feet, "Bottes", "Boots", AppearanceCategory.Outfit, "equipment.feet.apprentice");
            yield return Field(Looks.FeetDye, "Teinte des cuirs", "Leather colour", AppearanceCategory.Outfit, AppearanceControl.Swatches, Looks.Original, Leathers);
            yield return Outfit(EquipmentSlot.Scarf, "Écharpe", "Scarf", AppearanceCategory.Accessories, "equipment.scarf.traveler");
            yield return Field(Looks.ScarfDye, "Teinture de l'écharpe", "Scarf dye", AppearanceCategory.Accessories, AppearanceControl.Swatches, Looks.Original, Dyes);
            yield return Outfit(EquipmentSlot.Hands, "Gants", "Gloves", AppearanceCategory.Accessories, Looks.None);
            yield return Outfit(EquipmentSlot.Head, "Coiffe", "Headwear", AppearanceCategory.Accessories, Looks.None);
            yield return Outfit(EquipmentSlot.Back, "Sac", "Bag", AppearanceCategory.Accessories, Looks.None);
        }
    }
}
