using System.Collections.Generic;
using System.Linq;
using Aetherforge.World;
using Aetherforge.World.Life;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Town-wide life (phases 1.4 to 1.7 in Unity): rain shelters, clothes, footprints.</summary>
    internal static class LifeBuilder
    {
        public static void Build(Transform life, GameObject player)
        {
            Rain(life, player);
            Firewood(life);
        }

        /// <summary>
        /// Branches on the dry south bank of the stream, near the ford and the bridge (Tripo driftwood branch), and the
        /// wood box by the inn's hearth where they are delivered.
        /// </summary>
        private static void Firewood(Transform life)
        {
            Transform root = WorldBuilder.Group(life, "Firewood");
            Terrain terrain = Terrain.activeTerrain;
            float Height(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
            var random = new System.Random(41);
            int n = 0;
            foreach (float x in new[] { -7f, -4.5f, -2f, 9f, 11.5f, 14f })
            {
                Vector2 across = new Vector2(-(ValleyLayout.StreamZ(x + 0.5f) - ValleyLayout.StreamZ(x - 0.5f)), 1f).normalized;
                Vector2 centre = new Vector2(x, ValleyLayout.StreamZ(x));
                for (float d = 2.8f; d < 6f; d += 0.2f)
                {
                    Vector2 p = centre - across * d;
                    float h = Height(p);
                    if (h < ValleyLayout.WaterLevel + 0.15f || Mathf.Abs(Height(p + Vector2.right * 0.4f) - h) > 0.25f) continue;
                    bool longOne = n % 3 == 2;
                    var branch = new GameObject("Branch" + n) { layer = ProjectSetup.InteractableLayer };
                    branch.transform.SetParent(root);
                    branch.transform.SetPositionAndRotation(new Vector3(p.x, h, p.y), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                    GameObject model = TripoProps.Place("Branch", branch.transform, branch.transform.position, branch.transform.rotation, "Model");
                    model.transform.localScale *= longOne ? 1f : 0.6f;
                    Transform focus = WorldBuilder.Group(branch.transform, "Focus");
                    focus.position = branch.transform.position + Vector3.up * 0.15f;
                    var zone = branch.AddComponent<SphereCollider>();
                    zone.isTrigger = true;
                    zone.radius = 0.45f;
                    zone.center = Vector3.up * 0.15f;
                    Wiring.Wire(branch.AddComponent<Interaction.BranchPickup>(), ("_id", "branch.ford." + n), ("_size", longOne ? 1 : 0), ("_focus", focus), ("_visual", model));
                    n++;
                    break;
                }
            }

            Transform inn = GameObject.Find("World/Village/Inn").transform;
            var box = new GameObject("WoodBox") { layer = ProjectSetup.InteractableLayer };
            box.transform.SetParent(root);
            box.transform.SetPositionAndRotation(inn.TransformPoint(new Vector3(1.15f, HouseBuilder.FloorLevel, -3.7f)), inn.rotation);
            GameObject pile = TripoProps.Place("Branch", box.transform, box.transform.position, box.transform.rotation, "Pile");
            pile.transform.localScale *= 0.7f;
            Transform boxFocus = WorldBuilder.Group(box.transform, "Focus");
            boxFocus.position = box.transform.position + Vector3.up * 0.3f;
            var boxZone = box.AddComponent<SphereCollider>();
            boxZone.isTrigger = true;
            boxZone.radius = 0.5f;
            boxZone.center = Vector3.up * 0.3f;
            Wiring.Wire(box.AddComponent<Interaction.WoodDelivery>(), ("_place", "inn"), ("_focus", boxFocus));
        }

        /// <summary>
        /// Shelters found on the real scene: the passage of the south gate and the eaves in front of each house, kept
        /// only where a roof really stands above; two places under each eave, four under the gate.
        /// </summary>
        private static void Rain(Transform life, GameObject player)
        {
            Transform root = WorldBuilder.Group(life, "Rain");
            Physics.SyncTransforms();
            int roofs = (1 << 0) | (1 << ProjectSetup.PropsLayer);
            var shelters = new List<Transform>();
            var capacities = new List<int>();
            void Candidate(string name, Vector3 at, int capacity)
            {
                // Covered with a margin: a body that stops a little short of the point is still under the roof.
                foreach (Vector3 offset in new[] { Vector3.zero, Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    if (!Physics.Raycast(at + offset * 0.45f + Vector3.up * 1.9f, Vector3.up, 12f, roofs, QueryTriggerInteraction.Ignore)) return;
                if (Physics.CheckCapsule(at + Vector3.up * 0.35f, at + Vector3.up * 1.6f, 0.3f, roofs, QueryTriggerInteraction.Ignore)) return;
                Transform t = WorldBuilder.Group(root, name);
                t.position = at;
                shelters.Add(t);
                capacities.Add(capacity);
            }
            Candidate("shelter.gate", WorldBuilder.OnGround(BethelGateBuilder.Site), 4);
            // Indoors: the inn's taproom takes in six people from the rain; they go in by the door.
            Transform inn = GameObject.Find("World/Village/Inn").transform;
            Transform innDoor = WorldBuilder.Group(root, "shelter.inside.inn");
            Vector3 step = inn.TransformPoint(new Vector3(1f, 0f, 6.2f));
            innDoor.position = WorldBuilder.OnGround(new Vector2(step.x, step.z));
            shelters.Add(innDoor);
            capacities.Add(6);
            foreach (HouseSpec house in WorldBuilder.Houses)
            {
                Transform built = GameObject.Find("World/Village/" + house.Name)?.transform;
                Transform door = built != null ? built.Find("Doorway") : null;
                if (door == null) continue;
                // Beside the door, against the façade: never in front of the door itself.
                foreach (float side in new[] { -1.6f, 1.6f })
                {
                    Vector3 local = door.localPosition + new Vector3(side, 0f, 0.75f);
                    Vector3 world = built.TransformPoint(local);
                    Candidate("shelter." + house.Name.ToLowerInvariant() + (side < 0 ? ".left" : ".right"), WorldBuilder.OnGround(new Vector2(world.x, world.z)), 2);
                }
            }

            Material print = EffectsBuilder.Sprite("MI_Footprint", "T_SoftDot", new Color(0.05f, 0.05f, 0.06f, 0.35f), false);
            Wiring.Wire(root.gameObject.AddComponent<RainLife>(), ("_village", Object.FindAnyObjectByType<VillageLife>()), ("_shelters", shelters.ToArray()),
                ("_capacities", capacities.ToArray()), ("_player", player.transform),
                ("_print", print), ("_roofs", roofs), ("_waterLevel", ValleyLayout.WaterLevel));
        }
    }
}
