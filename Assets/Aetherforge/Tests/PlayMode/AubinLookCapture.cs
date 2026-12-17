using System.Collections;
using System.Linq;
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
            foreach ((float yaw, string name) in new[] { (180f, "01_aubin_face"), (0f, "02_aubin_dos"), (90f, "03_aubin_profil") })
            {
                Look(yaw, 8f);
                MoveZoom(4);
                yield return Seconds(1f);
                yield return camera.Shoot(name);
            }
            // Beside something lying on the ground (17/12 13.53: head bowed, hunched), from the front.
            Interaction.ResourcePickup pickup = Object.FindObjectsByType<Interaction.ResourcePickup>(FindObjectsSortMode.None)
                .OrderBy(p => (p.transform.position - Motor.transform.position).sqrMagnitude).First();
            Vector3 near = pickup.transform.position - Vector3.forward * 1.1f + Vector3.right * 0.4f;
            yield return StandAt(near.x, near.z, 0f);
            Look(180f, 6f);
            yield return Seconds(2f);
            yield return camera.Shoot("08_pres_objet_au_sol");

            // Carrying a stool (the 17/12 report: behind his back), seen from the side and the front.
            Interaction.WorldObject stool = Object.FindObjectsByType<Interaction.WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Kind == Domain.World.ObjectKind.Movable && o.transform.position.y > -1f && o.GetComponentInChildren<Interaction.Seat>() != null)
                .OrderBy(o => (o.transform.position - Motor.transform.position).sqrMagnitude).First();
            Interaction.Seat seat = stool.GetComponentInChildren<Interaction.Seat>();
            yield return StandNear(seat.FocusPoint, Vector3.ProjectOnPlane(seat.transform.forward, Vector3.up), 1.1f);
            yield return Tap(Keys.fKey);
            yield return Seconds(1f);
            float heading = Motor.transform.eulerAngles.y;
            foreach ((float yaw, string name) in new[] { (heading + 90f, "04_tabouret_profil"), (heading + 180f, "05_tabouret_face") })
            {
                Look(yaw, 12f);
                yield return Seconds(0.8f);
                yield return camera.Shoot(name);
            }
            yield return Tap(Keys.escapeKey);

            // Fishing at the bridge: ready, then casting (the 17/12 report: the rod behind his chest at "Lancer").
            Game.Inventory.Add(new Domain.Inventory.ItemId(Interaction.FishingSpot.Rod), 1);
            Interaction.FishingSpot spot = Object.FindObjectsByType<Interaction.FishingSpot>(FindObjectsSortMode.None).Single(f => f.PlaceId == "place.fishing.bridge");
            Vector3 at = spot.transform.position - spot.transform.forward * 0.5f;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(spot.transform.forward).eulerAngles.y);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            heading = Motor.transform.eulerAngles.y;
            Look(heading + 120f, 10f);
            yield return Seconds(0.6f);
            yield return camera.Shoot("06_peche_prete");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.35f);
            yield return camera.Shoot("07_peche_lancer");
            Assert.Pass();
        }
    }
}
