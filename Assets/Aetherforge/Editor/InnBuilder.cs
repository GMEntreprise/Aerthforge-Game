using System.Collections.Generic;
using System.Linq;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.World.Life;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The taproom of the inn (phase 1.4D): two tables of four stools, the pass where dishes wait, the hearth where
    /// they are cooked (Tripo models), the cook Caleb, the waitress Ruth and three travellers who come and go, all run by
    /// <see cref="InnService"/>. Positions are in the house's own frame: door at +Z (x = 1), back wall at -Z.
    /// </summary>
    internal static class InnBuilder
    {
        public const string DoorId = "brumeval.inn.door";

        private static readonly (string id, string name, string[] look)[] People =
        {
            ("inn.cook", "Caleb", new[] { "shape.build=0.7", "skin.tone=amber", "face.beard=full", "hair.style=shaved", "outfit.torso=equipment.torso.artisan", "dye.torso=ivory" }),
            ("inn.waitress", "Ruth", new[] { "body.type=slight", "skin.tone=honey", "hair.style=buns", "hair.colour=auburn", "dye.torso=burgundy", "outfit.scarf=none" }),
            ("inn.patron.0", "Ezra", new[] { "face.shape=angular", "skin.tone=olive", "hair.style=curly", "outfit.back=equipment.back.satchel", "dye.torso=slate" }),
            ("inn.patron.1", "Noemi", new[] { "body.type=slight", "skin.tone=chestnut", "hair.style=long", "hair.colour=ink", "dye.torso=teal" }),
            ("inn.musician", "Joel", new[] { "face.shape=slender", "skin.tone=copper", "hair.style=long", "hair.colour=ink", "dye.torso=forest", "dye.scarf=ivory" }),
            ("inn.patron.2", "Asaph", new[] { "shape.height=1.03", "skin.tone=rose", "face.beard=full", "hair.colour=ash", "outfit.head=equipment.head.hood", "dye.scarf=forest" })
        };

        public static void Build(Transform life, Transform player)
        {
            Transform inn = GameObject.Find("World/Village/Inn").transform;
            Transform room = WorldBuilder.Group(inn, "Taproom");
            room.SetPositionAndRotation(inn.position, inn.rotation);
            float floor = HouseBuilder.FloorLevel;
            Vector3 At(float x, float z, float y = 0f) => inn.TransformPoint(new Vector3(x, floor + y, z));
            Quaternion Yaw(float yaw) => inn.rotation * Quaternion.Euler(0f, yaw, 0f);
            Transform Point(string name, float x, float z, float yaw = 0f, float y = 0f)
            {
                Transform t = WorldBuilder.Group(room, name);
                t.SetPositionAndRotation(At(x, z, y), Yaw(yaw));
                return t;
            }

            // The hearth against the back wall, the pass along the right wall.
            GameObject hearth = TripoProps.Place("Fireplace", room, At(2.3f, -4.0f), Yaw(0f), "Hearth");
            Solid(hearth, box: false);
            // The cook stands in front of the hearth's real front face, never on its stones.
            Bounds hb = hearth.GetComponentInChildren<MeshRenderer>().bounds;
            float front = float.MinValue;
            foreach (Vector3 corner in new[] { hb.min, hb.max, new Vector3(hb.min.x, 0f, hb.max.z), new Vector3(hb.max.x, 0f, hb.min.z) })
                front = Mathf.Max(front, inn.InverseTransformPoint(corner).z);
            var fire = new GameObject("Fire", typeof(Light)).GetComponent<Light>();
            fire.transform.SetParent(hearth.transform, true);
            fire.transform.position = At(2.3f, -3.4f, 0.5f);
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.55f, 0.25f);
            fire.intensity = 1.6f;
            fire.range = 4.5f;
            fire.shadows = LightShadows.None;
            GameObject pass = TripoProps.Place("Table", room, At(3.1f, 0.4f), Yaw(0f), "Pass");
            AlignLong(pass, inn.forward);
            Solid(pass, box: true);
            float passHeight = Top(pass);
            // Clean mugs waiting on the pass.
            foreach (float mz in new[] { 0.95f, 1.1f })
                TripoProps.Place("Mug", room, At(3.05f + (mz - 1f) * 0.6f, mz, passHeight - floor), Yaw(mz * 90f), "Mug");

            var seats = new List<Seat>();
            var plates = new List<Transform>();
            var serve = new List<Transform>();
            int t = 0;
            foreach (float tz in new[] { 1.7f, -1.9f })
            {
                GameObject table = TripoProps.Place("Table", room, At(-1.5f, tz), Yaw(0f), "InnTable" + t);
                AlignLong(table, inn.right);
                Solid(table, box: true);
                float top = Top(table);
                int s = 0;
                foreach (float side in new[] { -1f, 1f })
                    foreach (float x in new[] { -2.05f, -0.95f })
                    {
                        // Stools stand 0.8 m from the middle of the table; the client faces the table.
                        float z = tz + side * 0.8f;
                        GameObject stool = TripoProps.Place("Stool", room, At(x, z), Yaw(0f), "InnStool" + t + s);
                        Solid(stool, box: true);
                        Transform seat = WorldBuilder.Group(stool.transform, "Seat");
                        Vector3 surface = At(x, z);
                        surface.y = Top(stool);
                        seat.SetPositionAndRotation(surface, Yaw(side > 0f ? 180f : 0f));
                        seat.gameObject.layer = ProjectSetup.InteractableLayer;
                        var zone = seat.gameObject.AddComponent<SphereCollider>();
                        zone.isTrigger = true;
                        zone.radius = 0.28f;
                        // The body stands behind the stool, facing the table, and sits down onto it.
                        seats.Add(Wiring.Wire(seat.gameObject.AddComponent<Seat>(), ("_id", "seat.inn.t" + t + "." + s), ("_approachDistance", -0.5f),
                            ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer))));
                        plates.Add(Point("Plate" + t + s, x, tz + side * 0.28f, 0f, top - floor));
                        serve.Add(Point("Serve" + t + s, x < -1.5f ? -3.0f : 0.15f, z, 0f));
                        s++;
                    }
                t++;
            }

            // The musician's stool, in the back corner by the hearth, facing the room.
            GameObject musicianStool = TripoProps.Place("Stool", room, At(-3.1f, -4.1f), Yaw(0f), "MusicianStool");
            Solid(musicianStool, box: true);
            Transform musicianPlace = WorldBuilder.Group(musicianStool.transform, "Seat");
            Vector3 musicianSurface = At(-3.1f, -4.1f);
            musicianSurface.y = Top(musicianStool);
            musicianPlace.SetPositionAndRotation(musicianSurface, Yaw(0f));
            musicianPlace.gameObject.layer = ProjectSetup.InteractableLayer;
            var musicianZone = musicianPlace.gameObject.AddComponent<SphereCollider>();
            musicianZone.isTrigger = true;
            musicianZone.radius = 0.28f;
            Seat musicianSeat = Wiring.Wire(musicianPlace.gameObject.AddComponent<Seat>(), ("_id", "seat.inn.musician"), ("_approachDistance", 0.6f),
                ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer)));

            Transform doorInside = Point("DoorInside", 1f, 3.6f);
            Transform doorOutside = Point("DoorOutside", 1f, 6.4f);
            Transform street = Point("Street", 1.2f, 9.5f);
            Transform passStand = Point("PassStand", 2.15f, 0.4f, 90f);
            Transform passTop = Point("PassTop", 3.1f, 0.4f, 0f, passHeight - floor);
            Transform hearthStand = Point("HearthStand", 2.3f, Mathf.Min(front, -1.6f) + 0.5f, 180f);
            Transform rest = Point("WaitressRest", 2.0f, 2.2f, 270f);
            Transform[] aisle = { Point("Aisle0", 0.6f, 3.0f), Point("Aisle1", 0.6f, -0.1f), Point("Aisle2", 0.6f, -3.3f) };

            // Clients come in through an open door during opening hours.
            Door door = Object.FindObjectsByType<Door>(FindObjectsInactive.Include).First(d => d.Id == DoorId);

            Transform group = WorldBuilder.Group(life, "InnLife");
            var bank = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath);
            var actors = new LifeActor[People.Length];
            for (int i = 0; i < People.Length; i++)
            {
                var p = People[i];
                var go = new GameObject(p.name) { layer = ProjectSetup.InteractableLayer };
                go.transform.SetParent(group);
                go.transform.position = p.id == "inn.cook" ? hearthStand.position : p.id == "inn.waitress" ? rest.position : street.position;
                var body = go.AddComponent<CapsuleCollider>();
                body.height = 1.7f;
                body.radius = 0.27f;
                body.center = Vector3.up * 0.87f;
                var voice = go.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.minDistance = 1.5f;
                voice.maxDistance = 12f;
                voice.outputAudioMixerGroup = bank.Voices;
                actors[i] = Wiring.Wire(go.AddComponent<LifeActor>(), ("_id", p.id), ("_nameKey", "life." + p.id + ".name"),
                    ("_view", CharacterBuilder.Build(go.transform, "Character", ProjectSetup.InteractableLayer, true)), ("_appearance", p.look),
                    ("_voice", voice), ("_pace", 0.95f + 0.04f * i));
            }

            GameObject dish = Paths.Require<GameObject>(TripoProps.Model("Stew"));
            TripoProps.MaterialOf("Stew");
            Wiring.Wire(group.gameObject.AddComponent<InnService>(), ("_cook", actors[0]), ("_waiter", actors[1]), ("_patrons", actors.Where(a => a.Id.StartsWith("inn.patron.")).ToArray()),
                ("_musician", actors.First(a => a.Id == "inn.musician")), ("_musicianSeat", musicianSeat),
                ("_seats", seats.ToArray()), ("_plates", plates.ToArray()), ("_servePoints", serve.ToArray()),
                ("_pass", passTop), ("_passStand", passStand), ("_hearthStand", hearthStand), ("_waiterRest", rest),
                ("_doorInside", doorInside), ("_doorOutside", doorOutside), ("_street", street), ("_aisle", aisle),
                ("_dish", DishPrefab()), ("_hud", Object.FindAnyObjectByType<GameHud>()), ("_player", player), ("_door", door));
            Sounds(life, room, musicianStool.transform, group.GetComponent<InnService>(), bank);
        }

        /// <summary>
        /// The belfry's bell above the south gate, and the inn's music at the musician's stool, muffled by the walls
        /// when heard from outside (phase 1.4E).
        /// </summary>
        private static void Sounds(Transform life, Transform room, Transform musicianStool, InnService inn, Audio.SoundBank bank)
        {
            var root = WorldBuilder.Group(life, "TownSounds");
            var tower = WorldBuilder.Group(root, "Belfry");
            tower.position = WorldBuilder.OnGround(BethelGateBuilder.Site + new Vector2(3.3f, 0f)) + Vector3.up * 9f;
            var bell = tower.gameObject.AddComponent<AudioSource>();
            bell.clip = AudioSetup.Clip("Bell_Stroke");
            bell.playOnAwake = false;
            bell.spatialBlend = 1f;
            bell.rolloffMode = AudioRolloffMode.Linear;
            bell.minDistance = 12f;
            bell.maxDistance = 160f;
            bell.outputAudioMixerGroup = bank.Ambience;

            var player = WorldBuilder.Group(root, "InnMusic");
            player.position = musicianStool.position + Vector3.up * 1.1f;
            var music = player.gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = false;
            music.spatialBlend = 1f;
            music.rolloffMode = AudioRolloffMode.Linear;
            music.minDistance = 3f;
            music.maxDistance = 22f;
            music.volume = 0.7f;
            music.outputAudioMixerGroup = bank.Mixer.FindMatchingGroups("Music")[0];
            var wall = player.gameObject.AddComponent<AudioLowPassFilter>();
            wall.cutoffFrequency = 900f;
            Wiring.Wire(root.gameObject.AddComponent<TownSounds>(), ("_bell", bell), ("_music", music), ("_wall", wall),
                ("_tunes", new[] { AudioSetup.Clip("Music_Inn_Morning"), AudioSetup.Clip("Music_Inn_River") }),
                ("_room", room), ("_listener", Object.FindAnyObjectByType<AudioListener>().transform), ("_inn", inn),
                ("_flow", Object.FindAnyObjectByType<Flow.GameFlow>()));
        }

        /// <summary>The stew in its bowl, with its material, as a prefab the service instantiates.</summary>
        private static GameObject DishPrefab()
        {
            const string path = TripoProps.Folder + "Stew/Stew.prefab";
            var temp = new GameObject("Stew");
            GameObject model = TripoProps.Place("Stew", temp.transform, Vector3.zero, Quaternion.identity, "Bowl");
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            GameObject prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        /// <summary>Turns a prop about the vertical so that the long side of its mesh runs along a direction.</summary>
        private static void AlignLong(GameObject prop, Vector3 direction)
        {
            MeshFilter filter = prop.GetComponentInChildren<MeshFilter>();
            Vector3 size = filter.sharedMesh.bounds.size;
            Vector3 along = Vector3.ProjectOnPlane(filter.transform.TransformDirection(size.x >= size.z ? Vector3.right : Vector3.forward), Vector3.up).normalized;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            prop.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(along, flat, Vector3.up), 0f) * prop.transform.rotation;
            Physics.SyncTransforms();
        }

        private static float Top(GameObject prop)
        {
            Physics.SyncTransforms();
            return prop.GetComponentInChildren<MeshRenderer>().bounds.max.y;
        }

        private static void Solid(GameObject prop, bool box)
        {
            foreach (MeshFilter filter in prop.GetComponentsInChildren<MeshFilter>())
            {
                if (box)
                {
                    var b = filter.gameObject.AddComponent<BoxCollider>();
                    b.center = filter.sharedMesh.bounds.center;
                    b.size = filter.sharedMesh.bounds.size;
                }
                else filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                filter.gameObject.layer = ProjectSetup.PropsLayer;
            }
        }
    }
}
