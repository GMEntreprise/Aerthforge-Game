using System;
using System.Collections;
using System.Linq;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Settings;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Review images of the living village (phase 2.5). Run with Tools/capture.sh.</summary>
    [Explicit]
    public sealed class VillageCapture : BrumevalSession
    {
        private const string Folder = "Documentation/VisualQA/Phase025";
        private Photographer _camera;
        private PlayerCarrier Carrier => Motor.GetComponent<PlayerCarrier>();

        private static IEnumerator Until(Func<bool> condition, float seconds)
        {
            for (float left = seconds; !condition() && left > 0f; left -= Time.deltaTime) yield return null;
        }

        /// <summary>Camera around the player: 0 behind, 180 in front; pitch in degrees; positive notches move closer.</summary>
        private IEnumerator View(float around, float pitch, int closer)
        {
            Look(Motor.transform.eulerAngles.y + around, pitch);
            MoveZoom(closer);
            yield return Seconds(1.2f);
        }

        private IEnumerator Shot(string name) => _camera.Shoot(name);

        /// <summary>Between two scenes nothing stays in hand.</summary>
        private void PutBack() => Carrier.Cancel();

        [UnityTest, Timeout(900000)]
        public IEnumerator Capture()
        {
            _camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            Context.Settings.Set(SettingId.Hints, 0f);

            // Hands at rest, from the front.
            yield return StandAt(-1.5f, -9f, 180f);
            yield return View(180f, 8f, 5);
            yield return Seconds(2f);
            yield return Shot("03_mains_detendues");
            yield return View(0f, 12f, -5);

            // Sitting beside Alba.
            yield return Until(() => Context.State.Places.OwnerOf("seat.bench.m4p6_2p8.left") == "alba" && FindResident("alba").IsSeated, 40f);
            Seat right = UnityEngine.Object.FindObjectsByType<Seat>(FindObjectsInactive.Exclude).Single(s => s.Id == "seat.bench.m4p6_2p8.right");
            yield return StandNear(right.FocusPoint, right.transform.forward, 1.1f);
            yield return Shot("10a_devant_le_banc");
            yield return Tap(Keys.eKey);
            yield return Seconds(2.5f);
            yield return View(160f, 10f, 2);
            yield return Shot("11_assis_a_cote_d_alba");
            yield return Tap(Keys.spaceKey);
            yield return Seconds(0.45f);
            yield return Shot("12_se_relever");
            yield return Seconds(1f);
            yield return View(0f, 12f, -2);

            // A chair carried, turned and set down.
            WorldObject chair = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Kind == ObjectKind.Movable).OrderBy(o => (o.transform.position - new Vector3(-9.2f, 0f, 5.2f)).sqrMagnitude).First();
            Seat chairSeat = chair.GetComponentInChildren<Seat>();
            yield return StandNear(chairSeat.FocusPoint, chairSeat.transform.forward, 1.3f);
            yield return Tap(Keys.fKey);
            yield return StandAt(-6.5f, 8f, 20f);
            yield return View(120f, 10f, 2);
            yield return Shot("13_porter_une_chaise");
            yield return Tap(Keys.rKey);
            yield return Tap(Keys.eKey);
            yield return View(0f, 12f, -2);
            yield return StandNear(chairSeat.FocusPoint, chairSeat.transform.forward, 1.2f);
            yield return Tap(Keys.eKey);
            yield return Seconds(2.5f);
            yield return View(150f, 10f, 2);
            yield return Shot("14_assis_sur_la_chaise_deplacee");
            yield return Tap(Keys.spaceKey);
            yield return Seconds(1.5f);
            yield return View(0f, 12f, -2);

            // A jar carried to the table.
            WorldObject jar = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Id.StartsWith("object.jar.", StringComparison.Ordinal)).OrderBy(o => (o.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude).First();
            yield return StandNear(jar.FocusPoint, Vector3.back, 1.2f);
            yield return Shot("15a_ramasser_la_jarre");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.6f);
            yield return View(130f, 8f, 3);
            yield return Shot("15_jarre_en_main");
            yield return View(0f, 12f, -3);
            Press(Keys.wKey);
            yield return Seconds(1.2f);
            yield return View(70f, 8f, 1);
            yield return Shot("16_porter_la_jarre");
            Release(Keys.wKey);
            yield return View(0f, 12f, -1);
            PlacementSurface table = UnityEngine.Object.FindObjectsByType<PlacementSurface>(FindObjectsInactive.Exclude)
                .OrderBy(t => (t.transform.position - new Vector3(-9.4f, 0f, 3.6f)).sqrMagnitude).First();
            yield return StandNear(table.Box.bounds.center, Vector3.ProjectOnPlane(table.transform.position - new Vector3(-12f, 0f, 3.6f), Vector3.up), 1.25f);
            yield return Seconds(0.5f);
            yield return Shot("17a_poser_sur_la_table");
            yield return Tap(Keys.eKey);
            yield return View(140f, 14f, 2);
            yield return Shot("17_jarre_sur_la_table");
            yield return View(0f, 12f, -2);
            PutBack();

            PutBack();
            // Drinking.
            foreach ((string prefix, string name) in new[] { ("water.stream.", "18_boire_au_ruisseau"), ("water.fountain.", "19_boire_a_la_fontaine") })
            {
                WaterSpot spot = UnityEngine.Object.FindObjectsByType<WaterSpot>(FindObjectsInactive.Exclude).First(s => s.Id.StartsWith(prefix, StringComparison.Ordinal));
                yield return StandNear(spot.Stand, -spot.transform.forward, 1.2f);
                yield return Tap(Keys.eKey);
                yield return Until(() => Interactor.IsGathering, 3f);
                yield return View(90f, 10f, 3);
                yield return Seconds(0.9f);
                yield return Shot(name + "_mains_dans_l_eau");
                yield return Seconds(0.8f);
                yield return Shot(name);
                yield return Until(() => !Interactor.IsBusy, 4f);
                yield return View(0f, 12f, -3);
            }

            // Sitting on the fountain rim.
            PutBack();
            Seat rim = UnityEngine.Object.FindObjectsByType<Seat>(FindObjectsInactive.Exclude).First(s => s.Id == "seat.fountain.2");
            yield return StandNear(rim.FocusPoint, rim.transform.forward, 1.2f);
            yield return Tap(Keys.eKey);
            yield return Seconds(2.5f);
            yield return View(160f, 8f, 2);
            yield return Shot("20_assis_sur_la_fontaine");
            yield return Tap(Keys.spaceKey);
            yield return Seconds(1.5f);
            yield return View(0f, 12f, -2);

            PutBack();
            // Residents at work and their greetings in three languages.
            yield return StandAt(2f, -7f, 0f);
            yield return Seconds(1f);
            yield return Shot("27_habitants_au_travail");
            (string id, int language, string file)[] greetings = { ("orin", 0, "24_salutation_fr"), ("mael", 1, "25_salutation_en"), ("tobias", 2, "26_salutation_es") };
            foreach ((string id, int language, string file) in greetings)
            {
                Context.Settings.Set(SettingId.Language, language);
                VillageResident resident = FindResident(id);
                yield return StandNear(resident.FocusPoint, Vector3.zero - resident.transform.position, 3f);
                yield return Until(() => Hud.SubtitleText.Length > 0, 6f);
                yield return Seconds(0.4f);
                yield return Shot(file);
                yield return StandAt(-1.5f, -40f, 0f);
                yield return Seconds(7f);
            }
            Context.Settings.Set(SettingId.Language, 0f);

            // Knocking at the miller's house.
            VillageResident mira = FindResident("mira");
            yield return Until(() => mira.Routine?.Activity == ResidentActivity.Inside && mira.Routine.Phase == ResidentPhase.Performing, 50f);
            Door home = UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude).Single(d => d.Id == mira.HomeDoor);
            yield return StandNear(home.FocusPoint, home.transform.forward, 1.6f);
            yield return Shot("21a_frapper");
            yield return Tap(Keys.fKey);
            yield return Seconds(1.6f);
            yield return Shot("21_porte_ouverte_par_mira");
        }

        private static VillageResident FindResident(string id) => UnityEngine.Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude).Single(r => r.Id == id);
    }

    /// <summary>Close-ups of the face options and expressions in the creator's stage.</summary>
    [Explicit]
    public sealed class FaceCapture : TitleSession
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase025");
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.5f);
            UiKit.SetVisible(Title.Kit.Root.Q("creator"), false);
            Character.CharacterFace face = Title.Stage.View.GetComponent<Character.CharacterFace>();
            foreach (string body in new[] { "broad", "slight" })
            {
                yield return Pose(camera, "02_" + body + "_visage", Presentation.PreviewFraming.Face, 15f, "body.type=" + body);
                face.Show(Character.Expression.Smile, 5f);
                yield return Seconds(0.6f);
                yield return camera.Shoot("22_" + body + "_sourire", 640, 720);
                face.Show(Character.Expression.Surprise, 5f);
                yield return Seconds(0.6f);
                yield return camera.Shoot("22_" + body + "_surprise", 640, 720);
                face.Show(Character.Expression.Curious, 5f);
                yield return Seconds(0.6f);
                yield return camera.Shoot("22_" + body + "_curiosite", 640, 720);
                for (int i = 0; i < 600 && face.Weight(0) < 90f; i++) yield return null;
                yield return camera.Shoot("22_" + body + "_clignement", 640, 720);
                yield return Pose(camera, "21_" + body + "_sourcils_arques", Presentation.PreviewFraming.Face, 15f, "body.type=" + body, "face.brows=arched");
                yield return Pose(camera, "21_" + body + "_sourcils_droits", Presentation.PreviewFraming.Face, 15f, "body.type=" + body, "face.brows=straight");
                foreach (string beard in new[] { "goatee", "moustache", "stubble" })
                    yield return Pose(camera, "21_" + body + "_barbe_" + beard, Presentation.PreviewFraming.Face, 20f, "body.type=" + body, "face.beard=" + beard);
                yield return Pose(camera, "21_" + body + "_traits_plus", Presentation.PreviewFraming.Face, 20f, "body.type=" + body, "face.jaw=1", "face.chin=1", "face.cheeks=1", "face.nose_width=1", "face.nose_length=1", "face.lips=1");
                yield return Pose(camera, "21_" + body + "_traits_moins", Presentation.PreviewFraming.Face, 20f, "body.type=" + body, "face.jaw=-1", "face.chin=-1", "face.cheeks=-1", "face.nose_width=-1", "face.nose_length=-1", "face.lips=-1");
                yield return Pose(camera, "04_" + body + "_mitaines", Presentation.PreviewFraming.Upper, 30f, "body.type=" + body, "outfit.hands=equipment.hands.mitts");
                yield return Pose(camera, "04_" + body + "_brassards", Presentation.PreviewFraming.Upper, 30f, "body.type=" + body, "outfit.hands=equipment.hands.bracers");
            }
        }

        private IEnumerator Pose(Photographer camera, string name, Presentation.PreviewFraming framing, float yaw, params string[] values)
        {
            Title.Stage.Open(Character.CharacterLook.StartingOutfit(Context.Assets.Characters.Apply(new Character.LookPreset { Values = values })), realistic: false);
            Title.Stage.ResetView();
            Title.Stage.Frame(framing);
            Title.Stage.Turn(yaw);
            yield return Seconds(1f);
            yield return camera.Shoot(name, 640, 720);
            Title.Stage.Turn(-yaw);
        }
    }
}
