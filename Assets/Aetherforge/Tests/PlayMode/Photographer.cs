using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Writes what the player sees, world and interface together, to review images and motion frames.</summary>
    internal sealed class Photographer
    {
        private readonly UIDocument _document;
        private readonly Camera _view;
        private readonly string _folder;

        public Photographer(UIDocument document, Camera view, string folder)
        {
            _document = document;
            _view = view;
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        public IEnumerator Shoot(string name, int width = 1920, int height = 1080)
        {
            PanelSettings panel = _document.panelSettings;
            var ui = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            bool clear = panel.clearColor;
            Color clearValue = panel.colorClearValue;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            panel.targetTexture = ui;
            _view.targetTexture = world;
            // Interface transitions follow real time: hold the simulation still while they finish.
            Time.captureDeltaTime = 1e-5f;
            yield return new WaitForSecondsRealtime(0.45f);
            Time.captureDeltaTime = 1f / 60f;
            _view.Render();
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
            File.WriteAllBytes(_folder + "/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            _view.targetTexture = null;
            panel.targetTexture = null;
            panel.clearColor = clear;
            panel.colorClearValue = clearValue;
            ui.Release();
            world.Release();
            yield return null;
        }

        /// <summary>Thirty images per simulated second, assembled into a film by Tools/capture.sh.</summary>
        public IEnumerator Film(string name, float duration, int width = 1280, int height = 720)
        {
            string frames = "Logs/Films/" + name;
            if (Directory.Exists(frames)) Directory.Delete(frames, true);
            Directory.CreateDirectory(frames);
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            int count = Mathf.RoundToInt(duration * 60f);
            for (int i = 0; i < count; i++)
            {
                // The end of frame is never reached in batch mode: the picture is taken just after the previous frame.
                yield return null;
                if (i % 2 != 0) continue;
                _view.targetTexture = world;
                _view.Render();
                RenderTexture.active = world;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = null;
                _view.targetTexture = null;
                File.WriteAllBytes(frames + "/" + (i / 2).ToString("D4") + ".jpg", image.EncodeToJPG(92));
            }
            Object.Destroy(image);
            world.Release();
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
