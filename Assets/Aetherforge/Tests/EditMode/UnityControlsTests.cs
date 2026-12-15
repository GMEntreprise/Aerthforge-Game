using System.Linq;
using Aetherforge.Session;
using Aetherforge.Settings;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace Aetherforge.Tests
{
    public sealed class UnityControlsTests
    {
        private InputActionAsset _authored;
        private MemoryStore _store;
        private InputBindings _controls;

        [SetUp]
        public void SetUp()
        {
            _authored = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Aetherforge/Content/Input/AetherforgeControls.inputactions");
            _store = new MemoryStore();
            _controls = new InputBindings(_authored, _store);
        }

        [TearDown]
        public void TearDown() => _controls.Dispose();

        private BindingSlot Slot(string action, string group = InputBindings.Keyboard) => Slot(_controls, action, group);
        private static BindingSlot Slot(InputBindings controls, string action, string group = InputBindings.Keyboard) => controls.Slots(group).First(s => s.Action.name == action);

        [Test]
        public void NoTwoCommandsShareAControlByDefault()
        {
            foreach (string group in new[] { InputBindings.Keyboard, InputBindings.Gamepad })
                foreach (BindingSlot slot in _controls.Slots(group).ToArray())
                    Assert.That(_controls.ConflictOf(slot, slot.Path), Is.Null, slot.Action.name + " on " + group);
        }

        [Test]
        public void AConflictIsDetectedAndSwappedWithoutLosingACommand()
        {
            BindingSlot jump = Slot("Jump"), interact = Slot("Interact");
            string before = jump.Path, wanted = interact.Path;
            BindingSlot? conflict = _controls.ConflictOf(jump, wanted);
            Assert.That(conflict.HasValue && conflict.Value.Equals(interact));
            _controls.Swap(jump, interact, wanted);
            Assert.That(Slot("Jump").Path, Is.EqualTo(wanted));
            Assert.That(Slot("Interact").Path, Is.EqualTo(before));
        }

        [Test]
        public void ATapAndAHoldShareAButtonButAPlainPressDoesNot()
        {
            BindingSlot greet = Slot("Greet", InputBindings.Gamepad), wheel = Slot("GestureWheel", InputBindings.Gamepad);
            Assert.That(greet.Path, Is.EqualTo(wheel.Path), "Tap the left trigger to greet, hold it for the gesture wheel");
            Assert.That(_controls.ConflictOf(greet, greet.Path), Is.Null);
            Assert.That(_controls.ConflictOf(Slot("Jump", InputBindings.Gamepad), greet.Path), Is.Not.Null, "A plain press on that trigger would clash");
        }

        [Test]
        public void PauseCannotBeTakenByAnotherCommand()
        {
            BindingSlot? conflict = _controls.ConflictOf(Slot("Jump"), "<Keyboard>/escape");
            Assert.That(conflict.HasValue && InputBindings.IsFixed(conflict.Value));
            Assert.That(_controls.Slots(InputBindings.Keyboard).Any(s => s.Action.name == "Pause"), Is.False);
            Assert.That(_controls.Slots(InputBindings.Keyboard).Concat(_controls.Slots(InputBindings.Gamepad)).All(s => s.Action.actionMap.name == "Gameplay"), "Menu navigation stays available");
        }

        [Test]
        public void ChangesSurviveANewSessionAndLeaveTheAuthoredAssetAlone()
        {
            string authored = _authored.ToJson();
            _controls.Set(Slot("Jump"), "<Keyboard>/v");
            using (var next = new InputBindings(_authored, _store)) Assert.That(Slot(next, "Jump").Path, Is.EqualTo("<Keyboard>/v"));
            Assert.That(_authored.ToJson(), Is.EqualTo(authored));
            Assert.That(_authored.FindAction("Gameplay/Jump").bindings.All(b => b.overridePath == null));
        }

        [Test]
        public void RestoringOneDeviceKeepsTheOther()
        {
            string original = Slot("Jump").Path;
            _controls.Set(Slot("Jump"), "<Keyboard>/v");
            _controls.Set(Slot("Crouch", InputBindings.Gamepad), "<Gamepad>/buttonWest");
            _controls.RestoreAll(InputBindings.Keyboard);
            Assert.That(Slot("Jump").Path, Is.EqualTo(original));
            Assert.That(Slot("Crouch", InputBindings.Gamepad).Path, Is.EqualTo("<Gamepad>/buttonWest"));
        }

        [Test]
        public void SettingsRevertSaveAndRestore()
        {
            UnityEngine.Audio.AudioMixer mixer = AssetDatabase.LoadAssetAtPath<Audio.SoundBank>("Assets/Aetherforge/Settings/Audio/SoundBank.asset").Mixer;
            var settings = new GameSettings(mixer, _store);
            settings.Set(SettingId.FieldOfView, 70f);
            Assert.That(settings.IsDirty);
            settings.Revert();
            Assert.That(settings.IsDirty, Is.False);
            settings.Set(SettingId.FieldOfView, 70f);
            settings.Save();
            Assert.That(new GameSettings(mixer, _store)[SettingId.FieldOfView], Is.EqualTo(70f));
            settings.RestoreDefaults(SettingSection.Camera);
            Assert.That(settings[SettingId.FieldOfView], Is.Not.EqualTo(70f));
        }
    }
}
