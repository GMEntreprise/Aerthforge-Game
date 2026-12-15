using System.Collections;
using Aetherforge.Domain.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Fixed review views of the phase 2.8 graphics work: the same places, angles and hours every run, so that each
    /// rendering change is compared with the one before. The folder comes from AETHERFORGE_VISUAL_QA_FOLDER.
    /// </summary>
    [Explicit]
    public sealed class GraphicsCapture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase028/Apres";

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;

            clock.MinuteOfDay = 15f * 60f;
            yield return StandAt(-0.75f, -28f, 0f);
            Look(0f, 9f);
            yield return Seconds(0.8f);
            yield return camera.Shoot("01_entree_sud");

            yield return StandAt(0f, -9.5f, 5f);
            yield return Seconds(0.5f);
            yield return camera.Shoot("02_place_bethel");

            yield return StandAt(-1.5f, -14f, 10f);
            Look(10f, 8f);
            foreach ((float hour, string name) in new[] { (7f, "03_village_matin"), (12f, "04_village_midi"), (19f, "05_village_couchant"), (23f, "06_village_nuit") })
            {
                clock.MinuteOfDay = hour * 60f;
                yield return Seconds(1.2f);
                yield return camera.Shoot(name);
            }

            clock.MinuteOfDay = 16f * 60f;
            yield return StandAt(4f, 15f, 0f);
            Look(0f, 6f);
            yield return Seconds(1f);
            yield return camera.Shoot("07_pont_riviere");

            yield return StandAt(-30f, 60f, 200f);
            Look(200f, 4f);
            yield return Seconds(1f);
            yield return camera.Shoot("08_foret");

            yield return StandAt(0f, -60f, 0f);
            Look(0f, 18f);
            MoveZoom(-8);
            yield return Seconds(1.5f);
            yield return camera.Shoot("09_vallee");
        }
    
        /// <summary>The sky over the valley through one day, from the same spot: tuning the atmosphere.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator SkyThroughTheDay()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder + "/Ciel");
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            yield return StandAt(0f, -60f, 0f);
            Look(0f, -4f);
            foreach (float hour in new[] { 5.5f, 6.5f, 8f, 12f, 17f, 18.6f, 19.5f, 23f })
            {
                clock.MinuteOfDay = hour * 60f;
                yield return Seconds(0.6f);
                yield return camera.Shoot("ciel_" + ((int)(hour * 10)).ToString("000"), 960, 540);
            }
        }
    }
}
