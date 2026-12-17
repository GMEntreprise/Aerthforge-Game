using System.Collections;
using System.Linq;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.7G on the real scene: the stable's dog and the inn's cat live on the town's NavMesh.</summary>
    public sealed class AnimalTests : BrumevalSession
    {
        private static TownAnimal Animal(string id) => Object.FindObjectsByType<TownAnimal>(FindObjectsInactive.Exclude).Single(a => a.Id == id);

        [UnityTest, Timeout(120000)]
        public IEnumerator TheDogAndTheCatWalkOnTheNavMeshAroundTheirHomes()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f;
            yield return Seconds(20f);
            foreach (string id in new[] { "animal.dog", "animal.cat" })
            {
                TownAnimal animal = Animal(id);
                Assert.That(animal.GetComponent<NavMeshAgent>().isOnNavMesh, id + " is on the NavMesh");
                Transform home = GameObject.Find("Life/Animals/" + (id == "animal.dog" ? "home.stable" : "home.inn")).transform;
                Assert.That(Vector3.Distance(animal.transform.position, home.position), Is.LessThan(8f), id + " stays around its home");
            }
            Transform room = GameObject.Find("World/Village/Inn/Taproom").transform;
            Vector3 cat = room.InverseTransformPoint(Animal("animal.cat").transform.position);
            Assert.That(Mathf.Abs(cat.x) < 4f && Mathf.Abs(cat.z) < 5f, "The cat keeps to the taproom, at " + cat);
            Assert.That(Context.State.Life.Animals.Count, Is.EqualTo(2), "One identity each");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ADogThatTrustsThePlayerComesCloser()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f;
            Object.FindAnyObjectByType<World.VillageLife>().enabled = false;
            TownAnimal dog = Animal("animal.dog");
            yield return Seconds(1f);
            Vector3 near = dog.transform.position + Vector3.right * 1.2f;
            yield return StandAt(near.x, near.z, 270f);
            for (int i = 0; i < 4; i++) dog.State.Bond.Pet(1000f + 100f * i);
            Assert.That(dog.State.Bond.Trust, Is.GreaterThan(0.12f));
            Vector3 away = dog.transform.position + Vector3.forward * 6f;
            yield return StandAt(away.x, away.z, 180f);
            float before = Vector3.Distance(dog.transform.position, Position);
            yield return Seconds(8f);
            Assert.That(Vector3.Distance(dog.transform.position, Position), Is.LessThan(before - 1.5f), "It came to the player");
        }
    }
}
