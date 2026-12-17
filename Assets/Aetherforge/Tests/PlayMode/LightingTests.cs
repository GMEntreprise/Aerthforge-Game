using System.Collections;
using System.Linq;
using System.Text;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 1.6G on the real scene: one main directional light through the whole day, and a picture that stays
    /// readable at every hour (not a uniform wash, not burnt, not black), on the square, under the gate's arch at 08:07
    /// and at dawn 06:01. The measures of each hour are written to Logs/Lighting.csv.
    /// </summary>
    public sealed class LightingTests : BrumevalSession
    {
        private Texture2D _image;
        private RenderTexture _target;

        private (float mean, float spread, float burnt, float black) Measure()
        {
            _target ??= new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _image ??= new Texture2D(320, 180, TextureFormat.RGB24, false);
            View.targetTexture = _target;
            View.Render();
            RenderTexture.active = _target;
            _image.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
            RenderTexture.active = null;
            View.targetTexture = null;
            float[] l = _image.GetPixels().Select(c => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b).ToArray();
            float mean = l.Average();
            float spread = Mathf.Sqrt(l.Select(v => (v - mean) * (v - mean)).Average());
            return (mean, spread, l.Count(v => v > 0.98f) / (float)l.Length, l.Count(v => v < 0.01f) / (float)l.Length);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator OneMainLightAndAReadablePictureAtEveryHour()
        {
            Context.State.Clock.Paused = true;
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(Domain.World.Weather.Clear);
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            var csv = new StringBuilder("lieu;heure;lumiere;moyenne;ecart;brules;noirs\n");
            var failures = new StringBuilder();
            Vector3 gate = Object.FindAnyObjectByType<Interaction.TownGate>().transform.position;
            var views = new (string place, Vector3 at, float yaw, float[] hours)[]
            {
                ("place", new Vector3(0f, 0f, -7f), 0f, Enumerable.Range(0, 24).Select(h => (float)h).Concat(new[] { 6f + 1f / 60f, 17.5667f, 18.5f }).ToArray()),
                ("arche", new Vector3(gate.x, 0f, gate.z - 1.2f), 0f, new[] { 8f + 7f / 60f, 6f + 1f / 60f, 12f })
            };
            foreach (var view in views)
            {
                yield return StandAt(view.at.x, view.at.z, view.yaw);
                Look(view.yaw, 8f);
                foreach (float hour in view.hours)
                {
                    Context.State.Clock.MinuteOfDay = hour * 60f;
                    yield return Seconds(0.4f);
                    Light[] directional = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional && l.enabled).ToArray();
                    if (directional.Length != 1 || RenderSettings.sun != directional[0])
                        failures.AppendLine($"{view.place} {hour:0.00}: {directional.Length} directional lights on");
                    var (mean, spread, burnt, black) = Measure();
                    csv.AppendLine($"{view.place};{hour:0.00};{(RenderSettings.sun != null ? RenderSettings.sun.name : "-")};{mean:0.000};{spread:0.000};{burnt:0.000};{black:0.000}");
                    // A dark night is right; a black or burnt or uniform frame is not.
                    if (spread < 0.015f) failures.AppendLine($"{view.place} {hour:0.00}: uniform picture (spread {spread:0.000})");
                    if (burnt > 0.05f) failures.AppendLine($"{view.place} {hour:0.00}: {burnt:P0} burnt");
                    if (black > 0.6f) failures.AppendLine($"{view.place} {hour:0.00}: {black:P0} black");
                }
            }
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/Lighting.csv", csv.ToString());
            Object.Destroy(_image);
            _target.Release();
            Assert.That(failures.ToString(), Is.Empty);
        }
    }
}
