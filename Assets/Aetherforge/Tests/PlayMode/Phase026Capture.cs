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
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase026";

        [UnityTest, Timeout(120000)]
        public IEnumerator SouthGateView()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 15f * 60f;
            yield return StandAt(-0.75f, -28f, 0f);
            Look(0f, 9f);
            yield return Seconds(0.5f);
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            yield return camera.Shoot("entree_sud");
            yield return StandAt(0f, -9.5f, 5f);
            yield return camera.Shoot("place_bethel");
        }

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
    
        [UnityTest, Timeout(120000)]
        public IEnumerator AubinAtTheSouthGate()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 15f * 60f;
            Context.Settings.Set(SettingId.WalkByDefault, 1f);
            yield return StandAt(-0.75f, -23.5f, 0f);
            yield return Hold(1.6f, Keys.wKey);
            Orbit.Radius = 2.45f;
            Look(150f, 8f);
            yield return Seconds(0.65f);
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            yield return camera.Shoot("aubin_porte_des_veilleurs");
            Press(Keys.wKey);
            yield return camera.Film("phase027_aubin_marche", 0.75f);
            Release(Keys.wKey);
            yield return camera.Film("phase027_aubin_arret", 1f);

            yield return StandAt(0.1f, -20.6f, 165f);
            Camera main = Camera.main;
            main.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
            main.fieldOfView = 42f;
            Vector3 eye = Position + Motor.transform.forward * 3.2f - Motor.transform.right * 0.55f + Vector3.up * 1.28f;
            main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Position + Vector3.up * 0.95f - eye));
            yield return camera.Shoot("aubin_portrait_en_jeu");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FishingMotion()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 17.5f * 60f;
            Context.State.Inventory.Add(new ItemId(FishingSpot.Rod), 1);
            FishingSpot spot = Object.FindObjectsByType<FishingSpot>(FindObjectsSortMode.None)
                .Single(s => s.PlaceId == "place.fishing.bridge");
            Vector3 at = spot.Stand - spot.transform.forward * 0.5f;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(spot.transform.forward).eulerAngles.y + 55f);
            yield return Tap(Keys.eKey);
            yield return Tap(Keys.eKey);
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            yield return camera.Film("phase027_peche", 2f);
            yield return Tap(Keys.escapeKey);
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
