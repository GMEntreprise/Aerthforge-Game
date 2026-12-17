using System.Collections;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Personnaliser (17/12): the realistic characters and the starting weapons, as pictures; each choice shows at once
    /// in the 3D preview, a quick change of mind never leaves the previous body or weapon on screen.
    /// </summary>
    public sealed class PersonnaliserTests : TitleSession
    {
        private CharacterView Shown => Title.Stage.View;

        private IEnumerator OpenCreator()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.3f);
            Assert.That(Creator.IsOpen);
        }

        private void Pick(string name)
        {
            VisualElement card = Title.Kit.Root.Q(name);
            Assert.That(card, Is.Not.Null, "The card " + name + " is offered");
            Choose(Title.Kit, name);
        }

        [UnityTest]
        public IEnumerator EveryRiggedCharacterIsOfferedAsAPicture()
        {
            yield return OpenCreator();
            foreach (string id in new[] { "aubin", "assassin", "elderly_man" })
            {
                VisualElement card = Title.Kit.Root.Q(Looks.Model + "=" + id);
                Assert.That(card, Is.Not.Null, id + " is offered");
                Assert.That(card.Q(className: "gallery-picture"), Is.Not.Null, id + " has its pre-rendered picture");
            }
        }

        [UnityTest]
        public IEnumerator AQuickChangeOfCharacterNeverLeavesTheOldOneOnScreen()
        {
            yield return OpenCreator();
            Pick(Looks.Model + "=assassin");
            Pick(Looks.Model + "=aubin");
            Pick(Looks.Model + "=elderly_man");
            yield return null;
            Assert.That(Shown.Body.name, Is.EqualTo("Model_elderly_man"), "The last choice, at the next frame");
            int shown = Shown.GetComponentsInChildren<CharacterBody>(false).Count(b => b.gameObject.activeInHierarchy);
            Assert.That(shown, Is.EqualTo(1), "One body on screen");
            Assert.That(Shown.IsRealistic);
        }

        [UnityTest]
        public IEnumerator TheChosenWeaponIsHeldInTheRightHandInAGuard()
        {
            yield return OpenCreator();
            Pick(Looks.Weapon + "=longsword");
            yield return Seconds(0.6f);
            PreviewWeapon weapon = Object.FindAnyObjectByType<PreviewWeapon>();
            Assert.That(weapon.Held, Is.EqualTo("longsword"));
            // 3.2 §3: the handle lies in the palm (< 1 cm from the palm's handle line), along it (< 5°).
            AssertInPalm("longsword");
            Assert.That(Shown.Body.Animator.GetBool("Combat"), "In a guard");
            Pick(Looks.Model + "=elderly_man");
            yield return null;
            yield return Seconds(0.3f);
            AssertInPalm("longsword");
            Pick(Looks.Weapon + "=axe");
            yield return Seconds(0.3f);
            AssertInPalm("axe");
            Pick(Looks.Weapon + "=none");
            yield return null;
            Assert.That(weapon.Held, Is.Null);
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Any(t => t.name.StartsWith("Weapon ")), Is.False, "Nothing left behind");
        }

        private void AssertInPalm(string id)
        {
            StartingWeapons.Entry entry = AssetDatabaseWeapons().Find(id);
            Transform held = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Single(t => t.name == "Weapon " + id);
            Assert.That(WeaponGrip.TryPalm(Shown.Body.Animator, true, out WeaponGrip.Palm palm));
            Vector3 handle = held.TransformPoint(entry.GripPosition);
            Vector3 expected = palm.Origin + palm.Normal * (entry.Radius + 0.012f);
            Assert.That(Vector3.Distance(handle, expected), Is.LessThan(0.01f), id + " handle in the palm");
            Vector3 axis = held.rotation * (entry.GripRotation * Vector3.right);
            Assert.That(Vector3.Angle(axis, palm.Rotation * Vector3.right), Is.LessThan(5f), id + " along the closed fingers");
        }

        private static StartingWeapons AssetDatabaseWeapons() => Object.FindAnyObjectByType<PreviewWeapon>().Weapons;

        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator Capture()
        {
            yield return OpenCreator();
            var camera = new Photographer(Object.FindAnyObjectByType<UIDocument>(), Camera.main, "Documentation/VisualQA/Personnaliser");
            foreach ((string model, string weapon, string name) in new[] { ("aubin", "longsword", "aubin_epee"), ("assassin", "longsword", "ombre_epee"), ("assassin", "axe", "ombre_hache"), ("elderly_man", "axe", "ancien_hache"),
                ("assassin", "dagger", "ombre_dague"), ("aubin", "spear", "aubin_lance"), ("aubin", "longbow", "aubin_arc"), ("knight_warrior", "round_shield", "chevalier_bouclier"), ("elderly_man", "none", "ancien") })
            {
                Pick(Looks.Model + "=" + model);
                Pick(Looks.Weapon + "=" + weapon);
                yield return Seconds(1f);
                yield return camera.Shoot(name + "_16x9", 1920, 1080);
                yield return camera.Shoot(name + "_16x10", 1920, 1200);
            }
            Title.Stage.Frame(PreviewFraming.Face);
            yield return Seconds(1f);
            yield return camera.Shoot("visage_16x9", 1920, 1080);
            Title.Stage.Frame(PreviewFraming.Back);
            yield return Seconds(1f);
            yield return camera.Shoot("dos_16x9", 1920, 1080);
        }
    }
}
