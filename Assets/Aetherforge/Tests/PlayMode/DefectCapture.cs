using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Reproduces the defects reported on 15/12 from the player's own camera (explicit, for review).</summary>
    [Explicit]
    public sealed class DefectCapture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Defauts";

        [UnityTest, Timeout(300000)]
        public IEnumerator Capture()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 16.7f * 60f;
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            // The river where it meets the wall, east and west, seen from inside the town.
            foreach ((float x, float z, float yaw, string name) in new[] { (24f, 26.5f, 75f, "riviere_mur_est"), (-28f, 28f, 285f, "riviere_mur_ouest") })
            {
                yield return StandAt(x, z, yaw);
                Look(yaw, 6f);
                yield return Seconds(0.8f);
                yield return camera.Shoot(name);
            }
            // The wagon in the square: climb on it.
            Transform wagon = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Prop_Wagon")) wagon = t;
            Assert.That(wagon, Is.Not.Null);
            Vector3 w = wagon.position;
            Motor.Teleport(w + Vector3.up * 2f);
            yield return Seconds(1.2f);
            Look(200f, 35f);
            yield return Seconds(0.4f);
            yield return camera.Shoot("charrette");
            Debug.Log("DEFECT wagon feet " + Position.y + " wagon root " + w.y);
            // The jar in both hands, from the front and from the side.
            Aetherforge.Interaction.WorldObject jar = null;
            foreach (Aetherforge.Interaction.WorldObject o in Object.FindObjectsByType<Aetherforge.Interaction.WorldObject>(FindObjectsSortMode.None))
                if (o.Id.StartsWith("object.jar.") && (jar == null || (o.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude < (jar.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude)) jar = o;
            Vector3 at = jar.transform.position + Vector3.back * 1.2f;
            yield return StandAt(at.x, at.z, 0f);
            yield return Tap(Keys.eKey);
            yield return Seconds(1f);
            foreach ((float yaw, string name) in new[] { (180f, "jarre_face"), (90f, "jarre_profil") })
            {
                Look(yaw, 10f);
                yield return Seconds(0.6f);
                yield return camera.Shoot(name);
            }
        }
    }
}
