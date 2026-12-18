using System.Collections;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    public sealed class BlacksmithWardrobeTests : BrumevalSession
    {
        private static readonly ItemId Scarf = new ItemId("equipment.scarf.brumeval");
        private static readonly ItemId Bag = new ItemId("equipment.back.satchel");
        private CharacterView Player => Motor.GetComponentInChildren<CharacterView>();
        private PreviewStage Mirror => Object.FindObjectsByType<PreviewStage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(candidate => candidate.Target != null);

        [UnityTest]
        public IEnumerator TheSameWardrobeIsEquippedAndRemovedInWorldAndMirror()
        {
            yield return WearAccessories();
            AssertVisible(Player, Scarf, true);
            AssertVisible(Mirror.View, Scarf, true);
            AssertVisible(Player, Bag, true);
            AssertVisible(Mirror.View, Bag, true);
            Assert.That(Context.State.Equipment.Unequip(EquipmentSlot.Scarf), Is.EqualTo(EquipmentResult.Success));
            Assert.That(Context.State.Equipment.Unequip(EquipmentSlot.Back), Is.EqualTo(EquipmentResult.Success));
            yield return Seconds(0.25f);
            AssertVisible(Player, Scarf, false);
            AssertVisible(Mirror.View, Scarf, false);
            AssertVisible(Player, Bag, false);
            AssertVisible(Mirror.View, Bag, false);
        }

        [UnityTest, Explicit]
        public IEnumerator InventoryEvidence()
        {
            yield return WearAccessories();
            var photographer = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/BlacksmithWardrobe");
            yield return photographer.Shoot("equipe", 1440, 900);
            Mirror.Turn(28f);
            yield return Seconds(0.65f);
            yield return photographer.Shoot("equipe_trois_quarts", 1440, 900);
            Mirror.ResetView();
            yield return Seconds(0.65f);
            Assert.That(Context.State.Equipment.Unequip(EquipmentSlot.Scarf), Is.EqualTo(EquipmentResult.Success));
            Assert.That(Context.State.Equipment.Unequip(EquipmentSlot.Back), Is.EqualTo(EquipmentResult.Success));
            yield return Seconds(0.25f);
            yield return photographer.Shoot("retire", 1440, 900);
        }

        private IEnumerator WearAccessories()
        {
            Context.Customize(Context.Profile.Name, Context.Look.With(Looks.Model, "black_blacksmith"));
            Context.State.Wear(new[] { Scarf, Bag });
            Flow.Enter(GameMode.Inventory);
            yield return Seconds(0.6f);
        }

        private static void AssertVisible(CharacterView view, ItemId item, bool expected)
        {
            var worn = view.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.name == item.Value).ToArray();
            Assert.That(worn.Count(renderer => renderer.enabled), Is.EqualTo(expected ? 1 : 0), item.Value + " on " + view.name);
        }
    }

    public sealed class BlacksmithCreatorWardrobeTests : TitleSession
    {
        [UnityTest]
        public IEnumerator BlacksmithCreatorCanAddAndRemoveTheStartingBag()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.25f);
            Choose(Title.Kit, Looks.Model + "=black_blacksmith");
            Choose(Title.Kit, "category-Accessories");
            Choose(Title.Kit, "outfit.back=equipment.back.satchel");
            yield return null;
            Assert.That(Title.Stage.View.GetComponentsInChildren<MeshRenderer>()
                .Count(renderer => renderer.enabled && renderer.name == "equipment.back.satchel"), Is.EqualTo(1));
            Choose(Title.Kit, "outfit.back=none");
            yield return null;
            Assert.That(Title.Stage.View.GetComponentsInChildren<MeshRenderer>()
                .Any(renderer => renderer.enabled && renderer.name == "equipment.back.satchel"), Is.False);
        }

        [UnityTest]
        public IEnumerator ExistingBlacksmithPreviewsTheActualEquippedAccessories()
        {
            Context.StartUnsaved();
            Context.State.Wear(new[] { new ItemId("equipment.back.satchel"), new ItemId("equipment.scarf.brumeval") });
            Creator.Open("Bless", Context.Look.With(Looks.Model, "black_blacksmith"), Context.State.Equipment);
            yield return Seconds(0.4f);
            var accessories = Title.Stage.View.GetComponentsInChildren<MeshRenderer>().Select(renderer => renderer.name);
            Assert.That(accessories, Does.Contain("equipment.back.satchel"));
            Assert.That(accessories, Does.Contain("equipment.scarf.brumeval"));
        }
    }
}
