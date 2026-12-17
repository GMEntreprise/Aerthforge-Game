using System.Collections;
using System.IO;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Title;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    public sealed class CreatorTests : TitleSession
    {
        // These tests watch the modular garments and hair of the creator on the player: they run on the modular body,
        // which stays the player's option until the realistic Aubin learns modular clothing (phase 2.8.3D).
        protected override void Prepare() => Store.SetNumber(Aetherforge.Flow.GameInstaller.LegacyBody, 1f);

        private CharacterView Shown => Title.Stage.View;

        private IEnumerator OpenCreator()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.2f);
            Assert.That(Creator.IsOpen);
        }

        private void Name(string name) => Title.Kit.Root.Q<TextField>("character-name").value = name;

        [UnityTest]
        public IEnumerator TheFirstMenuOffersNoProfileToContinue()
        {
            Assert.That(Title.IsMenuOpen);
            Assert.That(Title.Kit.Root.Q("continue"), Is.Null);
            Assert.That(Title.Kit.Root.Q("new-game"), Is.Not.Null);
            Assert.That(SaveFile, Is.Null, "Opening the menu writes nothing");
            yield break;
        }

        [UnityTest]
        public IEnumerator ThePreviewTurnsZoomsAndWalks()
        {
            yield return OpenCreator();
            Quaternion before = Shown.transform.rotation;
            float distance = Vector3.Distance(Camera.main.transform.position, Shown.transform.position);
            Title.Stage.Turn(90f);
            Title.Stage.ZoomBy(0.3f);
            yield return RealSeconds(1.2f);
            Assert.That(Quaternion.Angle(before, Shown.transform.rotation), Is.EqualTo(90f).Within(2f));
            Assert.That(Vector3.Distance(Camera.main.transform.position, Shown.transform.position), Is.LessThan(distance - 0.5f));
            Choose(Title.Kit, "walk");
            yield return Seconds(1f);
            Assert.That(Shown.Body.Animator.GetFloat("Speed"), Is.GreaterThan(1.5f));
            Vector3 place = Shown.transform.position;
            yield return Seconds(0.5f);
            Assert.That(Vector3.Distance(place, Shown.transform.position), Is.LessThan(0.01f), "Walks on the spot");
        }

        [UnityTest]
        public IEnumerator TheControllerTurnsThePreview()
        {
            yield return OpenCreator();
            float yaw = Title.Stage.Yaw;
            Set(Pad.rightStick, new Vector2(1f, 0f));
            yield return RealSeconds(0.5f);
            Set(Pad.rightStick, Vector2.zero);
            Assert.That(Mathf.Abs(Title.Stage.Yaw - yaw), Is.GreaterThan(20f));
        }

        [UnityTest]
        public IEnumerator EveryOptionChangesWhatIsShown()
        {
            yield return OpenCreator();
            CharacterLibrary library = Context.Assets.Characters;
            Appearance basis = library.Schema.Default;
            foreach (LookField field in library.Fields.Where(f => f.Control != AppearanceControl.Slider))
            {
                string[] prints = field.Options.Select(option =>
                {
                    // As the creator shows it: the character and weapon choices (17/12) belong to the realistic view.
                    bool realistic = field.Id == Looks.Model || field.Id == Looks.Weapon;
                    Title.Stage.Open(CharacterLook.StartingOutfit(basis.With(field.Id, option.Id)), realistic);
                    return Fingerprint() + "|" + Object.FindAnyObjectByType<PreviewWeapon>()?.Held;
                }).ToArray();
                Assert.That(prints.Distinct().Count(), Is.EqualTo(prints.Length), "Two options of " + field.Id + " look the same");
            }
        }

        /// <summary>Everything that makes a difference on screen: body, visible parts, shapes and colours.</summary>
        private string Fingerprint()
        {
            var block = new MaterialPropertyBlock();
            return Shown.Body.name + string.Concat(Shown.Body.Parts.Where(p => p.enabled).Select(part =>
            {
                part.GetPropertyBlock(block);
                if (block.isEmpty) part.GetPropertyBlock(block, 0);
                string shapes = string.Concat(Enumerable.Range(0, part.sharedMesh.blendShapeCount).Select(i => part.GetBlendShapeWeight(i) + ","));
                return "|" + part.name + shapes + block.GetVector("_Tint") + block.GetVector("_PrimaryTint") + block.GetVector("_SecondaryTint") + block.GetVector("_MarkWeights");
            }));
        }

        [UnityTest]
        public IEnumerator UndoRedoResetAndLocksWorkFromTheScreen()
        {
            yield return OpenCreator();
            Creator.ShowCategory(AppearanceCategory.Hair);
            string original = Creator.Draft["hair.style"];
            Choose(Title.Kit, "hair.style=long");
            Assert.That(Shown.Body.IsShown("Hair_Long"));
            Choose(Title.Kit, "undo");
            Assert.That(Creator.Draft["hair.style"], Is.EqualTo(original));
            Choose(Title.Kit, "redo");
            Assert.That(Creator.Draft["hair.style"], Is.EqualTo("long"));
            Choose(Title.Kit, "lock");
            for (int i = 0; i < 10; i++) Choose(Title.Kit, "randomize");
            Assert.That(Creator.Draft["hair.style"], Is.EqualTo("long"), "A locked category survives the dice");
            Choose(Title.Kit, "reset_all");
            Assert.That(Creator.Draft, Is.EqualTo(Context.Assets.Characters.Schema.Default));
        }

        [UnityTest]
        public IEnumerator AnEmptyNameCannotStartTheAdventure()
        {
            yield return OpenCreator();
            Name("   ");
            Choose(Title.Kit, "creator-confirm");
            yield return Seconds(1f);
            Assert.That(Creator.IsOpen);
            Assert.That(SaveFile, Is.Null);
            Assert.That(Title.Kit.Root.Q<Label>("name-error").text, Is.Not.Empty);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheConfirmedCharacterEntersTheValleyAndComesBackAfterAReload()
        {
            yield return OpenCreator();
            Name("Éloïse d'Orée");
            Creator.ShowCategory(AppearanceCategory.Hair);
            Choose(Title.Kit, "hair.style=buns");
            Creator.ShowCategory(AppearanceCategory.Outfit);
            Choose(Title.Kit, "outfit.torso=equipment.torso.artisan");
            Appearance chosen = Creator.Draft;
            Choose(Title.Kit, "creator-confirm");
            yield return UntilScene("Brumeval");
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            Assert.That(player.GetComponentInChildren<CharacterView>().Body.IsShown("Hair_Buns"));
            Assert.That(player.GetComponentInChildren<CharacterView>().Body.IsShown("Artisan_Torso"));
            Assert.That(Object.FindObjectsByType<PlayerMotor>(FindObjectsInactive.Include).Length, Is.EqualTo(1));

            // A new run of the game reads everything from the disk.
            yield return Quit();
            yield return OpenTitle();
            Assert.That(Title.Profile, Is.EqualTo(ContinueResult.Ready));
            Assert.That(Title.Kit.Root.Q<Label>("profile-name").text, Is.EqualTo("Éloïse d'Orée"));
            Assert.That(Context.Look, Is.EqualTo(chosen));
            Choose(Title.Kit, "continue");
            yield return UntilScene("Brumeval");
            Assert.That(Object.FindAnyObjectByType<PlayerMotor>().GetComponentInChildren<CharacterView>().Body.IsShown("Hair_Buns"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PrePolishProfileKeepsItsHeroEquipmentAndCompletedQuest()
        {
            const string sample = "Assets/Aetherforge/Tests/PlayMode/Fixtures/Phase027-Benchmark.save";
            Directory.CreateDirectory(SaveFolder);
            File.Copy(sample, Path.Combine(SaveFolder, "profile.save"));
            yield return OpenTitle();
            Assert.That(Title.Profile, Is.EqualTo(ContinueResult.Ready));
            Assert.That(Context.Profile.Name.Value, Is.EqualTo("Banc"));
            Assert.That(Context.Look[Looks.Hair], Is.EqualTo("short"));
            Assert.That(Context.State.Quests.StatusOf("quest.whispers_of_the_arch"),
                Is.EqualTo(Aetherforge.Domain.Quests.QuestStatus.Completed));
            Choose(Title.Kit, "continue");
            yield return UntilScene("Brumeval");
            var view = Object.FindAnyObjectByType<PlayerMotor>().GetComponentInChildren<CharacterView>();
            Assert.That(view.Body.IsShown("Hair_Short"));
            Assert.That(view.Body.IsShown("Scarf_Brumeval"));
            Assert.That(view.Body.IsShown("Apprentice_Torso"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CancellingKeepsTheConfirmedCharacter()
        {
            CharacterName.TryParse("Nour", out CharacterName name);
            Context.StartNew(name, Context.Assets.Characters.Schema.Default);
            yield return OpenTitle();
            Appearance confirmed = Context.Look;
            byte[] file = File.ReadAllBytes(SaveFile);
            Choose(Title.Kit, "customize");
            yield return Seconds(0.2f);
            Creator.ShowCategory(AppearanceCategory.Hair);
            Choose(Title.Kit, "hair.style=curly");
            Assert.That(Context.Look, Is.EqualTo(confirmed), "A draft never touches the confirmed look");
            yield return Tap(Keys.escapeKey);
            Assert.That(Title.Kit.IsDialogOpen, "Unsaved changes ask first");
            Choose(Title.Kit, "dialog-accept");
            yield return Seconds(0.2f);
            Assert.That(Title.IsMenuOpen);
            Assert.That(Context.Look, Is.EqualTo(confirmed));
            Assert.That(Shown.Body.IsShown("Hair_Short"));
            Assert.That(File.ReadAllBytes(SaveFile), Is.EqualTo(file));
            Assert.That(Object.FindObjectsByType<CharacterView>(FindObjectsInactive.Include).Length, Is.EqualTo(1), "One preview character only");
        }

        [UnityTest]
        public IEnumerator ANewGameAsksBeforeReplacingACharacterAndArchivesIt()
        {
            CharacterName.TryParse("Nour", out CharacterName name);
            Context.StartNew(name, Context.Assets.Characters.Schema.Default);
            yield return OpenTitle();
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.1f);
            Assert.That(Title.Kit.IsDialogOpen);
            Assert.That(Creator.IsOpen, Is.False);
            Choose(Title.Kit, "dialog-refuse");
            yield return null;
            Assert.That(Creator.IsOpen, Is.False);
            Assert.That(Context.Profile.Name.Value, Is.EqualTo("Nour"));
        }

        [UnityTest]
        public IEnumerator ADamagedSaveIsReportedAndLeftUntouched()
        {
            Directory.CreateDirectory(SaveFolder);
            CharacterName.TryParse("Nour", out CharacterName name);
            Context.StartNew(name, Context.Assets.Characters.Schema.Default);
            foreach (string file in Directory.GetFiles(SaveFolder)) File.WriteAllText(file, "{ broken");
            yield return Quit();
            yield return OpenTitle();
            Assert.That(Title.Profile, Is.EqualTo(ContinueResult.Damaged));
            Assert.That(Title.Kit.Root.Q("continue"), Is.Null);
            Assert.That(Directory.GetFiles(SaveFolder).All(f => File.ReadAllText(f) == "{ broken"));
        }

        [UnityTest]
        public IEnumerator ChangingLooksCreatesNoObjectAndNoMaterial()
        {
            yield return OpenCreator();
            string[] hairs = { "short", "medium", "wavy", "curly", "long", "ponytail", "buns", "shaved" };
            int objects = Resources.FindObjectsOfTypeAll<GameObject>().Length, materials = Resources.FindObjectsOfTypeAll<Material>().Length;
            Appearance look = Creator.Draft;
            for (int i = 0; i < 60; i++)
            {
                look = look.With("hair.style", hairs[i % hairs.Length]).With("dye.torso", i % 2 == 0 ? "teal" : "ochre").With("body.type", i % 3 == 0 ? "slight" : "broad");
                Title.Stage.Open(CharacterLook.StartingOutfit(look), realistic: false);
                yield return null;
            }
            Assert.That(Resources.FindObjectsOfTypeAll<GameObject>().Length, Is.EqualTo(objects));
            Assert.That(Resources.FindObjectsOfTypeAll<Material>().Length, Is.EqualTo(materials));
        }

        [UnityTest]
        public IEnumerator SettingsOpenFromTheMenuAndEscapeReturns()
        {
            Choose(Title.Kit, "settings");
            yield return Seconds(0.1f);
            Assert.That(Title.Settings.IsOpen);
            yield return Tap(Keys.escapeKey);
            yield return Seconds(0.1f);
            Assert.That(Title.Settings.IsOpen, Is.False);
            Assert.That(Title.IsMenuOpen);
        }
    }
}
