using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Interaction;
using Aetherforge.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static Aetherforge.EditorTools.Wiring;

namespace Aetherforge.EditorTools
{
    /// <summary>The living parts of the valley: door, chest, arch, Elwen and the Lumelin.</summary>
    internal static class InhabitantsBuilder
    {
        public static void Door(Transform parent, SoundBank bank)
        {
            foreach (HouseSpec house in WorldBuilder.Houses)
            {
                Transform doorway = GameObject.Find("World/Village/" + house.Name + "/Doorway").transform;
                BuildDoor(parent, bank, house, doorway);
            }
        }

        internal static void BuildDoor(Transform parent, SoundBank bank, HouseSpec house, Transform doorway)
        {
            bool workshop = house.Name == "ArtisanWorkshop";
            string id = workshop ? "brumeval.workshop.door" : "brumeval." + house.Name.ToLowerInvariant() + ".door";
            Transform root = new GameObject(workshop ? "WorkshopDoor" : house.Name + "Door") { layer = ProjectSetup.InteractableLayer }.transform;
            root.SetParent(parent);
            root.SetPositionAndRotation(doorway.position + Vector3.up * HouseBuilder.FloorLevel, doorway.rotation);
            Reach(root, Vector3.up * 1.1f, 0.55f);

            Transform hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(0.51f, -HouseBuilder.FloorLevel, 0f);
            GameObject leaf = WorldBuilder.Place(Paths.Quaternius + "/Village/Models/Door_1_" + (house.RoundOpenings ? "Round" : "Flat") + ".fbx", hinge, hinge.position, hinge.rotation, 1f);
            leaf.name = "Leaf";
            MeshFilter mesh = leaf.GetComponentInChildren<MeshFilter>();
            var box = mesh.gameObject.AddComponent<BoxCollider>();
            box.center = mesh.sharedMesh.bounds.center;
            box.size = mesh.sharedMesh.bounds.size;

            AudioSource sound = GameplayBuilder.Source(root, "Sound", bank.Effects, 1f, 0.7f);
            sound.transform.localPosition = Vector3.up;
            sound.minDistance = 2f;
            Wire(root.gameObject.AddComponent<Door>(), ("_doorId", id), ("_hinge", hinge), ("_leaf", box), ("_focus", Focus(root, Vector3.up * 1.1f)), ("_angle", -96f),
                ("_bodies", (1 << ProjectSetup.PlayerLayer) | (1 << ProjectSetup.InteractableLayer)), ("_source", sound), ("_opening", AudioSetup.Clip("Door_Open")), ("_closing", AudioSetup.Clip("Door_Close")),
                ("_refused", AudioSetup.Clip("Door_Locked")), ("_knock", AudioSetup.Clip("Door_Knock")));
        }

        public static void Mirror()
        {
            Transform interior = GameObject.Find("World/Village/ArtisanWorkshop/Interior").transform;
            if (interior.Find("WorkshopMirror") != null) return;
            Transform mirror = WorldBuilder.Group(interior, "WorkshopMirror");
            mirror.localPosition = new Vector3(-2.77f, 1.36f, 1.62f);
            mirror.localRotation = Quaternion.Euler(0f, 90f, 0f);
            mirror.gameObject.layer = ProjectSetup.InteractableLayer;
            Reach(mirror, Vector3.zero, 0.45f);
            mirror.gameObject.AddComponent<AppearanceMirror>();
            void Panel(string name, float width, float height, float depth, float offset, string material)
            {
                GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = name;
                panel.transform.SetParent(mirror, false);
                panel.transform.localPosition = Vector3.forward * offset;
                panel.transform.localScale = new Vector3(width, height, depth);
                Object.DestroyImmediate(panel.GetComponent<BoxCollider>());
                panel.GetComponent<MeshRenderer>().sharedMaterial = Paths.Require<Material>(Paths.Materials + "/" + material + ".mat");
            }
            Panel("WoodenFrame", 0.85f, 1.26f, 0.07f, 0f, "MI_WoodTrim_Plank");
            Panel("PolishedMetal", 0.74f, 1.15f, 0.025f, 0.04f, "MI_Trim_Metal");
        }

        public static void Chest(Transform parent, SoundBank bank)
        {
            Transform house = GameObject.Find("World/Village/ArtisanWorkshop").transform;
            GameObject chest = WorldBuilder.Place(Paths.Quaternius + "/Props/Models/Chest_Wood.fbx", parent, house.TransformPoint(new Vector3(-2.45f, HouseBuilder.FloorLevel + 0.02f, 0.3f)), house.rotation * Quaternion.Euler(0f, 90f, 0f), 1f);
            chest.name = "WorkshopChest";
            chest.layer = ProjectSetup.InteractableLayer;
            Reach(chest.transform, Vector3.up * 0.4f, 0.6f);
            var body = new GameObject("Body") { layer = ProjectSetup.PropsLayer }.AddComponent<BoxCollider>();
            body.transform.SetParent(chest.transform, false);
            body.transform.rotation = house.rotation * Quaternion.Euler(0f, 90f, 0f);
            body.transform.localScale = Inverse(chest.transform.lossyScale);
            body.center = Vector3.up * 0.33f;
            body.size = new Vector3(1.28f, 0.68f, 0.78f);

            Transform lid = chest.GetComponentsInChildren<Transform>().Single(t => t.name == "Chest_Top");
            AudioSource sound = GameplayBuilder.Source(chest.transform, "Sound", bank.Effects, 1f, 0.7f);
            Wire(chest.AddComponent<Chest>(), ("_chestId", "brumeval.workshop.chest"), ("_content", new[] { "equipment.back.satchel", "equipment.hands.artisan" }), ("_lid", lid),
                ("_focus", Focus(chest.transform, Vector3.up * 0.5f)), ("_source", sound), ("_opening", AudioSetup.Clip("Chest_Open")));
        }

        public static void Arch(Transform parent, Transform player)
        {
            Vector3 ground = WorldBuilder.OnGround(ValleyLayout.Arch);
            var place = new GameObject("ArchPlace") { layer = 2 };
            place.transform.SetParent(parent);
            place.transform.position = ground;
            var zone = place.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = 6.5f;
            Wire(place.AddComponent<ExploredPlace>(), ("_placeId", "place.ancient_arch"));

            Renderer[] runes = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.sharedMaterials.Any(m => m != null && m.name == "MI_AetherRune")).ToArray();
            // Static batching would merge the runes with other stones and ignore their own glow.
            foreach (Renderer rune in runes) GameObjectUtility.SetStaticEditorFlags(rune.gameObject, GameObjectUtility.GetStaticEditorFlags(rune.gameObject) & ~StaticEditorFlags.BatchingStatic);
            Light glow = CharacterBuilder.Lamp(place.transform, "Glow", LightType.Point, new Vector3(0f, 2.1f, 0f), Vector3.zero, "#6FD0FF", 0f, 7f);
            Wire(place.AddComponent<AncientResonance>(), ("_visitor", player), ("_runes", runes), ("_glow", glow));
        }

        public static void Elwen(Transform parent, Transform player)
        {
            var elwen = new GameObject("Elwen") { layer = ProjectSetup.InteractableLayer };
            elwen.transform.SetParent(parent);
            elwen.transform.position = WorldBuilder.OnGround(ValleyLayout.GuardianRound[0]);
            elwen.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var body = elwen.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * 0.88f;
            body.height = 1.75f;
            body.radius = 0.3f;
            var weight = elwen.AddComponent<Rigidbody>();
            weight.isKinematic = true;
            CharacterView view = CharacterBuilder.Build(elwen.transform, "Character", ProjectSetup.InteractableLayer, true, "GuardFemale");
            Vector3[] round = ValleyLayout.GuardianRound.Select(WorldBuilder.OnGround).ToArray();
            Vector3[] views = { new Vector3(-6f, 0f, 27f), new Vector3(8f, 0f, 40f), new Vector3(0f, 0f, 0f) };
            Wire(elwen.AddComponent<BridgeGuardian>(), ("_view", view), ("_player", player), ("_appearance", CharacterContent.Elwen), ("_waypoints", round), ("_views", views),
                ("_ground", 1 | 1 << ProjectSetup.PropsLayer), ("_bodies", 1 << ProjectSetup.PlayerLayer));
        }

        public static void Lumelin(Transform parent, PlayerMotor player, SoundBank bank)
        {
            var root = new GameObject("Lumelin") { layer = 2 };
            root.transform.SetParent(parent);
            root.transform.position = WorldBuilder.OnGround(ValleyLayout.LumelinHome);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(ModelImport.LumelinModel), root.transform);
            foreach (Transform part in model.GetComponentsInChildren<Transform>()) part.gameObject.layer = 2;
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = Paths.Require<AnimatorController>(ContentSetup.LumelinAnimator);
            animator.applyRootMotion = false;
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform head = bones.Single(t => t.name == "head");
            // The model may face either way after conversion: its nose decides.
            Vector3 nose = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Lumelin_Nose").bounds.center - root.transform.position;
            if (nose.z < 0f) model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;

            Light glow = CharacterBuilder.Lamp(bones.Single(t => t.name == "tail_04"), "Glow", LightType.Point, Vector3.zero, Vector3.forward, "#8FB8FF", 0.28f, 1.8f);
            AudioSource voice = GameplayBuilder.Spatial(GameplayBuilder.Source(root.transform, "Voice", bank.Effects, 1f, 0.8f), root.transform.position + Vector3.up * 0.4f, 2f, 16f);
            Wire(root.AddComponent<Lumelin>(), ("_animator", animator), ("_head", head), ("_tail", model.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Lumelin_TailTip")), ("_glow", glow), ("_player", player),
                ("_ground", 1 | 1 << ProjectSetup.PropsLayer), ("_bodies", 1 << ProjectSetup.PlayerLayer | 1 << ProjectSetup.InteractableLayer), ("_voice", voice),
                ("_calls", Enumerable.Range(1, 4).Select(i => AudioSetup.Clip("Lumelin_Call_" + i)).ToArray()), ("_steps", Enumerable.Range(1, 5).Select(i => AudioSetup.Clip("Step_Grass_" + i)).ToArray()));
        }

        private static void Reach(Transform root, Vector3 centre, float radius)
        {
            var zone = root.gameObject.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.center = Vector3.Scale(centre, Inverse(root.lossyScale));
            zone.radius = radius / root.lossyScale.x;
        }

        private static Transform Focus(Transform root, Vector3 offset)
        {
            Transform focus = new GameObject("Focus").transform;
            focus.SetParent(root, true);
            focus.position = root.position + offset;
            return focus;
        }

        private static Vector3 Inverse(Vector3 scale) => new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
    }
}
