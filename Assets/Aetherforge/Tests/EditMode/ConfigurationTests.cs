using System.Collections.Generic;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;

namespace Aetherforge.Tests
{
    public sealed class ConfigurationTests
    {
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
