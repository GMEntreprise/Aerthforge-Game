using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.EditorTools
{
    /// <summary>Composes Brumeval. Everything is generated under one root that is replaced on each run.</summary>
    internal static class WorldBuilder
    {
        private const string Props = Paths.Quaternius + "/Props/Models/";
        private const string Village = Paths.Quaternius + "/Village/Models/";
        private const string Nature = Paths.Quaternius + "/Nature/Models/";
        private const string Kit = Paths.Environments + "/Models/";
        /// <summary>Trees, grass and ferns built from CC0 scans by Tools/Blender/build_vegetation.py (phase 2.8).</summary>
        internal const string Vegetation = Paths.Environments + "/Vegetation/";

        /// <summary>The scanned plant that replaces a stylised Quaternius one of the same role.</summary>
        internal static string RealisticPlant(string model)
        {
            int n = model.Length > 0 && char.IsDigit(model[model.Length - 1]) ? model[model.Length - 1] - '0' : 1;
            if (model.StartsWith("Pine")) return "Conifer_" + ((n - 1) % 4 + 1);
            if (model.StartsWith("CommonTree") || model.StartsWith("TwistedTree")) return "Broadleaf_" + ((n - 1) % 3 + 1);
            if (model.StartsWith("Fern")) return "Fern_" + ((n - 1) % 2 + 1);
            if (model.StartsWith("Bush_Common")) return model.EndsWith("Flowers") ? "Shrub_2" : "Shrub_1";
            if (model.StartsWith("Flower_3")) return "Wildflower_1";
            if (model.StartsWith("Flower_4")) return "Wildflower_2";
            if (model.StartsWith("Clover") || model.StartsWith("Plant_")) return "GrassClump_" + ((n - 1) % 3 + 1);
            return null;
        }

        private static readonly List<Vector3> Occupied = new List<Vector3>();
        private static Terrain _terrain;

        internal static readonly HouseSpec[] Houses =
        {
            new HouseSpec { Name = "Inn", Position = new Vector2(-16.5f, 3f), Yaw = 96f, Width = 8, Depth = 10, Floors = 2, RoofTint = "#F2E2D8", PlasterTint = "#FFF6E8", Dormer = true, Vines = true, Seed = 4 },
            new HouseSpec { Name = "ArtisanWorkshop", Position = new Vector2(16.5f, 1.5f), Yaw = 264f, Width = 6, Depth = 8, Floors = 1, RoofTint = "#C8B6AA", PlasterTint = "#F2E8DA", Seed = 7 },
            new HouseSpec { Name = "WeaverHouse", Position = new Vector2(-13.5f, 18f), Yaw = 140f, Width = 6, Depth = 8, Floors = 2, RoundOpenings = true, RoofTint = "#B8A296", PlasterTint = "#F7EBDA", Vines = true, Seed = 3 },
            new HouseSpec { Name = "MillerHouse", Position = new Vector2(17f, 17f), Yaw = 218f, Width = 6, Depth = 6, Floors = 2, RoofTint = "#FFF0E6", PlasterTint = "#FFFAF2", RoundOpenings = true, Dormer = true, Seed = 10 },
            new HouseSpec { Name = "GateHouse", Position = new Vector2(16f, -17f), Yaw = 300f, Width = 6, Depth = 8, Floors = 2, BrickGround = false, RoofTint = "#DCC8BC", PlasterTint = "#F5ECDF", Vines = true, Seed = 12 }
        };

        public static void Build()
        {
            MaterialLibrary.Build();
            Paths.EnsureFolder(Paths.Root + "/Scenes/World");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Occupied.Clear();
            foreach (HouseSpec house in Houses) Occupy(house.Position, Mathf.Max(house.Width, house.Depth) * 0.62f);
            Occupy(Vector2.zero, 3.2f);
            Occupy(ValleyLayout.Arch + Vector2.left * 2.1f, 1.2f);
            Occupy(ValleyLayout.Arch + Vector2.right * 2.1f, 1.2f);
            Occupy(ValleyLayout.Shard, 0.9f);
            Occupy(ValleyLayout.Bridge + Vector2.up * 4.6f, 1.6f);
            Occupy(ValleyLayout.Bridge + Vector2.down * 4.6f, 1.6f);
            foreach (Vector2 point in ValleyLayout.GuardianRound) Occupy(point, 1.4f);
            Occupy(ValleyLayout.LumelinHome, 2.2f);
            // The town wall (phase 2.8.3): no tree, bush or grass grows in its stones.
            foreach ((Vector2 point, float radius) in CityWalls.Footprint()) Occupy(point, radius);

            Transform world = new GameObject("World").transform;
            _terrain = TerrainBuilder.Build(world);
            TerrainBuilder.BuildStream(world);
            Transform village = Group(world, "Village");
            BuildVillage(village);
            BethelGateBuilder.Build(village, _terrain);
            CityWalls.Build(village, _terrain);
            BuildRuins(Group(world, "Ruins"));
            BuildVegetation(Group(world, "Vegetation"));
            BuildHorizon(Group(world, "Horizon"));
            BuildBoundary(Group(world, "Boundary"));
            BuildLighting(Group(world, "Lighting"));
            AddSeats(world);
            InteractionBuilder.Build(world, _terrain);
            MarkStatic(world);
        }

        // Upgrade existing valleys without regenerating the terrain or touching authored scenery.
        public static void OpenVillageHouses()
        {
            var scene = EditorSceneManager.OpenScene(Paths.Scene);
            var village = GameObject.Find("World/Village").transform;
            var life = GameObject.Find("Life").transform;
            var bank = Paths.Require<Audio.SoundBank>(AudioSetup.BankPath);
            _terrain = Terrain.activeTerrain;
            foreach (HouseSpec house in Houses)
            {
                Transform existing = village.Find(house.Name);
                if (existing.Find("Doorway") != null) continue;
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
                Transform built = HouseBuilder.Build(house, village);
                Interior(built);
                MarkStatic(built);
                InhabitantsBuilder.BuildDoor(life, bank, house, built.Find("Doorway"));
            }
            InhabitantsBuilder.Mirror();
            EditorSceneManager.SaveScene(scene);
        }

        public static void InstallSeating()
        {
            var scene = EditorSceneManager.OpenScene(Paths.Scene);
            ModelImport.ConfigureModels();
            ContentSetup.AddSeatingAnimations();
            AddSeats(GameObject.Find("World").transform);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddSeats(Transform world)
        {
            foreach (BoxCollider box in world.GetComponentsInChildren<BoxCollider>())
            {
                Transform furniture = box.transform;
                bool bench = furniture.name == "Bench";
                if (!bench && furniture.name != "Chair_1" && furniture.name != "Stool") continue;
                Quaternion facing = furniture.rotation * Quaternion.Inverse(Paths.Require<GameObject>(Props + furniture.name + ".fbx").transform.rotation);
                Vector3 centre = box.bounds.center;
                centre.y = bench || furniture.name == "Stool" ? box.bounds.max.y : box.bounds.min.y + 0.48f;
                void PlaceSeat(string name, float offset)
                {
                    if (furniture.Find(name) != null) return;
                    Transform seat = Group(furniture, name);
                    seat.SetPositionAndRotation(centre + facing * Vector3.right * offset, facing);
                    seat.localScale = Vector3.one / furniture.lossyScale.x;
                    seat.gameObject.layer = ProjectSetup.InteractableLayer;
                    var zone = seat.gameObject.AddComponent<SphereCollider>();
                    zone.isTrigger = true;
                    zone.radius = 0.32f;
                    string side = name == "SeatLeft" ? ".left" : name == "SeatRight" ? ".right" : string.Empty;
                    // The feet stand clear of the furniture: its depth along the facing, plus the body's radius.
                    Vector3 extents = box.bounds.extents;
                    Vector3 front = facing * Vector3.forward;
                    float depth = Mathf.Abs(front.x) * extents.x + Mathf.Abs(front.z) * extents.z;
                    Wiring.Wire(seat.gameObject.AddComponent<Interaction.Seat>(), ("_id", "seat." + furniture.name.ToLowerInvariant() + "." + InteractionBuilder.Key(furniture.position) + side),
                        ("_approachDistance", Mathf.Max(0.77f, depth + 0.4f)),
                        ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer)));
                }
                if (bench)
                {
                    PlaceSeat("SeatLeft", -0.65f);
                    PlaceSeat("SeatRight", 0.65f);
                }
                else PlaceSeat("Seat", 0f);
            }
        }

        public static void Save()
        {
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Paths.Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Paths.Title, true), new EditorBuildSettingsScene(Paths.Scene, true) };
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------ queries

        public static bool IsFree(Vector2 p, float margin)
        {
            foreach (Vector3 o in Occupied)
                if ((p - new Vector2(o.x, o.y)).sqrMagnitude < (o.z + margin) * (o.z + margin)) return false;
            return true;
        }

        public static Vector3 OnGround(Vector2 p) => new Vector3(p.x, _terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + _terrain.transform.position.y, p.y);

        private static void Occupy(Vector2 p, float radius) => Occupied.Add(new Vector3(p.x, p.y, radius));

        // ------------------------------------------------------------ placement

        public static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent);
            return group;
        }

        public static GameObject Place(string path, Transform parent, Vector3 position, Quaternion rotation, float scale)
        {
            var prefab = Paths.Require<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, rotation * prefab.transform.rotation);
            go.transform.localScale *= scale;
            return go;
        }

        private static GameObject Prop(Transform parent, string path, float x, float z, float yaw, float scale = 1f, bool solid = true, float lift = 0f)
        {
            var p = new Vector2(x, z);
            GameObject go = Place(path + ".fbx", parent, OnGround(p) + Vector3.up * lift, Quaternion.Euler(0f, yaw, 0f), scale);
            if (solid) AddBox(go);
            return go;
        }

        /// <summary>
        /// Solid props collide with their own shape (phase 2.8.3). A bounding box made the player stand on top of a
        /// wagon's sides, 1.5 m up, instead of on its planks (PropContactTests); every part of the prop now counts.
        /// </summary>
        private static void AddBox(GameObject go)
        {
            // Tables, benches, chairs and stools keep a box: their top is the surface one sits or sets things on, and
            // seats, placement surfaces and movable furniture are built from that box.
            if (go.name.StartsWith("Table") || go.name.StartsWith("Bench") || go.name.StartsWith("Chair") || go.name.StartsWith("Stool"))
            {
                MeshFilter top = go.GetComponentInChildren<MeshFilter>();
                var box = top.gameObject.AddComponent<BoxCollider>();
                box.center = top.sharedMesh.bounds.center;
                box.size = top.sharedMesh.bounds.size;
                top.gameObject.layer = ProjectSetup.PropsLayer;
                return;
            }
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var shape = filter.gameObject.AddComponent<MeshCollider>();
                shape.sharedMesh = filter.sharedMesh;
                filter.gameObject.layer = ProjectSetup.PropsLayer;
            }
        }

        // ------------------------------------------------------------ village

        private static void BuildVillage(Transform root)
        {
            foreach (HouseSpec house in Houses)
            {
                Transform built = HouseBuilder.Build(house, root);
                Interior(built);
            }
            GameObject fountain = Prop(root, Kit + "Fountain", 0f, 0f, 12f, 1f, false, 0.02f);
            fountain.AddComponent<MeshCollider>();
            GameObject bridge = Place(Kit + "Bridge.fbx", root, new Vector3(ValleyLayout.Bridge.x, -0.02f, ValleyLayout.Bridge.y), Quaternion.identity, 1f);
            foreach (MeshRenderer part in bridge.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.name.EndsWith("_Collision")) continue;
                part.enabled = false;
                part.gameObject.AddComponent<MeshCollider>();
                part.gameObject.layer = ProjectSetup.PropsLayer;
                part.gameObject.AddComponent<Audio.SurfaceMarker>();
                Wiring.Wire(part.GetComponent<Audio.SurfaceMarker>(), ("_surface", (int)Audio.GroundSurface.Wood));
            }
            Workshop(Group(root, "WorkshopYard"));
            Market(Group(root, "Market"));
            Dressing(Group(root, "Dressing"));
            Fences(Group(root, "Fences"));
            ViewpointSteps(Group(root, "Viewpoint"));
        }

        /// <summary>Furniture of the artisan's workshop, in the space of the house. The door is at +Z.</summary>
        private static void Interior(Transform house)
        {
            Transform root = new GameObject("Interior").transform;
            root.SetParent(house, false);
            void Furnish(string model, float x, float z, float yaw, float y = 0f, float scale = 1f, bool solid = false)
            {
                GameObject go = Place(Props + model + ".fbx", root, house.TransformPoint(new Vector3(x, HouseBuilder.FloorLevel + y, z)), house.rotation * Quaternion.Euler(0f, yaw, 0f), scale);
                if (solid) AddBox(go);
            }
            switch (house.name)
            {
                case "Inn":
                    Furnish("Table_Large", -2.7f, -1.6f, 90f, solid: true);
                    Furnish("Mug", -2.7f, -1.6f, 20f, 0.81f);
                    Furnish("Chair_1", -1.8f, -1.6f, 90f, solid: true);
                    Furnish("Bed_Twin2", 2.4f, -3f, 0f, solid: true);
                    return;
                case "WeaverHouse":
                    Furnish("Bed_Twin1", -1.8f, -2.2f, 0f, solid: true);
                    Furnish("Cabinet", 1.7f, -3.4f, 0f, solid: true);
                    Furnish("Banner_1_Cloth", 1.4f, -3.7f, 0f, 2.4f);
                    return;
                case "MillerHouse":
                    Furnish("Barrel", -2f, -2.2f, 0f, solid: true);
                    Furnish("Crate_Wooden", -1f, -2.2f, 6f, solid: true);
                    Furnish("Bed_Twin1", 1.8f, -1.4f, 0f, solid: true);
                    return;
                case "GateHouse":
                    Furnish("Bookcase_2", -1.6f, -3.6f, 0f, solid: true);
                    Furnish("WeaponStand", 1.7f, -3.4f, 0f, solid: true);
                    Furnish("Stool", -1.8f, -1.4f, 10f, solid: true);
                    return;
            }
            Furnish("Bookcase_2", -1.9f, -3.62f, 0f, 0f, 1f, true);
            Furnish("Cabinet", 0.1f, -3.66f, 0f, 0f, 1f, true);
            Furnish("BookGroup_Medium_1", -0.2f, -3.66f, 0f, 1f);
            Furnish("CandleStick_Triple", 0.42f, -3.66f, 0f, 1f);
            Furnish("WeaponStand", 2.2f, -3.4f, 0f, 0f, 0.9f, true);
            Furnish("Table_Large", 2.28f, -0.5f, 90f, 0f, 1f, true);
            Furnish("Book_Stack_1", 2.35f, -1.35f, 30f, 0.81f);
            Furnish("Scroll_1", 2.2f, -0.6f, 70f, 0.81f);
            Furnish("Candle_1", 2.5f, 0.05f, 0f, 0.81f);
            Furnish("Mug", 2.1f, 0.45f, 140f, 0.81f);
            Furnish("Stool", 1.25f, -0.35f, 10f, 0f, 1f, true);
            Furnish("Shelf_Simple", -2.89f, 0.2f, 90f, 1.75f);
            Furnish("Pot_1", -2.68f, 0.05f, 0f, 1.86f, 0.6f);
            Furnish("Barrel", -2.4f, 2.9f, 0f, 0f, 1f, true);
            Furnish("Crate_Wooden", 2.3f, 2.9f, 12f, 0f, 1f, true);
            Furnish("Rope_2", 2.3f, 2.9f, 0f, 0.8f);
            Furnish("Chandelier", 0f, -0.4f, 20f, 2.86f, 0.55f);
            foreach ((float x, float y, float z, float power) in new[] { (0f, 2.1f, -0.4f, 3.2f), (0.4f, 1.6f, -3.2f, 1.2f) })
            {
                Light lamp = CharacterBuilder.Lamp(root, "InteriorLight", LightType.Point, new Vector3(x, y, z), Vector3.zero, "#FFB873", power, 6.5f);
                Wiring.Wire(lamp.gameObject.AddComponent<Presentation.PulsingLight>(), ("_light", lamp));
            }
        }

        private static void Workshop(Transform root)
        {
            // Open forge shelter on the village side of the workshop.
            var centre = new Vector2(15.2f, -6.2f);
            const float yaw = 354f;
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(x * 1.3f, 0f, z * 1.8f);
                    AddBox(Place(Village + "Corner_Exterior_Wood.fbx", root, OnGround(centre) + offset, Quaternion.Euler(0f, yaw, 0f), 0.85f));
                }
            Place(Village + "Roof_2x4_RoundTile.fbx", root, OnGround(centre) + Vector3.up * 2.5f, Quaternion.Euler(0f, yaw, 0f), 1f).AddComponent<MeshCollider>();
            Occupy(centre, 2.6f);
            Prop(root, Props + "Anvil_Log", 14.7f, -5.4f, 80f);
            Prop(root, Props + "Workbench", 15.9f, -7.2f, 262f);
            Prop(root, Props + "Whetstone", 12.3f, -7.4f, 40f);
            Prop(root, Props + "WeaponStand", 12.4f, -3.6f, 250f);
            Prop(root, Props + "Barrel", 17.6f, -4.4f, 0f);
            Prop(root, Props + "Bucket_Metal", 13.6f, -6.6f, 0f, 1f, false);
            Prop(root, Props + "Crate_Metal", 13.2f, -8.6f, 22f);
        }

        private static void Market(Transform root)
        {
            Prop(root, Props + "Stall_Empty", -6.6f, -7.6f, 40f, 1.1f);
            Prop(root, Props + "Stall_Cart_Empty", 7.4f, 8.6f, 205f);
            Vector3 counter = OnGround(new Vector2(-6.6f, -7.6f));
            Prop(root, Props + "FarmCrate_Apple", -5.6f, -5.8f, 35f);
            Prop(root, Props + "FarmCrate_Carrot", -6.5f, -5.3f, 52f);
            Prop(root, Props + "Barrel_Apples", -8.4f, -6.6f, 0f);
            Prop(root, Props + "Crate_Wooden", -8.3f, -9f, 15f);
            Prop(root, Props + "Bag", -5f, -9.2f, 120f, 0.8f);
            Prop(root, Props + "Vase_2", 5.7f, 7.6f, 0f);
            Prop(root, Props + "Vase_4", 6.2f, 6.9f, 0f, 1f, false);
            Occupy(new Vector2(counter.x, counter.z), 2.2f);
            Occupy(new Vector2(7.4f, 8.6f), 2.2f);
        }

        private static void Dressing(Transform root)
        {
            Prop(root, Props + "Bench", -4.6f, 2.8f, 120f);
            Prop(root, Props + "Bench", 4.8f, -2f, 292f);
            Prop(root, Village + "Prop_Wagon", -9.8f, 10.8f, 64f);
            Prop(root, Village + "Prop_Crate", -10.6f, -3.4f, 20f, 0.8f);
            Prop(root, Props + "Barrel_Holder", -11.2f, 8.6f, 96f);
            Prop(root, Props + "Barrel", -10.9f, -2.2f, 0f);
            Prop(root, Props + "Bucket_Wooden_1", 2.9f, 1.8f, 0f, 1f, false);
            Prop(root, Props + "Crate_Wooden", 12.8f, 12.6f, 30f);
            Prop(root, Props + "Rope_2", 12.1f, 13.5f, 0f, 1f, false);
            Prop(root, Props + "Dummy", 10.6f, -18.5f, 320f);
            Prop(root, Props + "Chair_1", -9.2f, 5.2f, 70f);
            Prop(root, Props + "Table_Large", -9.4f, 3.6f, 6f, 0.8f);
            Prop(root, Props + "Mug", -9.4f, 3.6f, 0f, 1f, false, 0.65f);
            // Banner poles frame the view of the fountain from the entrance path.
            foreach ((float x, float z, float yaw) in new[] { (-4.4f, -12.2f, 180f), (4.6f, -12.4f, 0f), (-1.6f, 15f, 180f), (6.9f, 14.6f, 0f) })
            {
                GameObject pole = Prop(root, Village + "Corner_Exterior_Wood", x, z, yaw, 1f, false);
                pole.transform.localScale = Vector3.Scale(pole.transform.localScale, new Vector3(0.8f, 0.8f, 1.35f));
                AddBox(pole);
                Place(Props + (z < 0 ? "Banner_1" : "Banner_2") + ".fbx", root, OnGround(new Vector2(x, z)) + Vector3.up * 3.35f, Quaternion.Euler(0f, yaw + 180f, 0f), 1f);
                Occupy(new Vector2(x, z), 0.3f);
            }
        }

        private static void Fences(Transform root)
        {
            // Pairs follow the entrance path and leave its centre open.
            foreach ((float x, float z, float yaw) in new[]
            {
                (-5.3f, -44f, 84f), (-4.6f, -42f, 68f), (-3.6f, -40.2f, 56f), (6.4f, -31f, 88f), (6.4f, -29f, 92f), (6.1f, -27f, 100f),
                (-2.1f, -25f, 92f), (-2.4f, -23f, 104f), (-38.2f, -23.6f, 12f), (-40.2f, -23.9f, 2f), (-42.2f, -23.4f, 338f), (-43.5f, -21.8f, 292f)
            })
            {
                var direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                float a = OnGround(new Vector2(x, z) - new Vector2(direction.x, direction.z)).y, b = OnGround(new Vector2(x, z) + new Vector2(direction.x, direction.z)).y;
                Quaternion tilt = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, Mathf.Atan2(b - a, 2f) * Mathf.Rad2Deg);
                Vector3 position = OnGround(new Vector2(x, z));
                position.y = (a + b) / 2f;
                AddBox(Place(Village + "Prop_WoodenFence_Single.fbx", root, position, tilt, 1f));
                Occupy(new Vector2(x, z), 0.5f);
            }
        }

        private static void ViewpointSteps(Transform root)
        {
            // Stone steps climb the last stretch of the knoll; each rises less than the step offset.
            Vector2 from = new Vector2(-29.1f, -11.2f), to = new Vector2(-36.6f, -17.1f);
            Vector2 direction = (to - from).normalized;
            float yaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            float startHeight = OnGround(from).y, endHeight = OnGround(to).y;
            int count = Mathf.CeilToInt((endHeight - startHeight) / 0.165f);
            Material stone = MaterialLibrary.Get("MI_AncientStone");
            Mesh step = StepMesh();
            float top = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector2 p = Vector2.Lerp(from, to, t);
                var go = new GameObject("Step_Stone", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                go.transform.SetParent(root);
                // The first slab is flush with the slope; the following ones catch up without exceeding a comfortable rise.
                float wanted = Mathf.Max(Mathf.Lerp(startHeight, endHeight, (i + 1f) / count), OnGround(p).y + 0.03f);
                top = i == 0 ? OnGround(p - direction * 0.26f).y + 0.02f : Mathf.Min(top + 0.24f, wanted);
                go.transform.SetPositionAndRotation(new Vector3(p.x, top, p.y), Quaternion.Euler(0f, yaw + (i % 3 - 1) * 1.5f, 0f));
                go.GetComponent<MeshFilter>().sharedMesh = step;
                go.GetComponent<MeshRenderer>().sharedMaterial = stone;
                var box = go.GetComponent<BoxCollider>();
                box.center = step.bounds.center;
                box.size = step.bounds.size;
                Occupy(p, 1.2f);
            }
            Prop(root, Props + "Bench", -41.5f, -19f, 118f);
            Occupy(ValleyLayout.Viewpoint, 2f);
        }

        /// <summary>Bevelled slab, 2.2 m wide, pivot on its walking surface.</summary>
        private static Mesh StepMesh() => Paths.LoadOrCreate(Paths.Generated + "/StoneStep.asset", () =>
        {
            const float w = 1.1f, d = 0.26f, h = 0.75f, b = 0.04f;
            Vector3[] top = { new Vector3(-w + b, 0, -d + b), new Vector3(-w + b, 0, d - b), new Vector3(w - b, 0, d - b), new Vector3(w - b, 0, -d + b) };
            Vector3[] rim = { new Vector3(-w, -b, -d), new Vector3(-w, -b, d), new Vector3(w, -b, d), new Vector3(w, -b, -d) };
            var vertices = new List<Vector3>(top);
            var triangles = new List<int> { 0, 1, 2, 0, 2, 3 };
            void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
            {
                int i = vertices.Count;
                vertices.AddRange(new[] { p, q, r, s });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(top[j], top[i], rim[i], rim[j]);
                Quad(rim[j], rim[i], rim[i] + Vector3.down * h, rim[j] + Vector3.down * h);
            }
            var mesh = new Mesh { name = "StoneStep" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, vertices.Select(v => new Vector2(v.x + v.y, v.z + v.y) * 0.5f).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        });

        // ------------------------------------------------------------ ruins and horizon

        private static void BuildRuins(Transform root)
        {
            GameObject arch = Prop(root, Kit + "AncientArch", ValleyLayout.Arch.x, ValleyLayout.Arch.y, 12f, 1f, false);
            arch.name = "AncientArch_Stone";
            arch.AddComponent<MeshCollider>();
            foreach ((string model, float x, float z, float yaw, float scale) in new[]
            {
                ("Rock_Medium_1", 12.4f, 50.6f, 20f, 0.9f), ("Rock_Medium_3", 10.8f, 53.2f, 140f, 0.8f), ("Rock_Medium_2", -1.5f, 48.5f, 260f, 0.8f),
                ("Rock_Medium_2", 12.6f, 46.4f, 60f, 0.5f), ("Rock_Medium_1", -45f, -17f, 200f, 0.8f)
            })
            {
                Prop(root, Nature + model, x, z, yaw, scale, false, -0.1f).AddComponent<MeshCollider>().convex = true;
                Occupy(new Vector2(x, z), 1.3f * scale);
            }
        }

        private static void BuildHorizon(Transform root)
        {
            Place(Kit + "Mountains.fbx", root, new Vector3(0f, 2f, 0f), Quaternion.Euler(0f, 35f, 0f), 1f);
            Place(Kit + "DistantSpire.fbx", root, new Vector3(38f, 27f, 262f), Quaternion.Euler(0f, 160f, 0f), 1f);
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildBoundary(Transform root)
        {
            // Hills already discourage leaving; these planes guarantee it.
            const int sides = 24;
            for (int i = 0; i < sides; i++)
            {
                var wall = new GameObject("Limit", typeof(BoxCollider));
                wall.transform.SetParent(root);
                wall.transform.rotation = Quaternion.Euler(0f, 360f * i / sides, 0f);
                wall.transform.position = wall.transform.rotation * Vector3.forward * (ValleyLayout.PlayRadius + 3f);
                wall.GetComponent<BoxCollider>().size = new Vector3(19f, 90f, 1f);
                wall.layer = 2;
            }
        }

        // ------------------------------------------------------------ vegetation

        private static void BuildVegetation(Transform root)
        {
            var random = new System.Random(2026);
            float R(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            string Pick(params string[] options) => options[random.Next(options.Length)];

            // Hero trees chosen by hand for composition.
            Transform trees = Group(root, "Trees");
            foreach ((string model, float x, float z, float scale) in new[]
            {
                ("CommonTree_3", -9.5f, -33f, 1f), ("CommonTree_1", 11.5f, -38f, 1.1f), ("CommonTree_4", -9f, -16.5f, 0.95f), ("CommonTree_5", 9.5f, -22f, 0.8f),
                ("TwistedTree_1", -9f, 51f, 0.62f), ("TwistedTree_3", 19f, 49f, 0.6f), ("CommonTree_2", -22f, 12f, 1f), ("CommonTree_4", 25f, 9f, 1.05f), ("CommonTree_1", -4.2f, 20.5f, 0.75f)
            }) Tree(trees, model, new Vector2(x, z), scale, R(0f, 360f));

            for (int attempt = 0, placed = 0; attempt < 12000 && placed < 480; attempt++)
            {
                float angle = R(0f, Mathf.PI * 2f), radius = Mathf.Sqrt(R(24f * 24f, 122f * 122f));
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                bool forest = p.y > 36f, rim = radius > 58f;
                float wanted = forest ? 0.85f : rim ? 0.95f : 0.12f;
                if (R(0f, 1f) > wanted * Mathf.Lerp(0.5f, 1.3f, ValleyLayout.Noise(p, 0.05f, 71f))) continue;
                if (ValleyLayout.PathDistance(p) < (forest ? 3.2f : 5f) || ValleyLayout.StreamDistance(p) < 5f) continue;
                // Keep the arrival view and the axis towards the spire open.
                if (p.y < 30f && p.y > -62f && Mathf.Abs(p.x) < 10f + (p.y + 60f) * 0.10f) continue;
                if (p.y >= 30f && Mathf.Abs(p.x - 6f) < 4.5f) continue;
                if (Vector2.Distance(p, ValleyLayout.Viewpoint) < 9f || (p.x < -10f && p.x > -44f && Mathf.Abs(p.y - p.x * 0.5f) < 7f)) continue;
                float spacing = forest ? 2.3f : 2.9f;
                if (!IsFree(p, spacing)) continue;
                string model = forest || (rim && R(0f, 1f) < 0.6f) ? Pick("Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5", "CommonTree_3") : Pick("CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_4");
                Tree(trees, model, p, R(0.75f, 1.35f), R(0f, 360f), radius < 95f);
                placed++;
            }

            Transform plants = Group(root, "Plants");
            Scatter(plants, random, 130, 6f, 64f, 0.9f, 0.5f, 0.95f, p => p.magnitude > 12f, "Bush_Common", "Bush_Common_Flowers");
            Scatter(plants, random, 130, 30f, 66f, 0.35f, 0.14f, 0.24f, p => p.y > 34f || ValleyLayout.StreamDistance(p) < 9f, "Fern_1", "Fern_2");
            Scatter(plants, random, 420, 10f, 60f, 0.12f, 0.22f, 0.36f, p => ValleyLayout.Noise(p, 0.12f, 91f) > 0.52f && p.y < 40f, "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single");
            Scatter(plants, random, 130, 10f, 62f, 0.1f, 0.20f, 0.34f, p => true, "Clover_1", "Clover_2", "Plant_1");
            Scatter(plants, random, 45, 36f, 62f, 0.1f, 0.5f, 0.9f, p => p.y > 34f, "Mushroom_Common");

            Transform stones = Group(root, "Stones");
            Scatter(stones, random, 40, 18f, 64f, 1.1f, 0.2f, 0.5f, p => p.y > -38f || Mathf.Abs(p.x) > 11f, "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3");
            Scatter(stones, random, 240, 8f, 60f, 0f, 0.7f, 1.6f, p => ValleyLayout.PathDistance(p) < 3.4f && ValleyLayout.PathDistance(p) > 1.1f, "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Round_4", "Pebble_Square_2", "Pebble_Square_3");
            Shoreline(stones, random);
        }

        private static void Tree(Transform parent, string model, Vector2 p, float scale, float yaw, bool shadow = true)
        {
            string plant = RealisticPlant(model);
            if (plant != null) scale *= plant.StartsWith("Conifer") ? 0.85f : 0.9f;
            GameObject go = Place((plant != null ? Vegetation + plant : Nature + model) + ".fbx", parent, OnGround(p) + Vector3.down * 0.05f, Quaternion.Euler(0f, yaw, 0f), scale);
            // Scanned trees carry two levels of detail: full crown close by, a lighter one beyond, culled when tiny.
            if (go.GetComponent<LODGroup>() is LODGroup levels && levels.GetLODs().Length == 2)
            {
                LOD[] lods = levels.GetLODs();
                lods[0].screenRelativeTransitionHeight = 0.14f;
                lods[1].screenRelativeTransitionHeight = 0.012f;
                levels.SetLODs(lods);
                levels.fadeMode = LODFadeMode.None;
            }
            // Trees beyond the rim only ever shade ground that nobody can see closely.
            if (!shadow) foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var trunk = new GameObject("Trunk", typeof(CapsuleCollider));
            trunk.transform.SetParent(go.transform.parent);
            trunk.transform.position = go.transform.position;
            var capsule = trunk.GetComponent<CapsuleCollider>();
            capsule.radius = (model.StartsWith("Twisted") ? 0.65f : 0.28f) * scale;
            capsule.height = 5f * scale;
            capsule.center = Vector3.up * 2.4f * scale;
            trunk.layer = ProjectSetup.FoliageLayer;
            Occupy(p, 0.7f * scale);
        }

        private static void Scatter(Transform parent, System.Random random, int count, float min, float max, float occupy, float scaleMin, float scaleMax, System.Func<Vector2, bool> rule, params string[] models)
        {
            for (int attempt = 0, placed = 0; attempt < count * 30 && placed < count; attempt++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f, radius = Mathf.Sqrt(Mathf.Lerp(min * min, max * max, (float)random.NextDouble()));
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (!rule(p) || !IsFree(p, 0.3f + occupy * 0.5f) || ValleyLayout.StreamDistance(p) < ValleyLayout.StreamHalfWidth + 1.2f) continue;
                if (ValleyLayout.PathDistance(p) < 1.0f + occupy * 1.3f || p.magnitude < ValleyLayout.SquareRadius + 1f) continue;
                string model = models[random.Next(models.Length)];
                float scale = Mathf.Lerp(scaleMin, scaleMax, (float)random.NextDouble());
                Vector3 normal = _terrain.terrainData.GetInterpolatedNormal(p.x / 500f + 0.5f, p.y / 500f + 0.5f);
                Quaternion rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), 0.7f) * Quaternion.Euler(0f, random.Next(360), 0f);
                string plant = RealisticPlant(model);
                if (plant != null) scale = Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(scaleMin, scaleMax, scale));
                GameObject go = Place((plant != null ? Vegetation + plant : Nature + model) + ".fbx", parent, OnGround(p), rotation, scale);
                if (model.StartsWith("Rock_")) go.AddComponent<MeshCollider>().convex = true;
                else if (!model.StartsWith("Bush")) foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                CullWhenTiny(go);
                if (occupy > 0f) Occupy(p, occupy * scale);
                placed++;
            }
        }

        private static void CullWhenTiny(GameObject go)
        {
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.012f, go.GetComponentsInChildren<Renderer>()) });
            group.RecalculateBounds();
        }

        private static void Shoreline(Transform parent, System.Random random)
        {
            for (float x = -64f; x < 64f; x += 0.75f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    if (random.NextDouble() < 0.35) continue;
                    float px = x + (float)random.NextDouble();
                    if (Mathf.Abs(px - ValleyLayout.Bridge.x) < 2.2f) continue;
                    var p = new Vector2(px, ValleyLayout.StreamZ(px) + side * (ValleyLayout.StreamHalfWidth + 0.1f + (float)random.NextDouble() * 0.9f));
                    bool big = random.NextDouble() < 0.10;
                    GameObject go = Place(Nature + (big ? "Rock_Medium_2" : "Pebble_Round_" + random.Next(1, 6)) + ".fbx", parent, OnGround(p) + Vector3.down * 0.03f, Quaternion.Euler(0f, random.Next(360), 0f), big ? 0.35f : 1f + (float)random.NextDouble() * 1.6f);
                    CullWhenTiny(go);
                    if (big) go.AddComponent<MeshCollider>().convex = true;
                    else foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // ------------------------------------------------------------ light

        private static void BuildLighting(Transform root)
        {
            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(root);
            sun.transform.rotation = Quaternion.Euler(33f, 52f, 0f);
            sun.type = LightType.Directional;
            sun.color = MaterialLibrary.Hex("#FFDDAE");
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.86f;

            RenderSettings.sun = sun;
            RenderSettings.skybox = MaterialLibrary.Get("MI_Sky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = MaterialLibrary.Hex("#8FB0D8").linear * 1.15f;
            RenderSettings.ambientEquatorColor = MaterialLibrary.Hex("#A79F98").linear * 0.95f;
            RenderSettings.ambientGroundColor = MaterialLibrary.Hex("#6A6040").linear * 0.8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = MaterialLibrary.Hex("#B4CBDD");
            RenderSettings.fogDensity = 0.0032f;

            VolumeProfile profile = Paths.LoadOrCreate(Paths.Settings + "/Rendering/BrumevalVolume.asset", CreateProfile);
            AddOverrides(profile);
            var volume = new GameObject("PostProcessing", typeof(Volume)).GetComponent<Volume>();
            volume.transform.SetParent(root);
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var probe = new GameObject("VillageReflection", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
            probe.transform.SetParent(root);
            probe.transform.position = new Vector3(0f, 4f, 10f);
            probe.size = new Vector3(160f, 60f, 160f);
            probe.resolution = 128;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.cullingMask = ~((1 << ProjectSetup.PlayerLayer) | (1 << ProjectSetup.InteractableLayer));

            foreach ((float x, float z) in new[] { (-11.2f, 3.6f), (12.2f, 1.2f), (12f, 11.6f), (-9.6f, 14.4f) })
            {
                var lamp = new GameObject("WarmGlow", typeof(Light)).GetComponent<Light>();
                lamp.transform.SetParent(root);
                lamp.transform.position = OnGround(new Vector2(x, z)) + Vector3.up * 2.3f;
                lamp.type = LightType.Point;
                lamp.color = MaterialLibrary.Hex("#FFB066");
                lamp.intensity = 2f;
                lamp.range = 6f;
            }
        }

        private static VolumeProfile CreateProfile() => ScriptableObject.CreateInstance<VolumeProfile>();

        private static void AddOverrides(VolumeProfile profile)
        {
            if (profile.components.Count > 0) return;
            T Add<T>() where T : VolumeComponent
            {
                T component = profile.Add<T>(true);
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
            var bloom = Add<Bloom>();
            bloom.threshold.value = 1.1f;
            bloom.intensity.value = 0.35f;
            bloom.scatter.value = 0.65f;
            var colour = Add<ColorAdjustments>();
            colour.postExposure.value = 0.05f;
            colour.contrast.value = 10f;
            colour.saturation.value = 6f;
            var split = Add<SplitToning>();
            split.shadows.value = MaterialLibrary.Hex("#4A5C86");
            split.highlights.value = MaterialLibrary.Hex("#A58A5C");
            split.balance.value = 5f;
            var vignette = Add<Vignette>();
            vignette.intensity.value = 0.16f;
            vignette.smoothness.value = 0.6f;
            EditorUtility.SetDirty(profile);
        }

        private static void MarkStatic(Transform world)
        {
            foreach (MeshRenderer renderer in world.GetComponentsInChildren<MeshRenderer>())
            {
                // Vegetation bends around its own origin in the shader, so it must not be batched into one mesh.
                bool bends = renderer.sharedMaterials.Any(m => m != null && m.shader.name == "Aetherforge/Foliage");
                // Furniture and objects the player can move are never merged into a static batch.
                if (renderer.GetComponentInParent<Interaction.WorldObject>() != null)
                {
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
                    continue;
                }
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, bends ? StaticEditorFlags.ReflectionProbeStatic : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
        }
    }
}
