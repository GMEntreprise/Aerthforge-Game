using System.Collections;
using Aetherforge.Domain.Character;
using Aetherforge.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>Review images of the title screen and the character creator. Run with Tools/capture.sh.</summary>
    [Explicit]
    public sealed class CreatorCapture : TitleSession
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator AubinPortraitAndOutfit()
        {
            string folder = System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Aubin";
            var camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, folder);
            Choose(Title.Kit, "new-game");
            yield return Seconds(1.2f);
            Creator.ShowCategory(AppearanceCategory.Face);
            yield return Seconds(1.2f);
            yield return camera.Shoot("portrait");
            Title.Stage.Turn(32f);
            yield return Seconds(0.8f);
            yield return camera.Shoot("portrait_trois_quarts");
            Title.Stage.Turn(-32f);
            Title.Stage.Frame(PreviewFraming.Full);
            Title.Stage.SetOutdoor(true);
            yield return Seconds(1.2f);
            yield return camera.Shoot("tenue_lumiere_exterieure");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase02");
            yield return Seconds(1f);
            yield return camera.Shoot("00_menu");
            Choose(Title.Kit, "new-game");
            yield return Seconds(1.2f);
            yield return camera.Shoot("02_creation_en_pied");
            Creator.ShowCategory(AppearanceCategory.Face);
            yield return Seconds(1.2f);
            yield return camera.Shoot("03_creation_visage");
            Creator.ShowCategory(AppearanceCategory.Skin);
            Choose(Title.Kit, "skin.tone=ebony");
            Choose(Title.Kit, "skin.marks=stripes");
            yield return Seconds(1.2f);
            yield return camera.Shoot("04_teint");
            Creator.ShowCategory(AppearanceCategory.Hair);
            Choose(Title.Kit, "hair.style=long");
            Choose(Title.Kit, "hair.colour=copper");
            yield return Seconds(1.2f);
            yield return camera.Shoot("05_coiffure");
            Creator.ShowCategory(AppearanceCategory.Outfit);
            Choose(Title.Kit, "outfit.torso=equipment.torso.artisan");
            Choose(Title.Kit, "outfit.legs=equipment.legs.artisan");
            Choose(Title.Kit, "dye.torso=teal");
            yield return Seconds(1.2f);
            yield return camera.Shoot("06_tenue");
            Title.Stage.SetOutdoor(true);
            yield return Seconds(0.3f);
            yield return camera.Shoot("06b_lumiere_exterieure");
            Title.Stage.SetOutdoor(false);
            for (int i = 0; i < 4; i++)
            {
                Choose(Title.Kit, "randomize");
                Title.Stage.Frame(i % 2 == 0 ? PreviewFraming.Full : PreviewFraming.Upper);
                yield return Seconds(1f);
                yield return camera.Shoot("06c_aleatoire_" + i);
            }
        }

        /// <summary>Scenario 24: a confirmed character, the game closed, then the menu and the valley read back from the disk.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Reloaded()
        {
            var camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase02");
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.5f);
            Title.Kit.Root.Q<TextField>("character-name").value = "Maëlle";
            Creator.ShowCategory(AppearanceCategory.Hair);
            Choose(Title.Kit, "hair.style=ponytail");
            Choose(Title.Kit, "hair.colour=copper");
            Creator.ShowCategory(AppearanceCategory.Outfit);
            Choose(Title.Kit, "outfit.torso=equipment.torso.artisan");
            Choose(Title.Kit, "dye.torso=teal");
            yield return Seconds(1f);
            yield return camera.Shoot("24a_avant_sauvegarde");
            Choose(Title.Kit, "creator-confirm");
            yield return UntilScene("Brumeval");
            yield return Quit();
            yield return OpenTitle();
            yield return Seconds(1.2f);
            camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase02");
            yield return camera.Shoot("24b_menu_apres_rechargement");
            Choose(Title.Kit, "continue");
            yield return UntilScene("Brumeval");
            yield return Seconds(2f);
            var hud = Object.FindAnyObjectByType<GameHud>();
            yield return new Photographer(hud.GetComponent<UIDocument>(), Camera.main, "Documentation/VisualQA/Phase02").Shoot("24c_vallee_apres_rechargement");
        }

        /// <summary>Every hairstyle, face and garment on both bodies: where clothes would cut through each other.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Wardrobe()
        {
            var camera = new Photographer(Title.GetComponent<UIDocument>(), Camera.main, "Logs/Wardrobe");
            Choose(Title.Kit, "new-game");
            yield return Seconds(0.5f);
            UiKit.SetVisible(Title.Kit.Root.Q("creator"), false);
            foreach (string body in new[] { "broad", "slight" })
            {
                foreach (string hair in new[] { "short", "medium", "wavy", "curly", "long", "ponytail", "buns", "shaved" })
                    yield return Pose(camera, body + "_hair_" + hair, PreviewFraming.Upper, 35f, "body.type=" + body, "hair.style=" + hair);
                foreach (string face in new[] { "natural", "soft", "angular", "slender", "broad", "marked" })
                    yield return Pose(camera, body + "_face_" + face, PreviewFraming.Face, 20f, "body.type=" + body, "face.shape=" + face, "hair.style=short");
                yield return Pose(camera, body + "_side", PreviewFraming.Full, 90f, "body.type=" + body);
                yield return Pose(camera, body + "_bare_neck", PreviewFraming.Upper, 15f, "body.type=" + body, "outfit.torso=equipment.torso.artisan", "outfit.scarf=none", "dye.torso=teal");
                yield return Pose(camera, body + "_bare_neck2", PreviewFraming.Upper, 15f, "body.type=" + body, "outfit.torso=equipment.torso.artisan", "outfit.scarf=none");
                yield return Pose(camera, body + "_beard", PreviewFraming.Face, 15f, "body.type=" + body, "face.beard=full");
                foreach (string build in new[] { "0", "1" })
                    foreach (float yaw in new[] { 0f, 150f })
                    {
                        string[] common = { "body.type=" + body, "shape.build=" + build, "face.shape=natural", "hair.style=long" };
                        yield return Pose(camera, body + "_apprentice_" + build + "_" + yaw, PreviewFraming.Full, yaw, common, "outfit.hands=equipment.hands.artisan", "outfit.head=equipment.head.hood", "outfit.back=equipment.back.satchel");
                        yield return Pose(camera, body + "_artisan_" + build + "_" + yaw, PreviewFraming.Full, yaw, common, "outfit.torso=equipment.torso.artisan", "outfit.legs=equipment.legs.artisan", "outfit.feet=equipment.feet.artisan");
                    }
            }
        }

        private IEnumerator Pose(Photographer camera, string name, PreviewFraming framing, float yaw, string[] common, params string[] values) =>
            Pose(camera, name, framing, yaw, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(common, values)));

        private IEnumerator Pose(Photographer camera, string name, PreviewFraming framing, float yaw, params string[] values)
        {
            Character.LookPreset preset = new Character.LookPreset { Values = values };
            Title.Stage.Open(Character.CharacterLook.StartingOutfit(Context.Assets.Characters.Apply(preset)), realistic: false);
            Title.Stage.ResetView();
            Title.Stage.Frame(framing);
            Title.Stage.Turn(yaw);
            yield return Seconds(1f);
            yield return camera.Shoot(name, 640, 720);
            Title.Stage.Turn(-yaw);
        }
    }

    /// <summary>Review images and films of the valley. Run with Tools/capture.sh.</summary>
    [Explicit]
    public sealed class ValleyCapture : BrumevalSession
    {
        private Photographer _camera;

        [UnityTest, Timeout(120000)]
        public IEnumerator BenchCapture()
        {
            _camera = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/Phase025");
            Transform seat = GameObject.Find("World/Village/Dressing/Bench/SeatLeft").transform;
            yield return StandNear(seat.position, seat.forward, 1f);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.8f);
            Look(seat.eulerAngles.y + 110f, 9f);
            Orbit.Radius = 2.8f;
            yield return Seconds(0.7f);
            yield return _camera.Shoot("banc_assis");
            yield return Tap(Keys.spaceKey);
            yield return _camera.Film("phase025_lever", 1.8f);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Capture()
        {
            _camera = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/Phase02");
            yield return StandAt(4f, 18f, 0f);
            yield return Hold(1.7f, Keys.wKey);
            Look(200f, 8f);
            yield return Seconds(1f);
            yield return _camera.Shoot("01_pont");
            yield return StandAt(2.5f, -36f, 0f);
            Set(Pad.leftStick, new Vector2(0f, 0.45f));
            yield return Seconds(1.1f);
            Look(70f);
            yield return Seconds(0.3f);
            yield return _camera.Shoot("07_marche");
            Set(Pad.leftStick, Vector2.zero);
            yield return StandAt(2.5f, -33f, 0f);
            Look(0f, 8f);
            Press(Keys.dKey);
            yield return null;
            Press(Keys.leftShiftKey);
            yield return Seconds(0.75f);
            yield return _camera.Shoot("08_sprint");
            Release(Keys.dKey);
            yield return null;
            Release(Keys.leftShiftKey);
            yield return StandAt(2.5f, -33f, 90f);
            Look(30f, 8f);
            Press(Keys.leftCtrlKey);
            yield return Seconds(0.8f);
            yield return _camera.Shoot("09_accroupi");
            Press(Keys.dKey);
            yield return Seconds(0.8f);
            yield return _camera.Shoot("10_accroupi_marche");
            Release(Keys.dKey);
            yield return null;
            Release(Keys.leftCtrlKey);
            yield return StandAt(-29f, -11.4f, 320f);
            Look(250f, 6f);
            yield return Seconds(1f);
            yield return _camera.Shoot("11_pente");
            yield return StandAt(4f, 22f, 0f);
            Press(Keys.wKey);
            yield return Seconds(0.8f);
            yield return _camera.Shoot("12_traversee_pont");
            Release(Keys.wKey);

            Transform door = GameObject.Find("Life/WorkshopDoor").GetComponent<Interaction.Door>().transform;
            yield return StandNear(door.position, door.forward, 1.5f);
            yield return Seconds(0.5f);
            yield return _camera.Shoot("17a_porte_fermee");
            yield return Tap(Keys.eKey);
            yield return Seconds(1.3f);
            yield return _camera.Shoot("17b_porte_ouverte");
            yield return Hold(0.85f, Keys.wKey);
            Look(door.eulerAngles.y + 180f, 12f);
            yield return Seconds(1f);
            yield return _camera.Shoot("18a_interieur");
            Look(door.eulerAngles.y + 100f, 12f);
            yield return Seconds(1f);
            yield return _camera.Shoot("18b_interieur_cote");
            Look(door.eulerAngles.y + 250f, 12f);
            yield return Seconds(1f);
            yield return _camera.Shoot("18c_interieur_autre");

            Transform elwen = Object.FindAnyObjectByType<World.BridgeGuardian>().transform;
            yield return StandNear(elwen.position, new Vector3(-1f, 0f, -0.6f), 1.6f);
            yield return StandNear(elwen.position, new Vector3(-1f, 0f, -0.6f), 1.5f);
            yield return Seconds(1f);
            yield return _camera.Shoot("19_elwen");
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            yield return _camera.Shoot("20_dialogue");
            yield return Answer(0);
            yield return Seconds(0.6f);
            yield return Answer(0);
            yield return Seconds(0.8f);
            yield return Tap(Keys.jKey);
            yield return Seconds(0.5f);
            yield return _camera.Shoot("21_journal");
            yield return Tap(Keys.jKey);

            Transform lumelin = Object.FindAnyObjectByType<World.Lumelin>().transform;
            yield return StandNear(lumelin.position, new Vector3(0.6f, 0f, -1f), 2.6f);
            Look(Motor.transform.eulerAngles.y + 24f, 16f);
            MoveZoom(6);
            yield return Seconds(1.2f);
            yield return _camera.Shoot("23_lumelin");

            yield return StandAt(5f, 39f, 8f);
            yield return Seconds(0.5f);
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            yield return Seconds(1.5f);
            yield return StandAt(Object.FindAnyObjectByType<World.AncientResonance>().transform.position.x, 42f, 0f);
            yield return Seconds(1f);
            yield return _camera.Shoot("23b_arche");
            yield return StandNear(elwen.position, new Vector3(-1f, 0f, -0.6f), 1.6f);
            yield return StandNear(elwen.position, new Vector3(-1f, 0f, -0.6f), 1.5f);
            yield return Seconds(1f);
            yield return Tap(Keys.eKey);
            yield return Seconds(0.6f);
            yield return Answer(0);
            yield return Seconds(0.8f);
            yield return _camera.Shoot("22_quete_terminee");
            yield return Answer(0);
            yield return Seconds(0.6f);
            yield return Tap(Keys.iKey);
            yield return Seconds(0.6f);
            yield return _camera.Shoot("13_inventaire");
            Assert.That(Context.State.Equipment.Equip(0), Is.EqualTo(Domain.Inventory.EquipmentResult.Success));
            yield return Seconds(0.6f);
            yield return _camera.Shoot("14_nouvelle_echarpe");
            yield return _camera.Shoot("13b_inventaire_21x9", 2560, 1080);
            yield return _camera.Shoot("13c_inventaire_720p", 1280, 720);
            yield return Tap(Keys.pKey);
            yield return Seconds(0.5f);
            yield return _camera.Shoot("13d_personnage");
            yield return Tap(Keys.escapeKey);
            yield return Tap(Keys.escapeKey);
            yield return Seconds(0.4f);
            yield return _camera.Shoot("15a_pause");
            Choose(Hud.Kit, "settings");
            yield return Seconds(0.4f);
            yield return _camera.Shoot("15b_parametres");
            Choose(Hud.Kit, "tab-Controls");
            yield return Seconds(0.3f);
            yield return _camera.Shoot("15_commandes");
            Choose(Hud.Kit, "bind-Jump");
            yield return Seconds(0.3f);
            yield return _camera.Shoot("16_reassignation");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.3f);
            yield return _camera.Shoot("16b_conflit");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Films()
        {
            _camera = new Photographer(Hud.GetComponent<UIDocument>(), View, "Documentation/VisualQA/Phase02");
            yield return StandAt(2.5f, -36f, 90f);
            Look(20f, 8f);
            Orbit.Radius = 3.2f;
            yield return Seconds(0.5f);
            // Walk, run, sprint, stop: from the side, where sliding feet are the easiest to see.
            yield return Along(_camera.Film("film_allures", 9f), Paces());
            yield return StandAt(2.5f, -30f, 90f);
            Look(20f, 8f);
            yield return Along(_camera.Film("film_accroupi", 6f), Crouching());
            yield return StandAt(4f, 18f, 0f);
            Look(-60f, 10f);
            yield return Along(_camera.Film("film_pont", 7f), Bridge());
            Transform lumelin = Object.FindAnyObjectByType<World.Lumelin>().transform;
            yield return StandNear(lumelin.position, new Vector3(0.6f, 0f, -1f), 4f);
            Look(Motor.transform.eulerAngles.y + 22f, 14f);
            MoveZoom(6);
            yield return Along(_camera.Film("film_lumelin", 10f), Approach());
            Transform door = GameObject.Find("Life/WorkshopDoor").GetComponent<Interaction.Door>().transform;
            yield return StandNear(door.position, door.forward, 1.6f);
            yield return Along(_camera.Film("film_porte", 6f), EnterWorkshop());
        }

        private IEnumerator Paces()
        {
            Set(Pad.leftStick, new Vector2(0.45f, 0.17f));
            yield return Seconds(2.5f);
            Set(Pad.leftStick, new Vector2(0.94f, 0.34f));
            yield return Seconds(2f);
            Press(Pad.leftStickButton);
            yield return Seconds(1.2f);
            Release(Pad.leftStickButton);
            Set(Pad.leftStick, Vector2.zero);
            yield return Seconds(1.2f);
            Set(Pad.leftStick, new Vector2(-0.94f, -0.34f));
            yield return Seconds(1f);
            Set(Pad.leftStick, Vector2.zero);
        }

        private IEnumerator Crouching()
        {
            yield return Seconds(0.5f);
            Press(Keys.leftCtrlKey);
            yield return Seconds(1f);
            Press(Keys.dKey);
            yield return Seconds(2.5f);
            Release(Keys.leftCtrlKey);
            yield return Seconds(1f);
            Release(Keys.dKey);
        }

        private IEnumerator Bridge()
        {
            Set(Pad.leftStick, new Vector2(0.39f, 0.225f));
            yield return Seconds(7f);
            Set(Pad.leftStick, Vector2.zero);
        }

        private IEnumerator Approach()
        {
            yield return Seconds(2f);
            Press(Keys.leftCtrlKey);
            yield return null;
            yield return Hold(2f, Keys.wKey);
            Release(Keys.leftCtrlKey);
            yield return Seconds(1f);
            yield return Hold(1.5f, Keys.wKey);
        }

        private IEnumerator EnterWorkshop()
        {
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Set(Pad.leftStick, new Vector2(0f, 0.6f));
            yield return Seconds(2f);
            Set(Pad.leftStick, Vector2.zero);
        }

        /// <summary>Films while the simulated player acts.</summary>
        private IEnumerator Along(IEnumerator film, IEnumerator actions)
        {
            Coroutine acting = Motor.StartCoroutine(actions);
            yield return film;
            Motor.StopCoroutine(acting);
            Set(Pad.leftStick, Vector2.zero);
        }
    }
}
