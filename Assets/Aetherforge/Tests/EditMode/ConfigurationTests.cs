using System.Collections.Generic;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;

namespace Aetherforge.Tests
{
    public sealed class ConfigurationTests
    {
        [TestCase("Male")]
        [TestCase("Female")]
        public void TravelTunicReachesBelowTheHipWithoutLosingItsFitMorph(string body)
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
                "Assets/Aetherforge/Content/Characters/Player/Body_" + body + ".fbx");
            var parts = model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
            var torso = System.Array.Find(parts, part => part.name == "Apprentice_Torso");
            var pelvis = torso.bones[System.Array.FindIndex(torso.bones, bone => bone.name == "pelvis")];
            var mesh = torso.sharedMesh;
            var bounds = mesh.bounds;
            float hem = float.PositiveInfinity;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = bounds.center + UnityEngine.Vector3.Scale(bounds.extents, new UnityEngine.Vector3(
                    (corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
                hem = System.Math.Min(hem, torso.transform.TransformPoint(point).y);
            }
            Assert.That(pelvis.position.y - hem, Is.InRange(0.09f, 0.24f), "Tail of the travel tunic below the pelvis");
            Assert.That(mesh.GetBlendShapeIndex("Size"), Is.GreaterThanOrEqualTo(0));
        }

        [TestCase("Male")]
        [TestCase("Female")]
        public void AubinAssetsKeepTheFaceRigAndProvideCloseupGeometry(string body)
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
                "Assets/Aetherforge/Content/Characters/Player/Body_" + body + ".fbx");
            Assert.That(model.GetComponent<UnityEngine.Animator>().avatar.isHuman, Is.True);
            var parts = model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
            var head = System.Array.Find(parts, part => part.name == "Skin_Head").sharedMesh;
            var hair = System.Array.Find(parts, part => part.name == "Hair_Short").sharedMesh;
            Assert.That(head.GetBlendShapeIndex("Face_Angular"), Is.GreaterThanOrEqualTo(0));
            Assert.That(head.GetBlendShapeIndex("Blink"), Is.GreaterThanOrEqualTo(0));
            Assert.That(head.vertexCount, Is.InRange(5000, 16000), "Subdivided face within the close-up mesh budget");
            Assert.That(hair.vertexCount, Is.InRange(1800, 6500), "Refined short hairstyle within the close-up mesh budget");
        }

        [Test]
        public void ProjectSettingsAreValid() => Assert.That(Validation.Project(), Is.Empty);

        [Test]
        public void ContentIsValid() => Assert.That(Validation.Content(), Is.Empty);

        [Test]
        public void SceneIsFullyWired()
        {
            EditorSceneManager.OpenScene("Assets/Aetherforge/Scenes/World/Brumeval.unity");
            List<string> problems = Validation.Scene();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Assert.That(problems, Is.Empty);
        }
    
        [Test]
        public void TitleSceneIsComplete()
        {
            EditorSceneManager.OpenScene("Assets/Aetherforge/Scenes/Title/Title.unity");
            List<string> problems = Validation.TitleScene();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Assert.That(problems, Is.Empty);
        }
    }
}
