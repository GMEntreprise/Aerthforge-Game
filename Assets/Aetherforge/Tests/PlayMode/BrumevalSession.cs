using System.Collections;
using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Session;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Loads a fresh Brumeval for each test and drives it through simulated devices only.</summary>
    public abstract class BrumevalSession : DrivenSession
    {
        protected static readonly ItemId Shard = new ItemId("resource.aether_shard");

        protected PlayerMotor Motor;
        protected PlayerInteractor Interactor;
        protected GameFlow Flow;
        protected GameHud Hud;
        protected GameInstaller Game;
        protected ResourcePickup Pickup;
        protected CinemachineOrbitalFollow Orbit;
        protected Camera View;
        protected GameContext Context => Game.Context;

        protected Vector3 Position => Motor.transform.position;
        protected int Shards => Game.Inventory.QuantityOf(Shard);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Begin();
            Prepare();
            yield return SceneManager.LoadSceneAsync("Brumeval", LoadSceneMode.Single);
            yield return Reconnect();
        }

        /// <summary>Finds the actors of the valley that was just loaded.</summary>
        protected IEnumerator Reconnect()
        {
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
        public IEnumerator Restore() => End();

        /// <summary>Last moment to write a save or a preference before the valley loads.</summary>
        protected virtual void Prepare() { }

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

        /// <summary>Stands next to something, on the given side, facing it.</summary>
        protected IEnumerator StandNear(Vector3 target, Vector3 side, float distance)
        {
            Vector3 place = target + side.normalized * distance;
            yield return StandAt(place.x, place.z, Quaternion.LookRotation(-side).eulerAngles.y);
        }

        /// <summary>Scrolls the wheel towards the character.</summary>
        protected void MoveZoom(int notches) => Orbit.StartCoroutine(Scroll(notches));

        private IEnumerator Scroll(int notches)
        {
            for (int i = 0; i < Mathf.Abs(notches); i++)
            {
                SetWheel(Mathf.Sign(notches) * 120f);
                yield return null;
                SetWheel(0f);
                yield return null;
            }
        }

        /// <summary>Answers once the choices accept it: that short delay follows real time.</summary>
        protected IEnumerator Answer(int index)
        {
            float limit = Time.realtimeSinceStartup + 5f;
            yield return null;
            while (!(Hud.Kit.Root.Q("choice-" + index)?.enabledInHierarchy ?? false))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "The answer " + index + " never became available");
                yield return null;
            }
            Choose(Hud.Kit, "choice-" + index);
            yield return null;
        }

        /// <summary>South of the crystal, facing it, within reach.</summary>
        protected IEnumerator StandAtShard()
        {
            Vector3 p = Pickup.transform.position;
            yield return StandAt(p.x - 0.3f, p.z - 1.3f, 10f);
        }
    }
}
