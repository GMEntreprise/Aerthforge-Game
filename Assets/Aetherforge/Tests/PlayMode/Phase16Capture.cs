using System.Collections;
using Aetherforge.Domain.Life;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Review views of phase 1.6 in Unity (gate, water, light). Folder: AETHERFORGE_VISUAL_QA_FOLDER.</summary>
    [Explicit]
    public sealed class Phase16Capture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase16";

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            Context.State.Clock.Paused = true;
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(Weather.Clear);
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            Context.State.Clock.MinuteOfDay = 16f * 60f;
            TownGate gate = Object.FindAnyObjectByType<TownGate>();
            Vector3 c = gate.transform.position;

            yield return StandAt(c.x, c.z - 6f, 0f);
            Look(0f, 10f);
            yield return Seconds(1f);
            yield return camera.Shoot("01_portail_ouvert_exterieur");
            gate.Complete();
            yield return Seconds(4f);
            yield return camera.Shoot("02_portail_ferme_exterieur");
            yield return StandAt(c.x, c.z + 6f, 180f);
            Look(180f, 10f);
            yield return Seconds(1f);
            yield return camera.Shoot("03_portail_ferme_cour");
            gate.Complete();
            yield return Seconds(1.6f);
            yield return camera.Shoot("04_portail_mi_course");
        }
    }
}
