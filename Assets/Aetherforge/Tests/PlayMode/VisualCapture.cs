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
            Click("settings");
            yield return Seconds(0.4f);
            yield return Shoot("12f_parametres");
            yield return Tap(Keys.escapeKey);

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

        private void Click(string button)
        {
            VisualElement target = Hud.GetComponent<UIDocument>().rootVisualElement.Q<Button>(button);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = target;
                target.SendEvent(submit);
            }
        }

        private IEnumerator Shoot(string name, int width = 1920, int height = 1080)
        {
            PanelSettings panel = Hud.GetComponent<UIDocument>().panelSettings;
            var ui = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            bool clear = panel.clearColor;
            Color clearValue = panel.colorClearValue;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            panel.targetTexture = ui;
            View.targetTexture = world;
            // Interface transitions follow real time: hold the simulation still while they finish.
            Time.captureDeltaTime = 1e-5f;
            yield return new WaitForSecondsRealtime(0.45f);
            Time.captureDeltaTime = 1f / 60f;
            View.Render();
            Color[] scene = Read(world), overlay = Read(ui);
            // The panel writes premultiplied colour, blended here in linear space like the player does.
            for (int i = 0; i < scene.Length; i++)
            {
                Color o = overlay[i];
                if (o.a <= 0f) continue;
                scene[i] = (scene[i].linear * (1f - o.a) + o.linear).gamma;
                scene[i].a = 1f;
            }
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.SetPixels(scene);
            File.WriteAllBytes(Folder + "/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            View.targetTexture = null;
            panel.targetTexture = null;
            panel.clearColor = clear;
            panel.colorClearValue = clearValue;
            ui.Release();
            world.Release();
            yield return null;
        }

        private static Color[] Read(RenderTexture source)
        {
            RenderTexture.active = source;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = null;
            Color[] pixels = copy.GetPixels();
            Object.Destroy(copy);
            return pixels;
        }
    }
}
