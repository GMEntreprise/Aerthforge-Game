using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.World;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.World;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The eight residents of the village and the places of their day. Routines only link places with a clear
    /// straight walk between them; <see cref="Validation"/> checks it on every generated scene.
    /// </summary>
    internal static class VillageBuilder
    {
        private readonly struct Place
        {
            public readonly string Id;
            public readonly Vector2 Position;
            public readonly Vector2 LookAt;

            public Place(string id, float x, float z, float lookX, float lookZ)
            {
                Id = id;
                Position = new Vector2(x, z);
                LookAt = new Vector2(lookX, lookZ);
            }
        }

        private static readonly Place[] Places =
        {
            new Place("spot.mael.whetstone", 10.3f, -7.3f, 12.3f, -7.3f),
            new Place("spot.mael.stand", 10.4f, -3.6f, 12.4f, -3.6f),
            new Place("spot.mael.watch", 7.5f, -9f, 0f, 0f),
            new Place("spot.lina.flowers", -7.2f, 13.2f, -8.6f, 14.6f),
            new Place("spot.lina.river", -6.8f, 21.6f, -6.8f, 26f),
            new Place("spot.orin.stall", 7.6f, 5.9f, 6.0f, 7.6f),
            new Place("spot.orin.crates", 9.6f, 4.2f, 8.4f, 5.4f),
            new Place("spot.alba.watch", -3.4f, 5.6f, 0f, 0f),
            new Place("spot.tobias.boards", 10.6f, 11.6f, 12.8f, 12.6f),
            new Place("spot.tobias.gate", 9.6f, -13.6f, 10.6f, -18.5f),
            new Place("spot.mira.home", 0f, 0f, 0f, 0f),
            new Place("spot.tobias.home", 0f, 0f, 0f, 0f),
            new Place("spot.mira.square", 6.5f, -6f, 0f, 0f),
            new Place("spot.elian.path", -1.2f, -24f, -1.2f, -14f),
            new Place("spot.elian.square", 3.5f, -8.5f, 0f, 0f),
            new Place("spot.elian.bridge", 6.2f, 19f, 4f, 26f),
            new Place("spot.neria.bank", -16.5f, 24.6f, -16.5f, 28f),
            new Place("spot.neria.herbs", -18f, 10.8f, -20f, 12f),
            // 3.1F: the Watchers' Gate is kept from inside, one guard each side of the passage, eyes on the road.
            new Place("spot.aldric.gate", -4.1f, -15.6f, -4.1f, -26f),
            new Place("spot.aldric.walk", -6.5f, -13.5f, -0.75f, -19f),
            new Place("spot.bastien.gate", 2.6f, -15.6f, 2.6f, -26f),
            new Place("spot.corentin.bank", 14f, 23.4f, 14f, 27.5f),
            new Place("spot.corentin.nets", 12.2f, 21.8f, 14f, 25f)
        };

        private static VillageResident.Step Do(ResidentActivity activity, string spot, float seconds, params float[] via) =>
            new VillageResident.Step
            {
                Activity = activity, Spot = spot, Seconds = seconds, From = -1, To = -1,
                Via = Enumerable.Range(0, via.Length / 2).Select(i => new Vector2(via[2 * i], via[2 * i + 1])).ToArray()
            };

        /// <summary>A step open only for the evening meal, 19 h to 21 h.</summary>
        private static VillageResident.Step Evening(VillageResident.Step step)
        {
            step.From = 19;
            step.To = 21;
            return step;
        }

        /// <summary>Who wears which of the user's characters (Content/Characters/Tripo): the role decides.</summary>
        internal static readonly System.Collections.Generic.Dictionary<string, string> ResidentModels = new System.Collections.Generic.Dictionary<string, string>
        {
            ["mael"] = "BlackBlacksmith", ["lina"] = "MedievalGirl", ["orin"] = "MiddleAgedMan", ["alba"] = "FemaleAdventurer",
            ["tobias"] = "ManInGrey", ["mira"] = "MedievalWoman", ["elian"] = "HoodedAdventurer", ["neria"] = "ArcherFemale",
            ["aldric"] = "GuardKnight", ["bastien"] = "KnightWarrior", ["corentin"] = "Fisherman"
        };

        private static readonly (string id, float x, float z, string home, string[] look, VillageResident.Step[] day)[] Roster =
        {
            ("mael", 10.3f, -7.3f, null,
                new[] { "face.beard=full", "skin.tone=copper", "hair.style=shaved", "outfit.torso=equipment.torso.artisan", "outfit.hands=equipment.hands.artisan", "outfit.legs=equipment.legs.artisan", "dye.torso=slate" },
                new[] { Do(ResidentActivity.Work, "spot.mael.whetstone", 18f), Do(ResidentActivity.Work, "spot.mael.stand", 12f), Do(ResidentActivity.Observe, "spot.mael.watch", 8f) }),
            ("lina", -7.2f, 13.2f, null,
                new[] { "body.type=slight", "skin.tone=rose", "hair.style=buns", "hair.colour=copper", "skin.marks=freckles", "dye.torso=forest", "outfit.scarf=none" },
                new[] { Do(ResidentActivity.Work, "spot.lina.flowers", 16f), Do(ResidentActivity.Observe, "spot.lina.river", 10f) }),
            ("orin", 7.6f, 5.9f, null,
                new[] { "shape.build=0.8", "skin.tone=ebony", "face.shape=broad", "hair.style=curly", "dye.torso=teal", "outfit.back=equipment.back.satchel", "outfit.feet=equipment.feet.artisan" },
                new[] { Do(ResidentActivity.Work, "spot.orin.stall", 20f), Do(ResidentActivity.Work, "spot.orin.crates", 8f) }),
            ("alba", -3.4f, 5.6f, null,
                new[] { "body.type=slight", "skin.tone=honey", "hair.style=long", "face.shape=soft", "dye.scarf=ivory", "hair.colour=ash" },
                new[] { Do(ResidentActivity.Sit, "seat.bench.m4p6_2p8.left", 40f, -2.6f, 3f), Do(ResidentActivity.Sit, "seat.fountain.3", 30f), Do(ResidentActivity.Observe, "spot.alba.watch", 8f) }),
            // Tobias shares the miller's house with Mira (phase 1.7E): home for the evening meal, then the night.
            ("tobias", 10.6f, 11.6f, "MillerHouse",
                new[] { "shape.height=1.04", "face.shape=angular", "face.beard=full", "hair.colour=auburn", "dye.torso=rust", "outfit.hands=equipment.hands.artisan", "outfit.legs=equipment.legs.artisan" },
                new[] { Do(ResidentActivity.Work, "spot.tobias.boards", 20f), Do(ResidentActivity.Work, "spot.tobias.gate", 14f), Evening(Do(ResidentActivity.Inside, "spot.tobias.home", 60f, 10.2f, 3f, 9.6f, 12.5f)) }),
            ("mira", 6.5f, -6f, "MillerHouse",
                new[] { "body.type=slight", "shape.height=0.96", "skin.tone=olive", "hair.style=ponytail", "outfit.scarf=none", "outfit.torso=equipment.torso.artisan", "dye.torso=ivory" },
                new[] { Do(ResidentActivity.Inside, "spot.mira.home", 30f, 10.2f, 3f, 9.6f, 12.5f), Do(ResidentActivity.Observe, "spot.mira.square", 12f, 9.6f, 12.5f, 10.2f, 3f) }),
            ("elian", -1.2f, -24f, null,
                new[] { "face.shape=slender", "hair.style=shaved", "skin.tone=amber", "outfit.head=equipment.head.hood", "outfit.back=equipment.back.satchel", "dye.scarf=burgundy" },
                new[] { Do(ResidentActivity.Observe, "spot.elian.path", 6f), Do(ResidentActivity.Observe, "spot.elian.square", 10f),
                    Do(ResidentActivity.Observe, "spot.elian.bridge", 12f, 9f, -1f, 9.8f, 12f), Do(ResidentActivity.Observe, "spot.elian.square", 6f, 9.8f, 12f, 9f, -1f) }),
            ("aldric", -4.1f, -15.6f, null, new string[0],
                new[] { Do(ResidentActivity.Observe, "spot.aldric.gate", 45f), Do(ResidentActivity.Observe, "spot.aldric.walk", 10f) }),
            ("bastien", 2.6f, -15.6f, null, new string[0],
                new[] { Do(ResidentActivity.Observe, "spot.bastien.gate", 60f) }),
            ("corentin", 14f, 23.4f, null, new string[0],
                new[] { Do(ResidentActivity.Observe, "spot.corentin.bank", 40f), Do(ResidentActivity.Work, "spot.corentin.nets", 15f) }),
            ("neria", -18f, 10.8f, null,
                new[] { "body.type=slight", "skin.tone=chestnut", "hair.style=curly", "eyes.colour=sage", "dye.torso=moss", "outfit.back=equipment.back.satchel", "hair.colour=ink" },
                new[] { Do(ResidentActivity.Work, "spot.neria.bank", 14f, -20.5f, 13.5f, -20.5f, 22.5f), Do(ResidentActivity.Work, "spot.neria.herbs", 12f, -20.5f, 22.5f, -20.5f, 13.5f) })
        };

        public static IEnumerable<VillageResident.Step> StepsOf(string resident) => Roster.First(r => r.id == resident).day;

        public static void Residents(Transform life, Transform player, Camera camera, PlayerInteractor interactor)
        {
            Terrain terrain = Terrain.activeTerrain;
            Transform spots = WorldBuilder.Group(life, "ResidentSpots");
            foreach (Place place in Places)
            {
                Transform spot = WorldBuilder.Group(spots, place.Id);
                Vector3 position = WorldBuilder.OnGround(place.Position);
                Vector3 look = WorldBuilder.OnGround(place.LookAt) + Vector3.up * 0.8f;
                // A resident waiting at home stands beside the threshold, never in front of the door.
                var home = Roster.FirstOrDefault(r => r.home != null && place.Id == "spot." + r.id + ".home");
                if (home.id != null)
                {
                    Door door = Object.FindObjectsByType<Door>(FindObjectsInactive.Include).First(d => d.Id == "brumeval." + home.home.ToLowerInvariant() + ".door");
                    Vector3 forward = Vector3.ProjectOnPlane(door.transform.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
                    // Two people of one house wait side by side, not in each other.
                    int rank = Roster.Where(r => r.home == home.home).Select(r => r.id).ToList().IndexOf(home.id);
                    Vector3 beside = door.transform.position + forward * 1.3f + right * (1.9f + 0.8f * rank);
                    position = WorldBuilder.OnGround(new Vector2(beside.x, beside.z));
                    look = door.FocusPoint;
                }
                Vector3 facing = look - position;
                facing.y = 0f;
                spot.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
                Transform target = WorldBuilder.Group(spot, "LookAt");
                target.position = look;
                Wiring.Wire(spot.gameObject.AddComponent<ResidentSpot>(), ("_id", place.Id), ("_lookAt", target));
            }

            var residents = new VillageResident[Roster.Length];
            // 3.1F: every resident wears one of the user's rigged Tripo characters (animation-2.0), chosen for the role.
            Audio.SoundBank bank = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath);
            for (int i = 0; i < Roster.Length; i++)
            {
                var r = Roster[i];
                var go = new GameObject(char.ToUpper(r.id[0]) + r.id.Substring(1)) { layer = ProjectSetup.InteractableLayer };
                go.transform.SetParent(life);
                go.transform.position = WorldBuilder.OnGround(new Vector2(r.x, r.z));
                var body = go.AddComponent<CapsuleCollider>();
                body.height = 1.7f;
                body.radius = 0.29f;
                body.center = Vector3.up * 0.87f;
                var voice = go.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.minDistance = 1.5f;
                voice.maxDistance = 12f;
                voice.outputAudioMixerGroup = bank.Voices;
                string door = r.home == null ? string.Empty : "brumeval." + r.home.ToLowerInvariant() + ".door";
                if (r.home != null && !Object.FindObjectsByType<Door>(FindObjectsInactive.Include).Any(d => d.Id == door))
                    throw new System.InvalidOperationException(r.id + " lives behind " + door + ", which does not exist");
                residents[i] = Wiring.Wire(go.AddComponent<VillageResident>(), ("_id", r.id), ("_nameKey", "resident." + r.id + ".name"),
                    ("_view", CharacterBuilder.Build(go.transform, "Character", ProjectSetup.InteractableLayer, true, ResidentModels.TryGetValue(r.id, out string model) ? model : null)), ("_appearance", r.look),
                    ("_pace", 0.9f + 0.06f * i), ("_homeDoor", door), ("_voice", voice), ("_nightWatch", r.id == "elian"));
                // Steps are a struct array: written through the serialized object.
                var serialized = new UnityEditor.SerializedObject(residents[i]);
                var steps = serialized.FindProperty("_steps");
                steps.arraySize = r.day.Length;
                for (int s = 0; s < r.day.Length; s++)
                {
                    var step = steps.GetArrayElementAtIndex(s);
                    step.FindPropertyRelative("Activity").enumValueIndex = (int)r.day[s].Activity;
                    step.FindPropertyRelative("Spot").stringValue = r.day[s].Spot;
                    step.FindPropertyRelative("Seconds").floatValue = r.day[s].Seconds;
                    step.FindPropertyRelative("From").intValue = r.day[s].From;
                    step.FindPropertyRelative("To").intValue = r.day[s].To;
                    var via = step.FindPropertyRelative("Via");
                    via.arraySize = r.day[s].Via.Length;
                    for (int v = 0; v < via.arraySize; v++) via.GetArrayElementAtIndex(v).vector2Value = r.day[s].Via[v];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var catalog = Paths.LoadOrCreate(Paths.Settings + "/Audio/Voices.asset", ScriptableObject.CreateInstance<VoiceCatalog>);
            Wiring.Wire(life.gameObject.AddComponent<VillageLife>(), ("_residents", residents), ("_player", player), ("_camera", camera),
                ("_flow", Object.FindAnyObjectByType<GameFlow>()), ("_hud", Object.FindAnyObjectByType<GameHud>()), ("_interactor", interactor), ("_voices", catalog));
        }
    }
}
