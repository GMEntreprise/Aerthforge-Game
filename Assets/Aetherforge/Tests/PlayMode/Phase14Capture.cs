using System.Collections;
using Aetherforge.Domain.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Fixed review views of phases 1.4 to 1.7 in Unity: same places, angles and hours on every run, so that each change
    /// is compared with the one before. Folder: AETHERFORGE_VISUAL_QA_FOLDER (Avant, then Apres).
    /// </summary>
    [Explicit]
    public sealed class Phase14Capture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase14/Apres";

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(Weather.Clear);
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            clock.MinuteOfDay = 11f * 60f;

            yield return StandAt(0f, -6f, 0f);
            Look(0f, 12f);
            yield return Seconds(1f);
            yield return camera.Shoot("01_fontaine_sud");

            yield return StandAt(5.5f, 3f, 250f);
            Look(250f, 18f);
            yield return Seconds(1f);
            yield return camera.Shoot("02_fontaine_est");

            clock.MinuteOfDay = 22.5f * 60f;
            yield return StandAt(0f, -6f, 0f);
            Look(0f, 12f);
            yield return Seconds(1.2f);
            yield return camera.Shoot("03_fontaine_nuit");

            clock.MinuteOfDay = 12f * 60f;
            yield return StandAt(-9f, 1.5f, 270f);
            Look(270f, 10f);
            yield return Seconds(1f);
            yield return camera.Shoot("04_auberge_facade");

            yield return StandAt(-4.6f, 0.6f, 300f);
            Look(300f, 15f);
            yield return Seconds(1f);
            yield return camera.Shoot("05_banc_place");
        }
    }
}
