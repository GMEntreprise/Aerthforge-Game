using System.Collections;
using System.Linq;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using Aetherforge.World;
using Aetherforge.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Review images of the living world (phase 2.6). Run with Tools/capture.sh.</summary>
    [Explicit]
    public sealed class WorldCapture : BrumevalSession
    {
        private const string Folder = "Documentation/VisualQA/Phase026";

        [UnityTest, Timeout(900000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;

            // First steps into the village: the banner names it, once.
            clock.MinuteOfDay = 10f * 60f;
            yield return StandAt(-1.5f, -45f, 0f);
            yield return Seconds(0.5f);
            yield return StandAt(1f, -9f, 0f);
            yield return Seconds(0.8f);
            yield return camera.Shoot("16_decouverte_bethel");

            yield return StandAt(-1.5f, -14f, 10f);
            Look(10f, 8f);
            foreach ((float hour, string name) in new[] { (6.4f, "02_village_aube"), (12f, "03_village_jour"), (18.9f, "04_village_couchant"), (23f, "05_village_nuit") })
            {
                clock.MinuteOfDay = hour * 60f;
                yield return Seconds(1.2f);
                yield return camera.Shoot(name);
            }
            clock.MinuteOfDay = 22.5f * 60f;
            yield return StandAt(-9f, 1f, 270f);
            Look(250f, 6f);
            yield return Seconds(1.2f);
            yield return camera.Shoot("06_lanternes");

            clock.MinuteOfDay = 12f * 60f;
            Context.State.Weather.Set(Weather.LightRain);
            yield return StandAt(-1.5f, -14f, 10f);
            Look(10f, 8f);
            yield return Seconds(2f);
            yield return camera.Shoot("07_pluie");
            Context.State.Weather.Set(Weather.LightFog);
            yield return Seconds(1f);
            yield return camera.Shoot("07b_brume");
            Context.State.Weather.Set(Weather.Clear);

            // Talking with a resident (level 2).
            // Residents sent home by the night shots come back out of sight: look away a moment.
            clock.MinuteOfDay = 12f * 60f;
            Look(190f, 5f);
            yield return Seconds(1.5f);
            VillageResident orin = Object.FindAnyObjectByType<VillageLife>().Residents.Single(r => r.Id == "orin");
            for (float t = 0f; orin.Routine?.Phase != Aetherforge.Domain.World.ResidentPhase.Performing && t < 30f; t += Time.deltaTime) yield return null;
            Vector3 o = orin.transform.position, away = (Vector3.zero - o).normalized * 1.6f;
            yield return StandAt(o.x + away.x, o.z + away.z, Quaternion.LookRotation(-away).eulerAngles.y);
            yield return Seconds(0.5f);
            if (Interactor.Target == (Aetherforge.Interaction.IInteractable)orin)
            {
                yield return Tap(Keys.eKey);
                yield return RealSeconds(1f);
                yield return camera.Shoot("24_dialogue_habitant");
                yield return Tap(Keys.escapeKey);
            }

            Context.State.Quests.Accept("quest.whispers_of_the_arch");
            yield return Tap(Keys.jKey);
            yield return RealSeconds(0.6f);
            yield return camera.Shoot("26_journal_suivi");
            yield return Tap(Keys.jKey);
            yield return Seconds(0.6f);
            yield return camera.Shoot("19_objectif_minicarte");

            Context.State.Tutorials.ReplayAll();
            clock.MinuteOfDay = 8.7f * 60f;
            yield return StandAt(2f, -8f, 0f);
            yield return Seconds(1.5f);
            yield return camera.Shoot("17_minicarte_et_tutoriel");
            yield return Tap(Keys.mKey);
            Hud.Map.SetWaypoint(new Vector2(0.53f, 0.66f));
            yield return Seconds(0.6f);
            yield return camera.Shoot("18_carte_complete");
            yield return Tap(Keys.mKey);
            yield return Seconds(0.6f);
            yield return camera.Shoot("17b_repere_sur_la_minicarte");
            Context.Settings.Set(SettingId.Language, 2f);
            yield return Seconds(0.6f);
            yield return camera.Shoot("28_interface_espagnol");
            Context.Settings.Set(SettingId.Language, 0f);
        }
    
        [UnityTest, Timeout(600000)]
        public IEnumerator FishingCapture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 17.5f * 60f;
            RodRack rack = Object.FindAnyObjectByType<RodRack>();
            Vector3 r = rack.transform.position - rack.transform.forward * 1.6f;
            yield return StandAt(r.x, r.z, Quaternion.LookRotation(rack.transform.forward).eulerAngles.y);
            yield return Seconds(0.6f);
            yield return camera.Shoot("33_canne_au_ratelier");
            Context.State.Inventory.Add(new ItemId(FishingSpot.Rod), 1);
            FishingSpot spot = Object.FindObjectsByType<FishingSpot>(FindObjectsSortMode.None).Single(s => s.PlaceId == "place.fishing.bridge");
            Vector3 at = spot.transform.position - spot.transform.forward * 0.5f;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(spot.transform.forward).eulerAngles.y + 35f);
            yield return Seconds(0.4f);
            yield return camera.Shoot("34_poste_de_peche");
            yield return Tap(Keys.eKey);
            yield return Tap(Keys.eKey);
            yield return Seconds(1f);
            yield return camera.Shoot("35_ligne_lancee");
            FishingSession session = Motor.GetComponent<FishingController>().Session;
            for (float t = 0f; session.Phase == FishingPhase.Waiting && t < 10f; t += Time.deltaTime) yield return null;
            yield return camera.Shoot("36_touche");
            yield return Tap(Keys.eKey);
            Press(Keys.eKey);
            yield return Seconds(0.8f);
            yield return camera.Shoot("37_remonter_tension");
            Release(Keys.eKey);
        }
}
}
