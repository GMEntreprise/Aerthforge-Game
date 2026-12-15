using System.Collections;
using Aetherforge.Domain.Flow;
using Aetherforge.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>The welcome at the first arrival in Bethel (phase 2.8.3): once, with the real controls, never in the way again.</summary>
    public sealed class WelcomeTests : BrumevalSession
    {
        // A player who has never seen it.
        protected override void Prepare() => Store.SetNumber(GameHud.WelcomeSeen, 0f);

        [UnityTest, Timeout(90000)]
        public IEnumerator TheFirstArrivalInBethelWelcomesThePlayerOnce()
        {
            yield return StandAt(-1.5f, -45f, 0f);
            yield return Seconds(0.5f);
            Assert.That(Hud.IsWelcomeVisible, Is.False, "Not on the road, before the town");
            yield return StandAt(1f, -6f, 0f);
            yield return Seconds(0.8f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Welcome), "Arriving in Bethel welcomes the player");
            Assert.That(Hud.IsWelcomeVisible);
            VisualElement root = Hud.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>(className: "title").text, Is.Not.Empty);
            Assert.That(root.Q("welcome-actions").childCount, Is.EqualTo(6), "Six essential actions, with the player's keys");
            Vector3 before = Position;
            yield return Hold(0.5f, Keys.wKey);
            Assert.That(Vector3.Distance(before, Position), Is.LessThan(0.05f), "The welcome holds the character still");
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "Escape closes it");
            Assert.That(Store.GetNumber(GameHud.WelcomeSeen, 0f), Is.EqualTo(1f), "Remembered");
            // Leaving and coming back: the town is known, the welcome is not shown again.
            yield return StandAt(-1.5f, -45f, 0f);
            yield return StandAt(1f, -6f, 0f);
            yield return Seconds(0.8f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
        }
    
        [UnityTest, Explicit, Timeout(90000)]
        public IEnumerator Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase0283";
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 16f * 60f;
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, folder);
            yield return StandAt(1f, -6f, 0f);
            yield return Seconds(1f);
            yield return camera.Shoot("accueil_bethel");
            yield return Tap(Keys.escapeKey);
            yield return Seconds(4f);
            yield return camera.Shoot("minicarte");
        }
    }
}
