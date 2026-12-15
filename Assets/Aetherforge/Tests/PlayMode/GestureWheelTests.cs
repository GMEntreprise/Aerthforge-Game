using System.Collections;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>The gesture wheel through the real controls (phase 2.8.3): hold V, aim, release.</summary>
    public sealed class GestureWheelTests : BrumevalSession
    {
        private Animator Body => Motor.GetComponentInChildren<Aetherforge.Character.CharacterView>().Body.Animator;

        [UnityTest, Timeout(60000)]
        public IEnumerator HoldingVOpensTheWheelAndReleasingOnASectorPlaysThatGesture()
        {
            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(0.5f);
            float yaw = Orbit.HorizontalAxis.Value;
            Press(Keys.vKey);
            yield return Seconds(0.1f);
            Assert.That(Hud.Gestures.IsOpen, "Holding V opens the wheel");
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "The world keeps going");
            // Straight down on the wheel.
            var reader = UnityEngine.Object.FindAnyObjectByType<Aetherforge.Character.PlayerInputReader>();
            float seen = 0f;
            for (int i = 0; i < 10; i++)
            {
                SetPointerDelta(new Vector2(0f, -30f));
                yield return null;
                seen = Mathf.Max(seen, reader.RawLook.magnitude);
            }
            SetPointerDelta(Vector2.zero);
            Assert.That(seen, Is.GreaterThan(1f), "The simulated mouse reaches the look action");
            Gesture? aimed = Hud.Gestures.Highlighted;
            Assert.That(Hud.Gestures.IsOpen, "Still open while V is held");
            Assert.That(aimed, Is.Not.Null, "A gesture is aimed (look " + UnityEngine.Object.FindAnyObjectByType<Aetherforge.Character.PlayerInputReader>().RawLook + ")");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, Orbit.HorizontalAxis.Value)), Is.LessThan(1f), "Aiming on the wheel does not turn the camera");
            Release(Keys.vKey);
            yield return null;
            Assert.That(Hud.Gestures.IsOpen, Is.False);
            yield return Seconds(0.6f);
            Assert.That(Body.GetCurrentAnimatorStateInfo(0).IsName("Gesture_" + aimed.Value), "The chosen gesture plays: " + aimed.Value);
            // Walking away ends it at once.
            Press(Keys.wKey);
            yield return Seconds(0.8f);
            Release(Keys.wKey);
            Assert.That(Body.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), "Moving cancels the gesture");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ReleasingWithoutAimingChoosesNothingAndClapsWaitForFreeHands()
        {
            yield return StandAt(0f, -9.5f, 5f);
            Press(Keys.vKey);
            yield return null;
            Release(Keys.vKey);
            yield return Seconds(0.5f);
            Assert.That(Body.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), "No aim, no gesture");
            var interactor = Interactor;
            Assert.That(interactor.PerformGesture(Gesture.Clap), "Free hands: a clap");
            yield return Seconds(0.2f);
            Assert.That(Hud.PromptText, Is.Not.Null);
        }
    
        [UnityTest, Explicit, Timeout(120000)]
        public IEnumerator Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase0283";
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 15f * 60f;
            var camera = new Photographer(Hud.GetComponent<UnityEngine.UIElements.UIDocument>(), Camera.main, folder);
            yield return StandAt(0f, -9.5f, 5f);
            Look(185f, 8f);
            MoveZoom(-5);
            yield return Seconds(0.6f);
            Press(Keys.vKey);
            yield return Seconds(0.1f);
            for (int i = 0; i < 6; i++)
            {
                SetPointerDelta(new Vector2(25f, 20f));
                yield return null;
            }
            SetPointerDelta(Vector2.zero);
            yield return camera.Shoot("gestes_roue");
            Release(Keys.vKey);
            Hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
            foreach ((Gesture gesture, float at) in new[] { (Gesture.Pray, 2.5f), (Gesture.Kneel, 3.2f), (Gesture.Clap, 1.5f), (Gesture.Thank, 1.4f) })
            {
                yield return Seconds(2f);
                Assert.That(Interactor.PerformGesture(gesture));
                yield return Seconds(at);
                yield return camera.Shoot("geste_" + gesture);
                yield return Seconds(4f);
            }
        }
    }
}
