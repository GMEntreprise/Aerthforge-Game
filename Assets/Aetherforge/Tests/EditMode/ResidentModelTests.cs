using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>3.1F: Béthel's people wear the user's rigged Tripo characters (animation-2.0).</summary>
    public sealed class ResidentModelTests
    {
        [Test]
        public void EveryResidentModelIsAConvertedRiggedCharacter()
        {
            foreach (var pair in VillageBuilder.ResidentModels)
                Assert.That(TripoCharacters.Names, Does.Contain(pair.Value), pair.Key + " wears " + pair.Value);
        }

        [Test]
        public void ThePnjFolderIsNotOfferedAsAPlayerLook()
        {
            string[] offered = CharacterModels.All().Select(m => m.id).ToArray();
            foreach (string name in CharacterModels.ResidentsOnly)
                Assert.That(offered, Does.Not.Contain(CharacterModels.Id(name)));
            Assert.That(offered.Length, Is.GreaterThanOrEqualTo(20), "the user's playable characters are in Personnaliser");
        }

        [Test]
        public void InTheSceneEachResidentShowsItsOwnRealisticBody()
        {
            EditorSceneManager.OpenScene(Paths.Scene, OpenSceneMode.Single);
            foreach (string id in VillageBuilder.ResidentModels.Keys)
            {
                string name = char.ToUpper(id[0]) + id.Substring(1);
                GameObject resident = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Select(t => t.gameObject).FirstOrDefault(g => g.name == name && g.GetComponent<World.VillageResident>() != null);
                Assert.That(resident, Is.Not.Null, name);
                Assert.That(resident.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Realistic"), name + " has its realistic body");
            }
            Assert.That(GameObject.Find("Elwen").GetComponentsInChildren<Transform>(true).Any(t => t.name == "Realistic"), "Elwen wears the guard");
        }
    }
}
