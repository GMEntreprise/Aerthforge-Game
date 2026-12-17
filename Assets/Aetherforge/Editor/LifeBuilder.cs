using System.Collections.Generic;
using System.Linq;
using Aetherforge.World;
using Aetherforge.World.Life;
using Horse = Aetherforge.World.Life.Horse;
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
            Gate();
            Water();
            Facade();
            Stable();
            Navigation();
            Animals(life);
        }

        /// <summary>
        /// The town's NavMesh (AI Navigation package), baked from the real colliders inside the walls: the paths the
        /// animals walk. The inn's closed door separates its taproom, where the cat lives, from the street.
        /// </summary>
        private static void Navigation()
        {
            var go = new GameObject("Navigation");
            go.transform.SetParent(GameObject.Find("World").transform);
            go.transform.position = new Vector3(-2f, 0f, 6f);
            var surface = go.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
            surface.collectObjects = Unity.AI.Navigation.CollectObjects.Volume;
            surface.center = Vector3.zero;
            surface.size = new Vector3(80f, 30f, 72f);
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << 0) | (1 << ProjectSetup.PropsLayer);
            surface.BuildNavMesh();
            string path = Paths.Generated + "/BrumevalNavMesh.asset";
            UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        /// <summary>The stable's dog and the inn's cat (CC0 animated models), on the NavMesh.</summary>
        private static void Animals(Transform life)
        {
            Transform root = WorldBuilder.Group(life, "Animals");
            Transform Point(string name, Vector3 at)
            {
                Transform t = WorldBuilder.Group(root, name);
                t.position = at;
                return t;
            }
            Vector3 Ground(float x, float z) => WorldBuilder.OnGround(new Vector2(x, z));
            Transform inn = GameObject.Find("World/Village/Inn").transform;
            Vector3 hearth = inn.TransformPoint(new Vector3(1.4f, HouseBuilder.FloorLevel, -2.4f));
            Animal(root, "Dog", "animal.dog", "animal.dog.pet", 0.75f, Point("home.stable", Ground(-7.5f, -12f)), Point("dry.stable", Ground(-10.4f, -10.6f)), 5f, true);
            Animal(root, "Cat", "animal.cat", "animal.cat.pet", 0.32f, Point("home.inn", inn.TransformPoint(new Vector3(-0.5f, HouseBuilder.FloorLevel, 0.3f))), Point("dry.inn", hearth), 2.5f, false);
        }

        private static void Animal(Transform root, string species, string id, string prompt, float height, Transform home, Transform dry, float range, bool approaches)
        {
            var go = new GameObject(species) { layer = ProjectSetup.InteractableLayer };
            go.transform.SetParent(root);
            go.transform.position = home.position;
            GameObject model = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(AnimalImport.Model(species)), go.transform);
            model.transform.localPosition = Vector3.zero;
            Physics.SyncTransforms();
            Bounds b = BoundsOf(model);
            model.transform.localScale *= height / b.size.y;
            // The long side of the body along the animal's +Z; the head is at the end farther from the tail bone.
            Physics.SyncTransforms();
            b = BoundsOf(model);
            Transform tail = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLowerInvariant().Contains("tail"));
            if (tail != null)
            {
                Vector3 toHead = Vector3.ProjectOnPlane(go.transform.position - tail.position, Vector3.up);
                model.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(toHead, go.transform.forward, Vector3.up), 0f) * model.transform.rotation;
            }
            Physics.SyncTransforms();
            b = BoundsOf(model);
            model.transform.position += Vector3.up * (go.transform.position.y - b.min.y);
            Animator animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.runtimeAnimatorController = Paths.Require<RuntimeAnimatorController>(AnimalImport.Controller(species));
            animator.applyRootMotion = false;
            foreach (Transform t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = ProjectSetup.InteractableLayer;
            var body = go.AddComponent<CapsuleCollider>();
            body.radius = Mathf.Max(0.12f, height * 0.3f);
            body.height = height;
            body.center = Vector3.up * height / 2f;
            body.isTrigger = true;
            var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = body.radius;
            agent.height = height;
            agent.speed = 1f;
            agent.angularSpeed = 300f;
            agent.acceleration = 6f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            Transform focus = WorldBuilder.Group(go.transform, "Focus");
            focus.position = go.transform.position + Vector3.up * height * 0.8f;
            Wiring.Wire(go.AddComponent<TownAnimal>(), ("_id", id), ("_promptKey", prompt), ("_home", home), ("_dryPlace", dry), ("_range", range),
                ("_approaches", approaches), ("_agent", agent), ("_animator", animator), ("_focus", focus));
        }

        /// <summary>
        /// Béthel's stable (phase 1.7B), west of the road just inside the south gate, clear of the gate's leaves: a
        /// timber shed with Silex's box, a tack corner and a yard in front; Tripo hay rack, trough and saddle; Silex,
        /// the CC0 horse with a skeleton and gaits (see Documentation/Tripo_A_Generer.md for a realistic rigged one).
        /// </summary>
        private static void Stable()
        {
            Transform root = WorldBuilder.Group(GameObject.Find("World/Village").transform, "Stable");
            Material wood = MaterialLibrary.Get("MI_WoodTrim_Plank"), beam = MaterialLibrary.Get("MI_WoodTrim_Log");
            const float x0 = -12.6f, x1 = -9.2f, z0 = -15.2f, z1 = -9f, height = 2.9f;
            float floor = WorldBuilder.OnGround(new Vector2((x0 + x1) / 2f, (z0 + z1) / 2f)).y;
            void Board(string name, Vector3 centre, Vector3 size, Material material, bool solid = true)
            {
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = name;
                b.transform.SetParent(root);
                b.transform.position = new Vector3(centre.x, floor + centre.y, centre.z);
                b.transform.localScale = size;
                b.GetComponent<MeshRenderer>().sharedMaterial = material;
                b.layer = ProjectSetup.PropsLayer;
                if (!solid) Object.DestroyImmediate(b.GetComponent<Collider>());
            }
            Board("BackWall", new Vector3(x0, height / 2f, (z0 + z1) / 2f), new Vector3(0.15f, height, z1 - z0), wood);
            Board("SouthWall", new Vector3((x0 + x1) / 2f, height / 2f, z0), new Vector3(x1 - x0, height, 0.15f), wood);
            Board("NorthWall", new Vector3((x0 + x1) / 2f, height / 2f, z1), new Vector3(x1 - x0, height, 0.15f), wood);
            Board("Partition", new Vector3((x0 + x1) / 2f - 0.3f, 0.7f, -11.9f), new Vector3(x1 - x0 - 0.6f, 1.4f, 0.12f), wood);
            foreach (float z in new[] { z0, -11.9f, z1 }) Board("Post", new Vector3(x1, height / 2f, z), new Vector3(0.2f, height, 0.2f), beam);
            Board("Roof", new Vector3((x0 + x1) / 2f + 0.2f, height + 0.08f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 1.2f, 0.16f, z1 - z0 + 0.6f), wood);
            Board("Lintel", new Vector3(x1, height - 0.1f, (z0 + z1) / 2f), new Vector3(0.22f, 0.22f, z1 - z0), beam);

            Vector3 At(float x, float z) => WorldBuilder.OnGround(new Vector2(x, z));
            GameObject rack = TripoProps.Place("HayRack", root, At(x0 + 0.45f, -13.6f), Quaternion.Euler(0f, 90f, 0f), "HayRack");
            Solid(rack);
            GameObject trough = TripoProps.Place("Trough", root, At(-10.4f, z0 + 0.45f), Quaternion.Euler(0f, 90f, 0f), "Trough");
            Solid(trough);
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "SaddleRail";
            rail.transform.SetParent(root);
            rail.transform.position = At(x0 + 0.35f, -10.3f) + Vector3.up * 1.0f;
            rail.transform.localScale = new Vector3(0.6f, 0.12f, 0.12f);
            rail.GetComponent<MeshRenderer>().sharedMaterial = beam;
            TripoProps.Place("Saddle", root, rail.transform.position + Vector3.up * 0.06f, Quaternion.Euler(0f, 90f, 0f), "SpareSaddle");

            Transform box = WorldBuilder.Group(root, "BoxSilex");
            box.SetPositionAndRotation(At(-10.9f, -13.5f), Quaternion.Euler(0f, 90f, 0f));
            Transform yard = WorldBuilder.Group(root, "Yard");
            yard.position = At(-7.5f, -12f);
            BuildHorse(root, box, yard);
        }

        private static void Solid(GameObject prop)
        {
            foreach (MeshFilter f in prop.GetComponentsInChildren<MeshFilter>())
            {
                var b = f.gameObject.AddComponent<BoxCollider>();
                b.center = f.sharedMesh.bounds.center;
                b.size = f.sharedMesh.bounds.size;
                f.gameObject.layer = ProjectSetup.PropsLayer;
            }
        }

        /// <summary>Silex: the animated CC0 horse, turned to face its own +Z, scaled to 1.6 m at the withers.</summary>
        private static void BuildHorse(Transform root, Transform box, Transform yard)
        {
            var silex = new GameObject("Silex") { layer = ProjectSetup.InteractableLayer };
            silex.transform.SetParent(root);
            silex.transform.SetPositionAndRotation(box.position, box.rotation);
            GameObject model = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(AnimalImport.Model("Horse")), silex.transform);
            model.transform.localPosition = Vector3.zero;
            Physics.SyncTransforms();
            Bounds b = BoundsOf(model);
            float scale = 2.25f / b.size.y;
            model.transform.localScale *= scale;
            // Head forwards: the head bone must lie along the horse's own +Z.
            Transform head = model.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            Vector3 toHead = Vector3.ProjectOnPlane(head.position - silex.transform.position, Vector3.up);
            model.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(toHead, silex.transform.forward, Vector3.up), 0f) * model.transform.rotation;
            Physics.SyncTransforms();
            b = BoundsOf(model);
            model.transform.position += Vector3.up * (silex.transform.position.y - b.min.y);
            Animator animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.runtimeAnimatorController = Paths.Require<RuntimeAnimatorController>(AnimalImport.Controller("Horse"));
            animator.applyRootMotion = false;
            foreach (Transform t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = ProjectSetup.InteractableLayer;

            var body = silex.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.55f;
            body.center = new Vector3(0f, 0.95f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 35f;
            // Rider and saddle hang from the horse itself, not from a scaled and animated bone.
            Transform saddle = WorldBuilder.Group(silex.transform, "Saddle");
            saddle.position = silex.transform.position + Vector3.up * 1.05f;
            saddle.rotation = silex.transform.rotation;
            GameObject tack = TripoProps.Place("Saddle", silex.transform, silex.transform.position + Vector3.up * 1.32f, silex.transform.rotation * Quaternion.Euler(0f, 90f, 0f), "SaddleOnBack");
            foreach (Collider c in tack.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Transform focus = WorldBuilder.Group(silex.transform, "Focus");
            focus.position = silex.transform.position + Vector3.up * 1.3f;
            var voice = silex.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.maxDistance = 15f;
            voice.outputAudioMixerGroup = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath).Effects;
            Wiring.Wire(silex.AddComponent<Horse>(), ("_id", "horse.silex"), ("_box", "box.silex"), ("_boxPoint", box), ("_animator", animator),
                ("_body", body), ("_saddle", saddle), ("_focus", focus), ("_yard", yard), ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer)),
                ("_people", (1 << ProjectSetup.PlayerLayer) | (1 << ProjectSetup.InteractableLayer)), ("_voice", voice));
        }

        private static Bounds BoundsOf(GameObject go)
        {
            Renderer[] parts = go.GetComponentsInChildren<Renderer>();
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>
        /// Prototype of house dressing on one façade (phase 1.6G): the inn gets its hanging sign and a lantern by the
        /// door, from Tripo models, without touching the house's volume, openings, floor or collisions.
        /// </summary>
        private static void Facade()
        {
            Transform inn = GameObject.Find("World/Village/Inn").transform;
            Transform root = WorldBuilder.Group(inn, "Facade");
            const float wall = 5.31f;
            GameObject sign = TripoProps.Place("InnSign", root, inn.TransformPoint(new Vector3(2.7f, 2.55f, wall)), inn.rotation, "InnSign");
            AlignDepth(sign, inn.forward, inn.TransformPoint(new Vector3(2.7f, 2.55f, wall)));
            GameObject lantern = TripoProps.Place("WallLantern", root, inn.TransformPoint(new Vector3(-0.15f, 2.05f, wall)), inn.rotation, "Lantern");
            AlignDepth(lantern, inn.forward, inn.TransformPoint(new Vector3(-0.15f, 2.05f, wall)));
        }

        /// <summary>Turns a wall prop so that its depth runs out of the wall, and sets its back against the wall.</summary>
        private static void AlignDepth(GameObject prop, Vector3 outward, Vector3 wallPoint)
        {
            MeshFilter filter = prop.GetComponentInChildren<MeshFilter>();
            Vector3 size = filter.sharedMesh.bounds.size;
            Vector3 depth = Vector3.ProjectOnPlane(filter.transform.TransformDirection(size.z >= size.x ? Vector3.forward : Vector3.right), Vector3.up).normalized;
            prop.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(depth, outward, Vector3.up), 0f) * prop.transform.rotation;
            Physics.SyncTransforms();
            Bounds b = prop.GetComponentInChildren<MeshRenderer>().bounds;
            float back = Vector3.Dot(b.center - wallPoint, outward) - Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z))));
            prop.transform.position -= outward * back;
        }

        /// <summary>The stream's surface as a body of water the player can swim in (phase 1.6C).</summary>
        private static void Water()
        {
            GameObject stream = GameObject.Find("World/Stream") ?? Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).First(r => r.name == "Stream").gameObject;
            Wiring.Wire(stream.AddComponent<WaterBody>(), ("_level", ValleyLayout.WaterLevel), ("_terrain", Terrain.activeTerrain));
        }

        /// <summary>
        /// The two leaves of the south gate (phase 1.6B), from the Tripo iron-bound door, widened to the passage
        /// (2 × 2.62 m) and thinned to 18 cm; they open northwards, into the town, against the towers' inner faces.
        /// </summary>
        private static void Gate()
        {
            Transform gate = GameObject.Find("World/Village/PorteDesVeilleurs").transform;
            const float half = GateFit.Half, height = GateFit.Height, thickness = GateFit.Thickness, plane = GateFit.Plane;
            Transform Leaf(string name, float side)
            {
                Transform hinge = WorldBuilder.Group(gate, name + "Hinge");
                hinge.localPosition = new Vector3(side * half, 0f, plane);
                hinge.localRotation = Quaternion.identity;
                GameObject model = TripoProps.Place("GateLeaf", hinge, hinge.TransformPoint(new Vector3(-side * half / 2f, 0f, 0f)), gate.rotation, name);
                // The model's broad side runs along its Z: turn it across the passage, then fit width and thickness.
                Vector3 size = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
                bool wideOnZ = size.z > size.x;
                model.transform.localRotation = Quaternion.Euler(0f, wideOnZ ? 90f : 0f, 0f) * model.transform.localRotation;
                float wide = wideOnZ ? size.z : size.x, thin = wideOnZ ? size.x : size.z;
                Vector3 scale = model.transform.localScale;
                model.transform.localScale = new Vector3(scale.x * (wideOnZ ? thickness / thin : half / wide), scale.y * height / size.y, scale.z * (wideOnZ ? half / wide : thickness / thin));
                var solid = new GameObject("Leaf") { layer = ProjectSetup.PropsLayer };
                solid.transform.SetParent(hinge, false);
                var box = solid.AddComponent<BoxCollider>();
                box.center = new Vector3(-side * half / 2f, height / 2f, 0f);
                box.size = new Vector3(half - 0.04f, height, thickness);
                // The heel post the leaf shuts against: oak, from the hinge to the stone, just south of the leaf so
                // the open leaf (swinging north) never meets it.
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = name + "HeelPost";
                Object.DestroyImmediate(post.GetComponent<Collider>());
                post.transform.SetParent(gate, false);
                // Its outer edge sinks into the plinth and the pier trim above it (2.67 m), so no slit shows.
                float inner = half - 0.03f, outer = 2.7f;
                post.transform.localPosition = new Vector3(side * (inner + outer) / 2f, height / 2f, plane - thickness / 2f - 0.06f);
                post.transform.localScale = new Vector3(outer - inner, height + 0.1f, 0.12f);
                post.GetComponent<MeshRenderer>().sharedMaterial = Paths.Require<Material>(Paths.Materials + "/MI_WoodTrim_Plank.mat");
                return hinge;
            }
            Transform left = Leaf("GateLeft", -1f), right = Leaf("GateRight", 1f);
            // Saved open, as by day: what the routes and the validator see is the gate as it is played.
            left.localRotation = Quaternion.Euler(0f, -GateFit.OpenAngle, 0f);
            right.localRotation = Quaternion.Euler(0f, GateFit.OpenAngle, 0f);
            Transform focus = WorldBuilder.Group(gate, "GateFocus");
            focus.localPosition = new Vector3(0f, 1.6f, plane);
            var trigger = gate.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.6f, plane);
            trigger.size = new Vector3(half * 2f, 3f, 1.2f);
            var source = gate.gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.playOnAwake = false;
            source.maxDistance = 30f;
            source.outputAudioMixerGroup = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath).Effects;
            var townGate = gate.gameObject.AddComponent<Interaction.TownGate>();
            gate.gameObject.layer = ProjectSetup.InteractableLayer;
            Wiring.Wire(townGate, ("_id", "bethel.gate.south"), ("_angle", GateFit.OpenAngle), ("_leftHinge", left), ("_rightHinge", right),
                ("_leftLeaf", left.Find("Leaf").GetComponent<BoxCollider>()), ("_rightLeaf", right.Find("Leaf").GetComponent<BoxCollider>()),
                ("_bodies", (1 << ProjectSetup.PlayerLayer) | (1 << ProjectSetup.InteractableLayer)), ("_focus", focus), ("_source", source),
                ("_opening", AudioSetup.Clip("Door_Open")), ("_closing", AudioSetup.Clip("Door_Close")));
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
