using System.Collections;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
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
            string[] identities = { "aubin", "hooded_adventurer", "elderly_man2" };
            for (int i = 0; i < identities.Length; i++)
            {
                Character.Apply(LookOf(identities[i]));
                yield return Seconds(0.7f);
                Assert.That(Character.Body.Animator.isHuman, Is.True, identities[i]);
                clips[i] = StandingClip(Character);
                Assert.That(clips[i], Is.Not.Null, identities[i]);
                Assert.That(clips[i].length, Is.GreaterThan(0.5f), identities[i]);
                Debug.Log($"POSTURE 3.3 {identities[i]} avatar={Character.Body.Animator.avatar.name} clip={clips[i].name} duration={clips[i].length:F2}");
            }
            Assert.That(clips.Distinct().Count(), Is.EqualTo(3), "The three identities must use three different civil rests.");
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
    }
}
