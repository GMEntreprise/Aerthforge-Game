using System.Collections.Generic;
using Aetherforge.Character;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Fishing in the valley: a spot on a real bank for each fishing place, a rod left on a rack by the bridge,
    /// and the player's rod, float and line. Spots are found by probing the terrain, like the drinking places.
    /// </summary>
    internal static class FishingBuilder
    {
        private const float Cast = 3.2f;

        public static void Spots(Transform root, Terrain terrain, GameAssets assets)
        {
            Transform group = WorldBuilder.Group(root, "Fishing");
            float Height(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
            var places = new List<PlaceEntry>(assets.Places);
            foreach (KeyValuePair<string, Domain.Activities.Waters> water in WorldContent.FishingWaters)
            {
                PlaceEntry place = places.Find(p => p.Id == water.Key);
                bool made = false;
                foreach (float dx in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f })
                {
                    float x = place.X + dx;
                    Vector2 across = new Vector2(-(ValleyLayout.StreamZ(x + 0.5f) - ValleyLayout.StreamZ(x - 0.5f)), 1f).normalized;
                    Vector2 centre = new Vector2(x, ValleyLayout.StreamZ(x));
                    // The bank on the side of the place, then the first dry, level ground walking out of the water.
                    float side = Mathf.Sign(Vector2.Dot(new Vector2(place.X, place.Z) - centre, across));
                    if (side == 0f) side = -1f;
                    for (float d = 2.4f; d < 5.5f && !made; d += 0.1f)
                    {
                        Vector2 p = centre + across * side * d;
                        float h = Height(p);
                        if (h < ValleyLayout.WaterLevel + 0.25f) continue;
                        if (h > ValleyLayout.WaterLevel + 0.9f) break;
                        if (Mathf.Abs(Height(p + across * 0.3f) - Height(p - across * 0.3f)) > 0.35f) continue;
                        Vector2 target2 = p - across * side * Mathf.Min(Cast, d);
                        if (Height(target2) > ValleyLayout.WaterLevel - 0.1f) break;
                        var stand = new Vector3(p.x, h, p.y);
                        if (Physics.CheckSphere(stand + Vector3.up * 0.9f, 0.35f, ~(1 << ProjectSetup.InteractableLayer), QueryTriggerInteraction.Ignore)) break;
                        Spot(group, water.Key, water.Value, stand, new Vector3(target2.x, ValleyLayout.WaterLevel, target2.y));
                        place.X = p.x;
                        place.Z = p.y;
                        made = true;
                    }
                    if (made) break;
                }
                if (!made) Debug.LogWarning("No bank to fish from at " + water.Key);
            }
            assets.Places = places.ToArray();
            EditorUtility.SetDirty(assets);
        }

        private static void Spot(Transform parent, string placeId, Domain.Activities.Waters water, Vector3 stand, Vector3 target)
        {
            Transform spot = WorldBuilder.Group(parent, placeId);
            Vector3 facing = target - stand;
            facing.y = 0f;
            spot.SetPositionAndRotation(stand, Quaternion.LookRotation(facing));
            spot.gameObject.layer = ProjectSetup.InteractableLayer;
            var zone = spot.gameObject.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = 0.5f;
            zone.center = Vector3.up * 0.5f;
            Transform point = WorldBuilder.Group(spot, "Target");
            point.position = target;
            // A flat stone marks the place on the bank.
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(stone.GetComponent<Collider>());
            stone.name = "Marker";
            stone.transform.SetParent(spot, false);
            stone.transform.localPosition = new Vector3(0f, 0.01f, -0.35f);
            stone.transform.localScale = new Vector3(0.55f, 0.03f, 0.4f);
            stone.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("MI_RockTrim");
            Wiring.Wire(spot.gameObject.AddComponent<FishingSpot>(), ("_placeId", placeId), ("_water", (int)water), ("_target", point));
        }

        /// <summary>A post with a rod leaning on it, by the bridge, where anyone may take it.</summary>
        public static void Rack(Transform root, Terrain terrain, Vector2 at)
        {
            Transform rack = WorldBuilder.Group(root, "RodRack");
            float y = terrain.SampleHeight(new Vector3(at.x, 0f, at.y)) + terrain.transform.position.y;
            rack.SetPositionAndRotation(new Vector3(at.x, y, at.y), Quaternion.Euler(0f, 200f, 0f));
            rack.gameObject.layer = ProjectSetup.InteractableLayer;
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Post";
            post.layer = ProjectSetup.PropsLayer;
            post.transform.SetParent(rack, false);
            post.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            post.transform.localScale = new Vector3(0.12f, 0.6f, 0.12f);
            post.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("MI_WoodTrim");
            Transform rod = Rod(rack, out _);
            rod.localPosition = new Vector3(0.1f, 0.05f, 0.05f);
            rod.localRotation = Quaternion.Euler(-72f, 0f, 0f);
            var zone = rack.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(0.6f, 1.6f, 0.6f);
            zone.center = Vector3.up * 0.8f;
            Wiring.Wire(rack.gameObject.AddComponent<RodRack>(), ("_rod", rod.gameObject));
        }

        /// <summary>A rod along its local forward axis, butt at the origin; tip at its far end.</summary>
        private static Transform Rod(Transform parent, out Transform tip)
        {
            Transform rod = WorldBuilder.Group(parent, "FishingRod");
            Material wood = Paths.LoadOrCreate(Paths.Materials + "/MI_FishingRod.mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(0.36f, 0.22f, 0.11f));
                m.SetFloat("_Smoothness", 0.45f);
                return m;
            });
            (float from, float to, float width)[] parts = { (0f, 0.5f, 0.05f), (0.5f, 1.4f, 0.034f), (1.4f, 2.3f, 0.022f) };
            foreach ((float from, float to, float width) in parts)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = "Section";
                piece.transform.SetParent(rod, false);
                piece.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                piece.transform.localPosition = Vector3.forward * (from + to) * 0.5f;
                piece.transform.localScale = new Vector3(width, (to - from) * 0.5f, width);
                piece.GetComponent<MeshRenderer>().sharedMaterial = wood;
                piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            GameObject reel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(reel.GetComponent<Collider>());
            reel.name = "Reel";
            reel.transform.SetParent(rod, false);
            reel.transform.localPosition = new Vector3(0f, -0.04f, 0.28f);
            reel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            reel.transform.localScale = new Vector3(0.07f, 0.015f, 0.07f);
            reel.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("MI_RockTrim");
            tip = WorldBuilder.Group(rod, "Tip");
            tip.localPosition = Vector3.forward * 2.3f;
            return rod;
        }

        /// <summary>The player's rod, float and line, driven by <see cref="FishingController"/>.</summary>
        public static FishingController Player(GameObject player, PlayerMotor motor, PlayerAnimationController animation, PlayerInputReader input, Audio.SoundBank bank)
        {
            Transform gear = WorldBuilder.Group(player.transform, "FishingGear");
            Transform rod = Rod(gear, out Transform tip);
            GameObject bob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bob.GetComponent<Collider>());
            bob.name = "Float";
            bob.transform.SetParent(gear, false);
            bob.transform.localScale = new Vector3(0.07f, 0.1f, 0.07f);
            bob.GetComponent<MeshRenderer>().sharedMaterial = Paths.LoadOrCreate(Paths.Materials + "/MI_FishingFloat.mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(0.82f, 0.18f, 0.12f));
                m.SetFloat("_Smoothness", 0.5f);
                return m;
            });
            var line = gear.gameObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.widthMultiplier = 0.006f;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = Paths.LoadOrCreate(Paths.Materials + "/MI_FishingLine.mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor", new Color(0.38f, 0.39f, 0.35f));
                return m;
            });
            ParticleSystem ripple = EffectsBuilder.Ripple(gear, Vector3.zero);
            var source = gear.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            source.outputAudioMixerGroup = bank.Effects;
            return Wiring.Wire(player.AddComponent<FishingController>(), ("_motor", motor), ("_animation", animation), ("_input", input),
                ("_rod", rod), ("_tip", tip), ("_float", bob.transform), ("_line", line), ("_ripple", ripple), ("_source", source),
                ("_cast", AudioSetup.Clip("Fishing_Cast")), ("_bite", AudioSetup.Clip("Fishing_Bite")), ("_reel", AudioSetup.Clip("Fishing_Reel")), ("_catch", AudioSetup.Clip("Fishing_Catch")));
        }
    }
}
