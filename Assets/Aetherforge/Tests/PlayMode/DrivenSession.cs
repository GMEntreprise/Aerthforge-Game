using System.Collections;
using System.IO;
using System.Linq;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Simulated devices, a throw-away save folder and preferences kept in memory: the player's own files are never touched.</summary>
    public abstract class DrivenSession
    {
        // Owned rather than inherited: Unity runs [UnitySetUp] before an inherited [SetUp].
        private readonly InputTestFixture _devices = new InputTestFixture();

        protected Keyboard Keys;
        protected Mouse Pointer;
        protected Gamepad Pad;
        protected string SaveFolder;
        protected MemoryStore Store;

        protected string SaveFile => Directory.Exists(SaveFolder) ? Directory.GetFiles(SaveFolder).OrderBy(f => f.Length).FirstOrDefault() : null;

        protected void Begin()
        {
            SaveFolder = Path.Combine(Application.temporaryCachePath, "AetherforgeTests", Path.GetRandomFileName());
            Store = new MemoryStore();
            Store.SetNumber(SettingsCatalog.Of(SettingId.Language).StoreKey, 0f);
            // Sessions start as a returning player who has seen the welcome; the onboarding tests clear it.
            Store.SetNumber(Aetherforge.Presentation.GameHud.WelcomeSeen, 1f);
            GameContext.Isolate(SaveFolder, Store);
            _devices.Setup();
            Keys = InputSystem.AddDevice<Keyboard>();
            Pointer = InputSystem.AddDevice<Mouse>();
            Pad = InputSystem.AddDevice<Gamepad>();
            Time.captureDeltaTime = 1f / 60f;
        }

        /// <summary>Leaves the world before the fixture removes the devices it listens to.</summary>
        protected IEnumerator End()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            Scene previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty" + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(previous);
            GameContext.Release();
            _devices.TearDown();
            if (Directory.Exists(SaveFolder)) Directory.Delete(SaveFolder, true);
        }

        protected void Press(ButtonControl button) => _devices.Press(button);
        /// <summary>Changes the character a key types, as a different keyboard layout does (AZERTY, QWERTZ...).</summary>
        protected void LabelKey(Key key, string character) => _devices.SetKeyInfo(key, character);
        protected void Release(ButtonControl button) => _devices.Release(button);
        protected void Set(StickControl stick, Vector2 value) => _devices.Set(stick, value);
        protected void MovePointer(Vector2 delta) => _devices.Move(Pointer.position, Pointer.position.ReadValue() + delta, delta);
        /// <summary>The mouse moved by this many pixels during the current frame (what the look action reads).</summary>
        protected void SetPointerDelta(Vector2 delta) => _devices.Set(Pointer.delta, delta);
        protected void SetWheel(float value) => _devices.Set(Pointer.scroll, new Vector2(0f, value));
        protected void Unplug(InputDevice device) => InputSystem.RemoveDevice(device);

        protected static IEnumerator Seconds(float duration)
        {
            for (float t = 0f; t < duration; t += 1f / 60f) yield return null;
        }

        /// <summary>Menus follow real time, so that they also move while the game is paused.</summary>
        protected static IEnumerator RealSeconds(float duration)
        {
            float end = Time.realtimeSinceStartup + duration;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Forgets everything in memory, as leaving the game does. The disk and the preferences stay.</summary>
        protected IEnumerator Quit()
        {
            Scene previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Closed" + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(previous);
            GameContext.Isolate(SaveFolder, Store);
        }

        protected IEnumerator Hold(float duration, params ButtonControl[] buttons)
        {
            foreach (ButtonControl button in buttons)
            {
                Press(button);
                yield return null;
            }
            yield return Seconds(duration);
            foreach (ButtonControl button in buttons)
            {
                Release(button);
                yield return null;
            }
        }

        protected IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>Activates an element as the keyboard, the controller or a click would.</summary>
        protected static void Choose(UiKit kit, string name)
        {
            VisualElement target = kit.Root.Q(name);
            Assert.That(target, Is.Not.Null, "No element named " + name);
            Assert.That(target.enabledInHierarchy, name + " is disabled");
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = target;
                target.SendEvent(submit);
            }
        }
    }
}
