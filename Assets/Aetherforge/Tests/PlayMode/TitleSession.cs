using System.Collections;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Title;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Starts on the title screen, with no save unless the test prepares one.</summary>
    public abstract class TitleSession : DrivenSession
    {
        protected TitleScreen Title;
        protected GameContext Context => GameContext.Current;
        protected CreatorScreen Creator => Title.Creator;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Begin();
            Prepare();
            yield return OpenTitle();
        }

        [UnityTearDown]
        public IEnumerator Restore() => End();

        protected virtual void Prepare() { }

        protected IEnumerator OpenTitle()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            Title = Object.FindAnyObjectByType<TitleScreen>();
            yield return Seconds(0.3f);
        }

        protected static IEnumerator UntilScene(string name)
        {
            float limit = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > limit) NUnit.Framework.Assert.Fail("The scene " + name + " did not load");
                yield return null;
            }
            yield return Seconds(0.5f);
        }
    }
}
