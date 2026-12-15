using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Makes the furniture and objects of the valley usable: tables take objects, chairs move, jars are carried,
    /// the fountain and the stream can be drunk from. Every object gets an identifier made from its authored place,
    /// so saves keep finding it as long as the layout does not change.
    /// </summary>
    internal static class InteractionBuilder
    {
        /// <summary>Name of the model, text key of the object, carried with both hands.</summary>
        private static readonly Dictionary<string, (string key, bool twoHanded)> Portables = new Dictionary<string, (string, bool)>
        {
            ["Mug"] = ("mug", false), ["Vase_2"] = ("jar", true), ["Vase_4"] = ("jar", true), ["Pot_1"] = ("pot", true),
            ["Book_Stack_1"] = ("book", false), ["Bucket_Wooden_1"] = ("bucket", false), ["FarmCrate_Apple"] = ("apples", true),
            ["FarmCrate_Empty"] = ("basket", true), ["Bottle_1"] = ("bottle", false)
        };

        private static readonly string[] Movables = { "Chair_1", "Stool" };

        public static void Build(Transform world, Terrain terrain)
        {
            Transform root = WorldBuilder.Group(world, "Interactions");
            ExtraObjects(world.Find("Village"));
            Surfaces(world);
            MovableFurniture(world);
            PortableObjects(world);
            Fountain(root, world);
            Stream(root, terrain);
            FishingBuilder.Spots(root, terrain, Paths.Require<Session.GameAssets>(ContentSetup.Game));
            FishingBuilder.Rack(root, terrain, ValleyLayout.Bridge + new Vector2(2.6f, -5.2f));
        }

        public static string Key(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "{0:0.0}_{1:0.0}", p.x, p.z).Replace('.', 'p').Replace('-', 'm');

        /// <summary>A few more things to carry, where a villager would leave them.</summary>
        private static void ExtraObjects(Transform village)
        {
            Transform group = WorldBuilder.Group(village, "Carryable");
            void Put(string model, float x, float z, float yaw)
            {
                Vector3 p = WorldBuilder.OnGround(new Vector2(x, z));
                WorldBuilder.Place(Paths.Quaternius + "/Props/Models/" + model + ".fbx", group, p, Quaternion.Euler(0f, yaw, 0f), 1f);
            }
            Put("FarmCrate_Apple", 8.4f, 5.4f, 20f);
            Put("FarmCrate_Empty", -10.2f, 6.6f, 70f);
            Put("Vase_2", -6.6f, -3.6f, 0f);
        }

        /// <summary>Only furniture groups: the houses reuse some models as window boxes, high on their walls.</summary>
        private static readonly string[] FurnitureGroups = { "Interior", "Dressing", "Market", "Carryable", "WorkshopYard" };

        private static IEnumerable<Transform> Named(Transform world, string model) =>
            world.GetComponentsInChildren<Transform>(true).Where(t => t.name == model && t.GetComponentInParent<WorldObject>() == null
                && t.parent != null && FurnitureGroups.Contains(t.parent.name));

        private static void Surfaces(Transform world)
        {
            foreach (Transform table in Named(world, "Table_Large").ToArray())
            {
                BoxCollider box = table.GetComponentInChildren<BoxCollider>();
                if (box == null) continue;
                var surface = box.gameObject.AddComponent<PlacementSurface>();
                Wiring.Wire(surface, ("_id", "surface.table." + Key(table.position)));
            }
        }

        private static void MovableFurniture(Transform world)
        {
            foreach (string model in Movables)
                foreach (Transform chair in Named(world, model).ToArray())
                {
                    Bounds bounds = Measure(chair);
                    var movable = chair.gameObject.AddComponent<WorldObject>();
                    Wiring.Wire(movable, ("_id", "object.chair." + Key(chair.position)), ("_kind", (int)ObjectKind.Movable), ("_nameKey", "chair"), ("_upright", Upright(chair)),
                        ("_twoHanded", 1), ("_radius", Mathf.Max(bounds.extents.x, bounds.extents.z)), ("_height", bounds.size.y));
                }
        }

        private static void PortableObjects(Transform world)
        {
            foreach (KeyValuePair<string, (string key, bool twoHanded)> kind in Portables)
                foreach (Transform item in Named(world, kind.Key).ToArray())
                {
                    Bounds bounds = Measure(item);
                    // Jars and pots at the size of real ones (phase 2.8.3): the models came 70 cm wide, wider than
                    // the shoulders, so no pair of hands could hold them. Scaled about their base, which stays put.
                    if (kind.Value.key == "jar" || kind.Value.key == "pot")
                    {
                        float fit = Mathf.Min(1f, Mathf.Min(0.5f / bounds.size.y, 0.2f / Mathf.Max(bounds.extents.x, bounds.extents.z)));
                        if (fit < 0.999f)
                        {
                            float floor = bounds.min.y;
                            item.localScale *= fit;
                            Bounds scaled = Measure(item);
                            item.position += Vector3.up * (floor - scaled.min.y);
                            bounds = Measure(item);
                        }
                    }
                    // One box on the object itself, on the interactable layer: solid, and found by the player's scan.
                    foreach (Collider old in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
                    foreach (Transform part in item.GetComponentsInChildren<Transform>()) part.gameObject.layer = ProjectSetup.InteractableLayer;
                    var box = item.gameObject.AddComponent<BoxCollider>();
                    box.center = item.InverseTransformPoint(bounds.center);
                    Vector3 scale = item.lossyScale;
                    box.size = new Vector3(bounds.size.x / Mathf.Abs(scale.x), bounds.size.y / Mathf.Abs(scale.y), bounds.size.z / Mathf.Abs(scale.z));
                    var portable = item.gameObject.AddComponent<WorldObject>();
                    Wiring.Wire(portable, ("_id", "object." + kind.Value.key + "." + Key(item.position)), ("_kind", (int)ObjectKind.Portable), ("_nameKey", kind.Value.key), ("_upright", Upright(item)),
                        ("_twoHanded", kind.Value.twoHanded ? 1 : 0), ("_radius", Mathf.Max(bounds.extents.x, bounds.extents.z)), ("_height", bounds.size.y));
                }
        }

        /// <summary>The model asset's own rotation: what stands it upright before any heading is applied.</summary>
        private static Quaternion Upright(Transform item)
        {
            GameObject source = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
            return source != null ? source.transform.rotation : Quaternion.identity;
        }

        private static Bounds Measure(Transform item)
        {
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers) bounds.Encapsulate(part.bounds);
            return bounds;
        }

        // ------------------------------------------------------------ water

        /// <summary>Four places on the rim, facing out, and two places to drink, between the spouts.</summary>
        private static void Fountain(Transform root, Transform world)
        {
            Transform fountain = world.GetComponentsInChildren<Transform>().First(t => t.name == "Fountain");
            Vector3 centre = fountain.position;
            Transform group = WorldBuilder.Group(root, "Fountain");
            // On the middle of the rim, feet resting on the low step below it.
            const float rimTop = 0.70f, rimRadius = 2.30f, waterHeight = 0.5f;
            for (int i = 0; i < 4; i++)
            {
                float angle = 60f + 90f * i;
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Transform seat = WorldBuilder.Group(group, "FountainSeat" + i);
                seat.SetPositionAndRotation(centre + outward * rimRadius + Vector3.up * rimTop, Quaternion.LookRotation(outward));
                seat.gameObject.layer = ProjectSetup.InteractableLayer;
                var zone = seat.gameObject.AddComponent<SphereCollider>();
                zone.isTrigger = true;
                zone.radius = 0.32f;
                Wiring.Wire(seat.gameObject.AddComponent<Seat>(), ("_id", "seat.fountain." + i), ("_approachDistance", 0.62f),
                    ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer)));
            }
            Audio.SoundBank bank = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath);
            for (int i = 0; i < 2; i++)
            {
                float angle = 15f + 180f * i;
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                // Just clear of the rim (body radius 0.3, rim 2.57), leaning over it.
                Vector3 stand = centre + outward * 2.9f;
                stand.y = WorldBuilder.OnGround(new Vector2(stand.x, stand.z)).y;
                Spot(group, "FountainDrink" + i, "water.fountain." + i, stand, centre + outward * 1.95f + Vector3.up * waterHeight, false, bank);
            }
            // The water falling from the four spouts.
            for (int i = 0; i < 4; i++)
            {
                float angle = fountain.eulerAngles.y + Mathf.Rad2Deg * (0.4f + Mathf.PI * 0.5f * i);
                Vector3 spout = centre + Quaternion.Euler(0f, 90f - angle, 0f) * Vector3.forward * 1.45f + Vector3.up * (waterHeight + 0.02f);
                EffectsBuilder.Splash(group, spout);
            }
            var loop = new GameObject("FountainSound").AddComponent<AudioSource>();
            loop.transform.SetParent(group);
            loop.transform.position = centre + Vector3.up * 1f;
            loop.clip = AudioSetup.Clip("Fountain_Loop");
            loop.loop = true;
            loop.playOnAwake = true;
            loop.spatialBlend = 1f;
            loop.rolloffMode = AudioRolloffMode.Linear;
            loop.minDistance = 2f;
            loop.maxDistance = 16f;
            loop.volume = 0.55f;
            loop.outputAudioMixerGroup = bank.Ambience;
        }

        /// <summary>
        /// Drinking places on gentle banks of the stream, found by probing the real terrain: dry flat ground within
        /// arm's reach of water. Banks that are too steep or too high are left out.
        /// </summary>
        private static void Stream(Transform root, Terrain terrain)
        {
            Transform group = WorldBuilder.Group(root, "Stream");
            Audio.SoundBank bank = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath);
            float Height(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
            int made = 0;
            foreach (float x in new[] { -9f, -14f, 13f, 19f, -4f })
            {
                if (made == 3) break;
                Vector2 across = new Vector2(-(ValleyLayout.StreamZ(x + 0.5f) - ValleyLayout.StreamZ(x - 0.5f)), 1f).normalized;
                Vector2 centre = new Vector2(x, ValleyLayout.StreamZ(x));
                // South bank: the first place, walking out of the water, that is dry, gentle and still within reach of it.
                for (float d = 2.6f; d < 5f; d += 0.1f)
                {
                    Vector2 p = centre - across * d;
                    float h = Height(p);
                    if (h < ValleyLayout.WaterLevel + 0.12f) continue;
                    if (h > ValleyLayout.WaterLevel + 0.6f) break;
                    if (Mathf.Abs(Height(p + across * 0.3f) - Height(p - across * 0.3f)) > 0.3f) continue;
                    Vector2 water2 = centre - across * (d - 0.95f);
                    if (Height(water2) > ValleyLayout.WaterLevel - 0.03f) break;
                    var stand = new Vector3(p.x, h, p.y);
                    if (Physics.CheckSphere(stand + Vector3.up * 0.9f, 0.35f, ~(1 << ProjectSetup.InteractableLayer), QueryTriggerInteraction.Ignore)) break;
                    Spot(group, "StreamDrink" + made, "water.stream." + made, stand, new Vector3(water2.x, ValleyLayout.WaterLevel, water2.y), true, bank);
                    made++;
                    break;
                }
            }
        }

        private static void Spot(Transform parent, string name, string id, Vector3 stand, Vector3 water, bool kneel, Audio.SoundBank bank)
        {
            Transform spot = WorldBuilder.Group(parent, name);
            Vector3 facing = water - stand;
            facing.y = 0f;
            spot.SetPositionAndRotation(stand, Quaternion.LookRotation(facing));
            spot.gameObject.layer = ProjectSetup.InteractableLayer;
            var zone = spot.gameObject.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = 0.45f;
            zone.center = Vector3.up * 0.4f;
            Transform point = WorldBuilder.Group(spot, "Water");
            point.position = water;
            ParticleSystem ripple = EffectsBuilder.Ripple(spot, water + Vector3.up * 0.01f);
            var sound = spot.gameObject.AddComponent<AudioSource>();
            sound.clip = AudioSetup.Clip("Water_Scoop");
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.maxDistance = 12f;
            sound.outputAudioMixerGroup = bank.Effects;
            Wiring.Wire(spot.gameObject.AddComponent<WaterSpot>(), ("_id", id), ("_water", point), ("_kneel", kneel ? 1 : 0), ("_ripple", ripple), ("_sound", sound));
        }
    }
}
