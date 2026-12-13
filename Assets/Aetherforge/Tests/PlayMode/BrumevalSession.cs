using System.Collections;
using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Loads a fresh Brumeval for each test and drives it through simulated devices only.</summary>
    public abstract class BrumevalSession
    {
        // Owned rather than inherited: Unity runs [UnitySetUp] before an inherited [SetUp].
        private readonly InputTestFixture _devices = new InputTestFixture();
        protected static readonly ItemId Shard = new ItemId("resource.aether_shard");

        private static readonly string[] PreferenceKeys = { "settings.volume", "settings.music", "settings.sensitivity" };
        private readonly float?[] _preferences = new float?[PreferenceKeys.Length];

        protected Keyboard Keys;
        protected Mouse Pointer;
        protected Gamepad Pad;
        protected PlayerMotor Motor;
        protected PlayerInteractor Interactor;
        protected GameFlow Flow;
        protected GameHud Hud;
        protected GameInstaller Game;
        protected ResourcePickup Pickup;
        protected CinemachineOrbitalFollow Orbit;
        protected Camera View;

        protected Vector3 Position => Motor.transform.position;
        protected int Shards => Game.Inventory.QuantityOf(Shard);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            for (int i = 0; i < PreferenceKeys.Length; i++)
                _preferences[i] = PlayerPrefs.HasKey(PreferenceKeys[i]) ? PlayerPrefs.GetFloat(PreferenceKeys[i]) : (float?)null;
            _devices.Setup();
            Keys = InputSystem.AddDevice<Keyboard>();
            Pointer = InputSystem.AddDevice<Mouse>();
            Pad = InputSystem.AddDevice<Gamepad>();
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Brumeval", LoadSceneMode.Single);
            Motor = Object.FindAnyObjectByType<PlayerMotor>();
            Interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            Flow = Object.FindAnyObjectByType<GameFlow>();
            Hud = Object.FindAnyObjectByType<GameHud>();
            Game = Object.FindAnyObjectByType<GameInstaller>();
            Pickup = Object.FindAnyObjectByType<ResourcePickup>();
            Orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
            View = Camera.main;
            yield return Seconds(0.5f);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureDeltaTime = 0f;
            for (int i = 0; i < PreferenceKeys.Length; i++)
            {
                if (_preferences[i].HasValue) PlayerPrefs.SetFloat(PreferenceKeys[i], _preferences[i].Value);
                else PlayerPrefs.DeleteKey(PreferenceKeys[i]);
            }
            // Leave the world before the fixture removes the devices it listens to.
            Scene empty = SceneManager.CreateScene("Empty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync("Brumeval");
            _devices.TearDown();
        }

        protected void Press(ButtonControl button) => _devices.Press(button);
        protected void Release(ButtonControl button) => _devices.Release(button);
        protected void Set(StickControl stick, Vector2 value) => _devices.Set(stick, value);
        protected void MovePointer(Vector2 delta) => _devices.Move(Pointer.position, Pointer.position.ReadValue() + delta, delta);

        protected static IEnumerator Seconds(float duration)
        {
            for (float t = 0f; t < duration; t += 1f / 60f) yield return null;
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

        /// <summary>Puts the player on the ground at a place, with the camera looking along the given yaw.</summary>
        protected IEnumerator StandAt(float x, float z, float yaw)
        {
            float top = Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, z)) + Terrain.activeTerrain.transform.position.y;
            Motor.Teleport(new Vector3(x, top + 0.1f, z));
            Motor.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Look(yaw);
            yield return Seconds(0.8f);
            Assert.That(Motor.IsGrounded, "The player should be standing at " + x + ", " + z);
        }

        protected void Look(float yaw, float? pitch = null)
        {
            Orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, yaw);
            if (pitch.HasValue) Orbit.VerticalAxis.Value = pitch.Value;
        }

        /// <summary>South of the crystal, facing it, within reach.</summary>
        protected IEnumerator StandAtShard()
        {
            Vector3 p = Pickup.transform.position;
            yield return StandAt(p.x - 0.3f, p.z - 1.3f, 10f);
        }
    }
}
