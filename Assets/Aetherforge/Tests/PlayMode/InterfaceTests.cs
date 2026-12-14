using System.Collections;
using System.Linq;
using Aetherforge.Domain.Flow;
using Aetherforge.Settings;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    public sealed class InterfaceTests : BrumevalSession
    {
        [UnityTest]
        public IEnumerator InventorySuspendsMovementThenRestoresIt()
        {
            yield return Tap(Keys.iKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Inventory));
            Assert.That(Hud.IsInventoryVisible);
            Vector3 start = Position;
            yield return Hold(0.6f, Keys.wKey);
            Assert.That(Vector3.Distance(start, Position), Is.LessThan(0.02f));

            yield return Tap(Keys.iKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            Assert.That(Hud.IsInventoryVisible, Is.False);
            yield return Hold(0.6f, Keys.wKey);
            Assert.That(Vector3.Distance(start, Position), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator CameraIgnoresTheMouseWhileTheInventoryIsOpen()
        {
            yield return Tap(Keys.iKey);
            float yaw = Orbit.HorizontalAxis.Value;
            MovePointer(new Vector2(300f, 0f));
            yield return Seconds(0.2f);
            Assert.That(Orbit.HorizontalAxis.Value, Is.EqualTo(yaw));
        }

        [UnityTest]
        public IEnumerator PauseFreezesTimeAndResumes()
        {
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Cursor.visible, Is.False);
        }

        [UnityTest]
        public IEnumerator PreferencesSurviveANewSession()
        {
            var first = new GameSettings(Mixer(), Store);
            first.SetVolume(0.35f);
            first.SetSensitivity(1.7f);
            first.Save();
            var second = new GameSettings(Mixer(), Store);
            Assert.That(second.Volume, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(second.Sensitivity, Is.EqualTo(1.7f).Within(0.001f));
            second.Apply();
            Assert.That(Mixer().GetFloat("MasterVolume", out float decibels));
            Assert.That(decibels, Is.EqualTo(20f * Mathf.Log10(0.35f)).Within(0.1f));
            yield break;
        }

        [UnityTest]
        public IEnumerator SceneIsComplete()
        {
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Count(c => c.targetTexture == null), Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
            foreach (Component component in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).SelectMany(t => t.GetComponents<Component>()))
                Assert.That(component != null, "A script is missing in the scene");
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Where(r => !(r is ParticleSystemRenderer)))
                Assert.That(renderer.sharedMaterials.All(m => m != null && m.shader.isSupported), "Broken material on " + renderer.name);
            yield break;
        }

        [UnityTest]
        public IEnumerator NestedScreensGiveBackTheirPredecessor()
        {
            yield return Tap(Keys.iKey);
            Choose(Hud.Kit, "book-settings");
            yield return null;
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Settings));
            Choose(Hud.Kit, "tab-Controls");
            Choose(Hud.Kit, "bind-Jump");
            yield return null;
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Rebinding));
            yield return Tap(Keys.escapeKey);
            yield return Seconds(0.2f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Settings), "Escape only cancels the capture");
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Inventory));
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
        }

        [UnityTest]
        public IEnumerator ARebindingWorksAtOnceAndUpdatesThePrompt()
        {
            yield return Tap(Keys.escapeKey);
            Choose(Hud.Kit, "settings");
            Choose(Hud.Kit, "tab-Controls");
            Choose(Hud.Kit, "bind-Interact");
            yield return null;
            yield return Tap(Keys.hKey);
            yield return Seconds(0.3f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Settings));
            yield return Tap(Keys.escapeKey);
            yield return Tap(Keys.escapeKey);
            yield return StandAtShard();
            Assert.That(Hud.PromptText, Is.EqualTo("H Ramasser l'Éclat d'Aether"));
            yield return Tap(Keys.eKey);
            yield return null;
            Assert.That(Interactor.IsGathering, Is.False);
            yield return Tap(Keys.hKey);
            Assert.That(Interactor.IsGathering);
        }

        [UnityTest]
        public IEnumerator UnsavedSettingsAskAndAppliedOnesStay()
        {
            yield return Tap(Keys.escapeKey);
            Choose(Hud.Kit, "settings");
            Choose(Hud.Kit, "tab-Accessibility");
            Choose(Hud.Kit, "TextSize-2");
            Assert.That(Hud.Kit.Root.ClassListContains("text-large"), "Previewed at once");
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Settings));
            Assert.That(Hud.Kit.IsDialogOpen);
            Choose(Hud.Kit, "dialog-refuse");
            yield return null;
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Paused));
            Assert.That(Hud.Kit.Root.ClassListContains("text-normal"), "Discarded");

            Choose(Hud.Kit, "settings");
            Choose(Hud.Kit, "TextSize-2");
            Choose(Hud.Kit, "apply");
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Paused));
            Assert.That(new GameSettings(Mixer(), Store).Index(SettingId.TextSize), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator LosingTheControllerInUsePausesTheGame()
        {
            Set(Pad.leftStick, new Vector2(0f, 1f));
            yield return Seconds(0.3f);
            Unplug(Pad);
            yield return Seconds(0.1f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Paused));
            Assert.That(Motor.Speed, Is.LessThan(5f));
            yield return Tap(Keys.escapeKey);
            yield return Seconds(0.6f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            Assert.That(Motor.Speed, Is.LessThan(0.05f), "Nothing keeps moving the player");
        }

        [UnityTest]
        public IEnumerator TheInterfaceSwitchesToEnglish()
        {
            Context.Settings.Set(SettingId.Language, 1f);
            yield return StandAtShard();
            Assert.That(Hud.PromptText, Is.EqualTo("E Gather the Aether Shard"));
        }

        private static UnityEngine.Audio.AudioMixer Mixer() =>
            Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).First(s => s.outputAudioMixerGroup != null).outputAudioMixerGroup.audioMixer;
    }
}
