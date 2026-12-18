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
    public sealed class IdentityPostureTests : BrumevalSession
    {
        private CharacterView Character => Motor.GetComponentInChildren<CharacterView>();

        private CharacterLook LookOf(string model) => CharacterLook.StartingOutfit(
            Context.Assets.Characters.Apply(new LookPreset { Values = new[] { "body.model=" + model } }));

        private static AnimationClip StandingClip(CharacterView view) =>
            view.Body.Animator.GetCurrentAnimatorClipInfo(0).OrderByDescending(entry => entry.weight)
                .Select(entry => entry.clip).FirstOrDefault();

        [UnityTest, Timeout(60000)]
        public IEnumerator TheThreeIdentitiesHaveDistinctAnimatedRest()
        {
            yield return StandAt(0f, -9.5f, 0f);
            var clips = new AnimationClip[3];
            string[] identities = { "aubin", "assassin", "elderly_man" };
            for (int i = 0; i < identities.Length; i++)
            {
                Character.Apply(LookOf(identities[i]));
                yield return Seconds(0.7f);
                Assert.That(Character.Body.Animator.isHuman, Is.True, identities[i]);
                clips[i] = StandingClip(Character);
                Assert.That(clips[i], Is.Not.Null, identities[i]);
                Assert.That(clips[i].length, Is.GreaterThan(0.5f), identities[i]);
                if (i > 0) Assert.That(clips[i].isLooping, Is.True, identities[i]);
                var animator = Character.Body.Animator;
                Vector3 Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
                Vector3 forward = Vector3.Cross(Bone(HumanBodyBones.RightUpperLeg) - Bone(HumanBodyBones.LeftUpperLeg), Vector3.up);
                float forwardOffset = Vector3.SignedAngle(Motor.transform.forward, forward, Vector3.up);
                float armAngle = Vector3.Angle(Bone(HumanBodyBones.LeftLowerArm) - Bone(HumanBodyBones.LeftUpperArm), Vector3.down);
                Debug.Log($"RIG {identities[i]} yaw={forwardOffset:F1} arm={armAngle:F1}");
                Debug.Log($"POSTURE 3.3 {identities[i]} avatar={Character.Body.Animator.avatar.name} clip={clips[i].name} duration={clips[i].length:F2}");
            }
            Assert.That(clips.Distinct().Count(), Is.EqualTo(3), "The three identities must use three different civil rests.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EldersFaceTheirTravelDirectionAtRest()
        {
            yield return StandAt(0f, -9.5f, 0f);
            foreach (string model in new[] { "elderly_man", "elderly_man2" })
            {
                Character.Apply(LookOf(model));
                yield return Seconds(0.7f);
                Animator animator = Character.Body.Animator;
                Vector3 Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
                Vector3 facing = Vector3.Cross(Bone(HumanBodyBones.RightUpperLeg) - Bone(HumanBodyBones.LeftUpperLeg), Vector3.up);
                float yaw = Vector3.Angle(Motor.transform.forward, facing);
                Debug.Log($"Elder calibration {model}: {Vector3.SignedAngle(Motor.transform.forward, facing, Vector3.up):F1}°");
                Assert.That(yaw, Is.LessThan(22f), $"{model} pelvis should face forward in civil rest");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PreviewCameraDoesNotBecomeACharacterGazeTarget()
        {
            var preview = Object.FindObjectsByType<Aetherforge.Presentation.PreviewStage>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(stage => stage.Target != null);
            preview.Open(LookOf("hooded_adventurer"));
            for (int step = 0; step < 3; step++)
            {
                yield return Seconds(0.65f);
                Assert.That(preview.View.Body.GetComponent<BodyPlacement>().GazeTarget, Is.Null,
                    "Rotating a studio camera must not steer the head or body.");
                preview.Turn(90f);
            }
            preview.Close();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator InventoryComparisonShowsTheProposedWeaponWithoutEquippingIt()
        {
            var sword = new ItemId("equipment.weapon.longsword");
            var axe = new ItemId("equipment.weapon.axe");
            Context.State.Wear(new[] { sword });
            Context.State.Inventory.Add(axe, 1);
            Hud.Book.Show(Aetherforge.Domain.Flow.GameMode.Inventory);
            yield return Seconds(0.5f);
            var mirror = Object.FindObjectsByType<PreviewStage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(stage => stage.Target != null);
            var shown = mirror.View.GetComponent<EquippedWeapons>();
            Assert.That(shown.MainHand.name, Does.EndWith("longsword"));
            Choose(Hud.Kit, "compare");
            yield return Seconds(0.3f);
            Assert.That(shown.MainHand.name, Does.EndWith("axe"));
            Assert.That(Context.State.Equipment[EquipmentSlot.MainHand].Item, Is.EqualTo(sword));
            int axeIndex = Context.State.Inventory.Slots.ToList().FindIndex(stack => stack.Item.Equals(axe));
            Assert.That(Context.State.Equipment.Equip(axeIndex), Is.EqualTo(EquipmentResult.Success));
            yield return Seconds(0.25f);
            Assert.That(shown.MainHand.name, Does.EndWith("axe"));
            Assert.That(Motor.GetComponentInChildren<EquippedWeapons>().MainHand.name, Does.EndWith("axe"));
            Assert.That(Context.State.Equipment.Unequip(EquipmentSlot.MainHand), Is.EqualTo(EquipmentResult.Success));
            yield return Seconds(0.25f);
            Assert.That(shown.MainHand == null, Is.True);
            Assert.That(Motor.GetComponentInChildren<EquippedWeapons>().MainHand == null, Is.True);
        }

        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator BridgeRestEvidence()
        {
            string tag = System.Environment.GetEnvironmentVariable("AETHERFORGE_POSTURE_CAPTURE") ?? "essai";
            var photo = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/Phase033");
            yield return StandAt(6.2f, 19f, 0f);
            Character.Apply(LookOf("hooded_adventurer"));
            Orbit.Radius = 3.2f;
            Look(155f, 8f);
            yield return Seconds(1f);
            yield return photo.Shoot(tag + "_pont", 1280, 720);
            yield return photo.Film("phase033_" + tag + "_pont", 30f, 640, 360);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ChangingOneIdentityKeepsTheOtherAnimatorOnItsOwnRest()
        {
            yield return StandAt(0f, -9.5f, 0f);
            Character.Apply(LookOf("hooded_adventurer"));
            yield return Seconds(0.5f);
            var twin = Object.Instantiate(Character);
            try
            {
                twin.transform.position += Vector3.right * 2f;
                twin.Apply(LookOf("hooded_adventurer"));
                twin.Body.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                yield return Seconds(0.5f);
                Assert.That(twin.Body.Animator.runtimeAnimatorController, Is.Not.SameAs(Character.Body.Animator.runtimeAnimatorController));
                Character.Apply(LookOf("elderly_man2"));
                yield return Seconds(0.5f);
                Assert.That(StandingClip(twin).name, Is.EqualTo("Ombre"));
                Assert.That(StandingClip(Character).name, Is.EqualTo("Ancien"));
            }
            finally { Object.Destroy(twin.gameObject); }
        }

        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator BridgeDeckAtDuskEvidence()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 19f * 60f + 21f;
            var bridge = Physics.RaycastAll(new Vector3(4f, 12f, 26f), Vector3.down, 20f)
                .Where(hit => hit.collider.name.EndsWith("_Collision", System.StringComparison.Ordinal))
                .OrderBy(hit => hit.distance).FirstOrDefault();
            Assert.That(bridge.collider, Is.Not.Null, "The support must be the bridge collider.");
            Motor.Teleport(bridge.point + Vector3.up * 0.06f);
            Character.Apply(LookOf("hooded_adventurer"));
            Orbit.Radius = 3.2f;
            Look(155f, 8f);
            yield return Seconds(0.9f);
            Assert.That(Motor.IsGrounded, Is.True);
            var photo = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/Phase033");
            yield return photo.Shoot("pont_19h21", 1280, 720);
        }

        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator StudioLineupEvidence()
        {
            string[] identities = { "aubin", "assassin", "elderly_man" };
            const float floorHeight = 120f;
            Vector3 center = new Vector3(0f, floorHeight, 0f);
            var studio = new GameObject("Studio des postures");
            Camera camera = new GameObject("Caméra du studio", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(studio.transform);
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.31f, 0.33f, 0.36f);
            camera.farClipPlane = 18f;
            camera.fieldOfView = 35f;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(studio.transform);
            floor.transform.position = center - Vector3.up * 0.1f;
            floor.transform.localScale = new Vector3(20f, 0.2f, 20f);
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            var views = new CharacterView[identities.Length];
            for (int i = 0; i < identities.Length; i++)
            {
                views[i] = Object.Instantiate(Character, studio.transform);
                views[i].transform.SetPositionAndRotation(center + Vector3.right * (i - 1) * 1.35f, Quaternion.identity);
                views[i].Apply(LookOf(identities[i]));
                Animator animator = views[i].Body.Animator;
                // Manual renders must keep updating rigs even between camera renders.
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", 0f);
            }
            var photo = new Photographer(Hud.GetComponent<UIDocument>(), camera, "Documentation/VisualQA/Phase033");
            try
            {
                Aim(-5f, 0f);
                yield return Seconds(1f);
                yield return photo.Shoot("studio_face", 1280, 720);
                Aim(-2.8f, 5f);
                yield return photo.Shoot("studio_profil", 1280, 720);
                Aim(5f, 0f);
                yield return photo.Shoot("studio_dos", 1280, 720);
                Aim(-5f, 0f);
                yield return photo.Film("phase033_studio_repos", 30f, 640, 360);
            }
            finally { Object.Destroy(studio); }

            void Aim(float z, float x)
            {
                Vector3 look = center + Vector3.up * 0.97f;
                camera.transform.position = look + new Vector3(x, 0.24f, z);
                camera.transform.LookAt(look);
            }
        }
    }

    public sealed class GuardPreviewPostureTests : TitleSession
    {
        [UnityTest]
        public IEnumerator ExistingCharacterUsesEquippedItemsInsteadOfItsOldStartingChoice()
        {
            Aetherforge.Domain.Character.CharacterName.TryParse("Aubin", out var name);
            var look = Context.Assets.Characters.Apply(new LookPreset { Values = new[] { Looks.Weapon + "=longsword" } });
            Context.StartNew(name, look);
            Context.State.Inventory.Add(new ItemId("equipment.weapon.axe"), 1);
            Assert.That(Context.State.Equipment.Equip(0), Is.EqualTo(EquipmentResult.Success));
            Creator.Open("Aubin", look, Context.State.Equipment);
            yield return Seconds(0.5f);
            Assert.That(Title.Stage.GetComponent<PreviewWeapon>().Held, Is.EqualTo("axe"));
            Assert.That(Title.Kit.Root.Q(Looks.Weapon + "=longsword"), Is.Null);
        }

        [UnityTest]
        public IEnumerator TheAthleteHoldsTheBowWithHisLeftHandAndUsesTheBowPose()
        {
            yield return OpenAthleteWithBow();
            Animator animator = Title.Stage.View.Body.Animator;
            var weapon = Title.Stage.GetComponent<PreviewWeapon>();
            var grip = weapon.Weapons.Find("recurve_bow");
            Transform displayed = Title.Stage.View.transform.Find("Weapon recurve_bow");
            Assert.That(displayed, Is.Not.Null);
            Assert.That(WeaponGrip.TryPalm(animator, false, out var palm), Is.True);
            Vector3 handle = displayed.TransformPoint(grip.GripPosition);
            Assert.That(Vector3.Distance(handle, palm.Origin + palm.Normal * (grip.Radius + 0.012f)), Is.LessThan(0.012f));
            var index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var next = animator.GetBoneTransform(HumanBodyBones.LeftIndexIntermediate);
            Assert.That(Vector3.Dot((next.position - index.position).normalized, palm.Normal), Is.GreaterThan(0.4f));
            Assert.That(animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "GardeArc"), Is.True);
        }

        [UnityTest, Explicit, Timeout(60000)]
        public IEnumerator BowAndShieldEvidence()
        {
            yield return OpenAthleteWithBow();
            var camera = new Photographer(Object.FindAnyObjectByType<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase033");
            Title.Stage.Turn(45f);
            yield return Seconds(0.7f);
            yield return camera.Shoot("athlete_arc", 1280, 800);
            Choose(Title.Kit, Looks.Model + "=knight_warrior");
            Choose(Title.Kit, Looks.Weapon + "=kite_shield");
            Title.Stage.ResetView();
            yield return Seconds(0.8f);
            Assert.That(Title.Stage.View.Body.Parts.Single().sharedMesh.name, Is.EqualTo("KnightEquipmentReady"));
            yield return camera.Shoot("chevalier_ecu_face", 1280, 800);
            Title.Stage.Frame(PreviewFraming.Back);
            yield return Seconds(0.7f);
            yield return camera.Shoot("chevalier_ecu_dos", 1280, 800);
        }

        private IEnumerator OpenAthleteWithBow()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.4f);
            Choose(Title.Kit, Looks.Model + "=athletic_male");
            Choose(Title.Kit, Looks.Weapon + "=recurve_bow");
            yield return Seconds(0.9f);
        }

        [UnityTest]
        public IEnumerator ReposStopsTheGuardWhileKeepingTheSelectedItem()
        {
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.4f);
            Choose(Title.Kit, Looks.Weapon + "=longsword");
            yield return Seconds(0.5f);
            PreviewStage stage = Title.Stage;
            Assert.That(stage.View.Body.Animator.GetBool("Combat"), Is.True);
            stage.SetGait(PreviewGait.Idle);
            yield return Seconds(0.5f);
            Assert.That(stage.View.Body.Animator.GetBool("Combat"), Is.False);
            Assert.That(stage.GetComponent<PreviewWeapon>().Held, Is.EqualTo("longsword"));
        }
    }
}
