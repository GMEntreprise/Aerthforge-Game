using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Plays through the valley and writes the review images. Explicit: run with Tools/capture.sh.</summary>
    [Explicit]
    public sealed class VisualCapture : BrumevalSession
    {
        private const string Folder = "Documentation/VisualQA";

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            Directory.CreateDirectory(Folder);
            yield return Seconds(1.5f);
            yield return Shoot("01_arrivee");
            yield return StandAt(-0.5f, -9.5f, 5f);
            yield return Shoot("02_place");
            yield return StandAt(1.5f, -24f, 200f);
            Look(30f, 4f);
            Orbit.Radius = 2.5f;
            yield return Seconds(1f);
            yield return Shoot("03_personnage");

            yield return StandAt(2.5f, -36f, 0f);
            Set(Pad.leftStick, new Vector2(0f, 0.45f));
            yield return Seconds(1.1f);
            yield return Shoot("04_marche");
            Set(Pad.leftStick, Vector2.zero);
            yield return StandAt(2.5f, -33f, 60f);
            Look(0f, 8f);
            Press(Keys.dKey);
            yield return null;
            Press(Keys.leftShiftKey);
            yield return Seconds(0.55f);
            yield return Shoot("05_course");
            yield return Tap(Keys.spaceKey);
            yield return Seconds(0.25f);
            yield return Shoot("05b_saut");
            Release(Keys.dKey);
            yield return null;
            Release(Keys.leftShiftKey);

            yield return StandAt(4.5f, 33.5f, 8f);
            yield return Shoot("06_foret");
            yield return StandAt(-2.5f, 19.5f, 62f);
            yield return Shoot("07_pont_ruisseau");
            yield return StandAt(8.5f, -3.5f, 95f);
            yield return Shoot("08_atelier");
            yield return StandAt(5f, 39f, 8f);
            yield return Shoot("09_arche");
            yield return StandAtShard();
            Look(48f, 14f);
            yield return Seconds(0.6f);
            yield return Shoot("10_ressource");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.55f);
            yield return Shoot("11a_recolte");
            yield return Seconds(0.6f);
            yield return Shoot("11_ramassage");
            yield return Tap(Keys.iKey);
            yield return Seconds(0.6f);
            yield return Shoot("12_inventaire");
            yield return Shoot("12b_inventaire_21x9", 2560, 1080);
            yield return Shoot("12c_inventaire_16x10", 1440, 900);
            yield return Shoot("12d_inventaire_720p", 1280, 720);
            yield return Tap(Keys.iKey);
            yield return Tap(Keys.escapeKey);
            yield return Seconds(0.6f);
            yield return Shoot("12e_pause");
            Choose(Hud.Kit, "settings");
            yield return Seconds(0.4f);
            yield return Shoot("12f_parametres");
            yield return Tap(Keys.escapeKey);
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(Domain.Flow.GameMode.Exploring));

            yield return StandAt(-40f, -20.5f, 68f);
            yield return Shoot("13_point_de_vue");
            int quality = QualitySettings.GetQualityLevel();
            yield return StandAt(-1.5f, -47f, 0f);
            QualitySettings.SetQualityLevel(0, true);
            yield return Seconds(0.5f);
            yield return Shoot("14_qualite_basse");
            QualitySettings.SetQualityLevel(2, true);
            yield return Seconds(0.5f);
            yield return Shoot("15_qualite_haute");
            QualitySettings.SetQualityLevel(quality, true);
        }

        private IEnumerator Shoot(string name, int width = 1920, int height = 1080) => new Photographer(Hud.GetComponent<UIDocument>(), View, Folder).Shoot(name, width, height);
    }
}
