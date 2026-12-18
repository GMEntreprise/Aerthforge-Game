using System.Collections;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    public sealed class RunningScarfTests : TitleSession
    {
        [UnityTest]
        public IEnumerator ExistingBlacksmithCanPreviewBlueDyeOnAnEquippedScarf()
        {
            Aetherforge.Domain.Character.CharacterName.TryParse("Bless", out var name);
            Context.StartNew(name, Context.Look.With(Looks.Model, "black_blacksmith"));
            Context.State.Wear(new[] { new ItemId("equipment.scarf.brumeval") });
            Creator.Open("Bless", Context.Look.With(Looks.Model, "black_blacksmith"), Context.State.Equipment);
            Choose(Title.Kit, "category-Accessories");
            Choose(Title.Kit, Looks.ScarfDye + "=midnight");
            yield return null;
            var panel = Title.Stage.View.GetComponentsInChildren<Renderer>()
                .Single(renderer => renderer.name == "equipment.scarf.brumeval");
            var properties = new MaterialPropertyBlock();
            panel.GetPropertyBlock(properties, 0);
            Vector4 blue = Context.Assets.Characters.ColourOf(Looks.ScarfDye, "midnight").linear;
            Assert.That(properties.GetVector("_Tint"), Is.EqualTo(blue));
            Assert.That(panel.sharedMaterials.Length, Is.EqualTo(2));
            panel.GetPropertyBlock(properties, 1);
            Assert.That(properties.isEmpty, Is.True, "The gold trim must keep its own material.");
            Assert.That(panel, Is.TypeOf<SkinnedMeshRenderer>());
            Assert.That(Context.Look[Looks.ScarfDye], Is.EqualTo(Looks.Original));
            Choose(Title.Kit, "creator-confirm");
            yield return null;
            Assert.That(Context.Continue(), Is.EqualTo(Aetherforge.Session.ContinueResult.Ready));
            Assert.That(Context.Look[Looks.ScarfDye], Is.EqualTo("midnight"));
            Assert.That(Context.State.Equipment[EquipmentSlot.Scarf].Item.Value, Is.EqualTo("equipment.scarf.brumeval"));
        }

        [UnityTest]
        public IEnumerator RunPreviewUsesDistinctLoopingVariantsForTheThreeIdentities()
        {
            Choose(Title.Kit, "new-game");
            foreach ((string id, string clip) in new[] { ("aubin", "Jog_Fwd_Loop"), ("assassin", "Course_Ombre"), ("black_blacksmith", "Course_Forgeron") })
            {
                Choose(Title.Kit, Looks.Model + "=" + id);
                Title.Stage.SetGait(PreviewGait.Run);
                yield return Seconds(0.65f);
                var loops = Title.Stage.View.Body.Animator.GetCurrentAnimatorClipInfo(0);
                Assert.That(loops.Any(info => info.clip.name == clip && info.clip.isLooping && info.weight > 0.1f), Is.True,
                    id + " plays " + string.Join(", ", loops.Select(info => info.clip.name)));
            }
        }
        [UnityTest, Explicit, Timeout(120000)]
        public IEnumerator RunAndScarfEvidence()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.35f);
            var camera = new Photographer(Object.FindAnyObjectByType<UIDocument>(), Camera.main, "Documentation/VisualQA/RunningScarf");
            foreach ((string id, string tag) in new[] { ("aubin", "aubin"), ("assassin", "ombre"), ("black_blacksmith", "forgeron") })
            {
                Choose(Title.Kit, Looks.Model + "=" + id);
                if (id == "black_blacksmith")
                {
                    Choose(Title.Kit, "category-Accessories");
                    Choose(Title.Kit, Looks.ScarfDye + "=midnight");
                }
                Title.Stage.ResetView();
                Title.Stage.Turn(55f);
                Title.Stage.SetGait(PreviewGait.Run);
                yield return Seconds(0.85f);
                yield return camera.Shoot(tag + "_course", 1280, 800);
                yield return camera.Film("role_run_" + tag, 5f, 640, 400);
            }
            Title.Stage.ResetView();
            Title.Stage.SetGait(PreviewGait.Idle);
            yield return Seconds(0.85f);
            yield return camera.Shoot("echarpe_bleu_nuit", 1280, 800);
        }
    }

    public sealed class WorldRunningProfileTests : BrumevalSession
    {
        [UnityTest]
        public IEnumerator ARunningBlacksmithKeepsTheMotorPaceAndReturnsToRest()
        {
            var runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runway.transform.localScale = new Vector3(20f, 1f, 80f);
            runway.transform.position = new Vector3(0f, 79.5f, 0f);
            Physics.SyncTransforms();
            Motor.Teleport(new Vector3(0f, 80.1f, -30f));
            Motor.transform.rotation = Quaternion.identity;
            Look(0f);
            try
            {
                yield return Seconds(0.8f);
                Assert.That(Motor.IsGrounded);
                var view = Motor.GetComponentInChildren<CharacterView>();
                view.Apply(CharacterLook.Of(Context.Look.With(Looks.Model, "black_blacksmith"), Context.State.Equipment));
                Press(Keys.wKey);
                yield return Seconds(0.95f);
                Assert.That(Motor.Speed, Is.EqualTo(Motor.Settings.RunSpeed).Within(0.15f));
                Assert.That(view.Body.Animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "Course_Forgeron" && info.weight > 0.1f));
                Press(Keys.leftShiftKey);
                yield return Seconds(0.8f);
                Assert.That(Motor.Speed, Is.EqualTo(Motor.Settings.SprintSpeed).Within(0.18f));
                Assert.That(view.Body.Animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "Sprint_Forgeron" && info.weight > 0.1f));
                Release(Keys.leftShiftKey);
                Release(Keys.wKey);
                yield return Seconds(0.65f);
                Assert.That(Motor.Speed, Is.LessThan(0.1f));
                Assert.That(view.Body.Animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "Forgeron" && info.weight > 0.5f));
            }
            finally { Object.Destroy(runway); }
        }
    }
}
