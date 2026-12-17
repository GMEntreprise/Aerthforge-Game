using System.Collections;
using Aetherforge.Domain.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>17/12: Aubin looked black and speckled in the village. Close views of him on the square, front and back.</summary>
    public sealed class AubinLookCapture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Aubin";

        [UnityTest, Timeout(300000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;
            clock.MinuteOfDay = 11.5f * 60f;
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            yield return StandAt(0f, -9.5f, 0f);
            foreach ((float yaw, string name) in new[] { (180f, "01_aubin_dos"), (0f, "02_aubin_face"), (90f, "03_aubin_profil") })
            {
                Look(yaw, 8f);
                MoveZoom(4);
                yield return Seconds(1f);
                yield return camera.Shoot(name);
            }
            Assert.Pass();
        }
    }
}
