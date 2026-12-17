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
            Transform hand = Shown.Body.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.That(hand.GetComponentsInChildren<Transform>().Any(t => t.name == "Weapon longsword"), "In the right hand");
            Renderer[] blade = hand.GetComponentsInChildren<Renderer>().Where(r => r.transform.IsChildOf(hand) && r.GetComponentInParent<Transform>().name != hand.name).ToArray();
            Assert.That(blade, Is.Not.Empty, "The weapon is drawn");
            Bounds b = blade[0].bounds;
            Assert.That(blade.All(r => r.enabled && r.gameObject.activeInHierarchy), "Visible");
            Assert.That(b.size.magnitude, Is.InRange(0.5f, 2f), "A sword's size: " + b.size);
            Assert.That(Vector3.Distance(b.ClosestPoint(hand.position), hand.position), Is.LessThan(0.1f), "Touching the hand, bounds " + b + ", hand " + hand.position);
            Assert.That(Shown.Body.Animator.GetBool("Combat"), "In a guard");
            Pick(Looks.Model + "=elderly_man");
            yield return null;
            Assert.That(Shown.Body.Animator.GetBoneTransform(HumanBodyBones.RightHand).GetComponentsInChildren<Transform>().Any(t => t.name == "Weapon longsword"),
                "The new character holds it too");
            Pick(Looks.Weapon + "=none");
            yield return null;
            Assert.That(weapon.Held, Is.Null);
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Any(t => t.name.StartsWith("Weapon ")), Is.False, "Nothing left behind");
        }

        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator Capture()
        {
            yield return OpenCreator();
            var camera = new Photographer(Object.FindAnyObjectByType<UIDocument>(), Camera.main, "Documentation/VisualQA/Personnaliser");
            foreach ((string model, string weapon, string name) in new[] { ("aubin", "longsword", "aubin_epee"), ("elderly_man", "axe", "ancien_hache"), ("assassin", "dagger", "ombre_dague"), ("elderly_man", "none", "ancien") })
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
