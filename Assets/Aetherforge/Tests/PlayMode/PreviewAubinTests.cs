using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 17/12: the title menu showed the old modular character instead of Aubin. The menu's preview (and the book's)
    /// shows the realistic Aubin the player plays; the creator alone keeps the modular body, which it dresses.
    /// </summary>
    public sealed class PreviewAubinTests : TitleSession
    {
        [UnityTest]
        public IEnumerator TheMenuShowsTheRealisticAubinTheCreatorTheModularBody()
        {
            Assert.That(Title.Stage.View.IsRealistic, "The menu's preview shows the realistic Aubin");
            Title.Creator.Open(Session.GameContext.DefaultName, Context.Assets.Characters.Schema.Default, null);
            yield return Seconds(0.3f);
            Assert.That(Title.Stage.View.IsRealistic, Is.False, "The creator dresses the modular body");
        }
    }
}
