using System.Collections;
using Aetherforge.Domain.World;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Review views of phase 1.7 in Unity: the stable, Silex, riding. Folder: AETHERFORGE_VISUAL_QA_FOLDER.</summary>
    [Explicit]
    public sealed class Phase17Capture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase17";

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            Context.State.Clock.Paused = true;
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(Weather.Clear);
            Context.State.Clock.MinuteOfDay = 15f * 60f;
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            Horse silex = Object.FindAnyObjectByType<Horse>();
            Transform h = silex.transform;
            // From the road, east of the stable's open side.
            Vector3 front = h.position + h.forward * 7f - h.right * 2.5f;
            yield return StandAt(front.x, front.z, Quaternion.LookRotation(h.position - front).eulerAngles.y);
            Look(Quaternion.LookRotation(h.position - front).eulerAngles.y, 12f);
            yield return Seconds(1f);
            yield return camera.Shoot("01_ecurie_silex");
            Vector3 side = h.position + h.right * 1.15f;
            yield return StandAt(side.x, side.z, Quaternion.LookRotation(-h.right).eulerAngles.y);
            silex.Complete();
            yield return Seconds(1f);
            Look(h.eulerAngles.y);
            yield return Hold(4f, Keys.wKey);
            Look(h.eulerAngles.y + 150f, 10f);
            yield return Seconds(0.6f);
            yield return camera.Shoot("02_en_selle");
            yield return Hold(3f, Keys.wKey);
            Look(h.eulerAngles.y + 120f, 10f);
            yield return Seconds(0.6f);
            yield return camera.Shoot("03_monte_cour");
        }
    }
}
