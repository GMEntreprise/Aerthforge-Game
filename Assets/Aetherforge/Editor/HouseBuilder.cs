using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal sealed class HouseSpec
    {
        public string Name;
        public Vector2 Position;
        public float Yaw;
        public int Width = 6;
        public int Depth = 8;
        public int Floors = 2;
        public bool BrickGround = true;
        public bool RoundOpenings;
        public string RoofTint = "#FFFFFF";
        public string PlasterTint = "#FFF1D8";
        public bool Dormer;
        public bool Vines;
        public int Seed;
    }

    /// <summary>Assembles houses from the 2 m modular kit. The façade (door side) faces local +Z.</summary>
    internal static class HouseBuilder
    {
        private const float Floor = 3f;
        public const float FloorLevel = 0.08f;
        private const string Kit = Paths.Quaternius + "/Village/Models/";

        public static Transform Build(HouseSpec spec, Transform parent)
        {
            var root = new GameObject(spec.Name).transform;
            root.SetParent(parent);
            root.SetPositionAndRotation(WorldBuilder.OnGround(spec.Position), Quaternion.Euler(0f, spec.Yaw, 0f));
            var random = new System.Random(spec.Seed);
            float halfW = spec.Width / 2f, halfD = spec.Depth / 2f;

            for (int floor = 0; floor < spec.Floors; floor++)
            {
                bool brick = floor == 0 && spec.BrickGround;
                for (int side = 0; side < 4; side++) Side(root, spec, random, floor, side, brick);
                for (int corner = 0; corner < 4; corner++)
                {
                    var position = new Vector3(corner >= 2 ? halfW : -halfW, floor * Floor, corner == 1 || corner == 2 ? halfD : -halfD);
                    Part(root, brick ? "Corner_Exterior_Brick" : "Corner_Exterior_Wood", position, corner * 90f);
                }
            }
            Roof(root, spec, halfD);

            Shell(root, spec);
            return root;
        }

        private static void Side(Transform root, HouseSpec spec, System.Random random, int floor, int side, bool brick)
        {
            bool gable = side % 2 == 0;
            int count = (gable ? spec.Width : spec.Depth) / 2;
            float distance = (gable ? spec.Depth : spec.Width) / 2f;
            Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
            string wall = brick ? "Wall_UnevenBrick_" : "Wall_Plaster_";
            string shape = spec.RoundOpenings ? "Round" : "Flat";
            int door = side == 0 && floor == 0 ? count / 2 : -1;
            for (int i = 0; i < count; i++)
            {
                Vector3 position = turn * new Vector3(-count + 1 + 2 * i, floor * Floor, distance);
                float yaw = side * 90f;
                if (i == door)
                {
                    Part(root, wall + "Door_" + shape, position, yaw);
                    Part(root, "DoorFrame_" + shape + (brick ? "_Brick" : "_WoodDark"), position, yaw);
                    Transform doorway = new GameObject("Doorway").transform;
                    doorway.SetParent(root, false);
                    doorway.localPosition = position;
                    continue;
                }
                double roll = random.NextDouble();
                bool window = side == 0 || (roll < 0.62 && (floor > 0 || i % 2 == 1));
                if (window)
                {
                    Part(root, wall + "Window_Wide_" + shape, position, yaw);
                    GameObject pane = Part(root, "Window_Wide_" + shape + "1", position, yaw);
                    // The ground floor is furnished and lit for real: its windows show that room (3.1D).
                    if (floor == 0) ClearGlass(pane);
                    if (count <= 3 || i % 2 == 0) Part(root, "WindowShutters_Wide_" + shape + "_Open", position, yaw);
                    if (side == 0 || roll < 0.25) FlowerBox(root, position + turn * new Vector3(0f, 0.82f, 0.32f), yaw, random);
                }
                else Part(root, brick ? "Wall_UnevenBrick_Straight" : floor == 0 ? "Wall_Plaster_Straight_Base" : "Wall_Plaster_Straight", position, yaw);
            }
        }

        private static void Shell(Transform root, HouseSpec spec)
        {
            float halfW = spec.Width / 2f, halfD = spec.Depth / 2f;
            const float depth = 0.4f, offset = 0.11f, opening = 0.56f, lintel = 2.14f;
            var shell = new GameObject("Shell").transform;
            shell.SetParent(root, false);
            void Wall(Vector3 centre, Vector3 size)
            {
                var box = shell.gameObject.AddComponent<BoxCollider>();
                box.center = centre;
                box.size = size;
            }
            Wall(new Vector3(0f, Floor / 2f, -halfD - offset), new Vector3(spec.Width + 0.4f, Floor, depth));
            float doorX = root.Find("Doorway").localPosition.x;
            foreach (int side in new[] { -1, 1 })
            {
                Wall(new Vector3(side * (halfW + offset), Floor / 2f, 0f), new Vector3(depth, Floor, spec.Depth + 0.4f));
                float edge = doorX + side * opening;
                Wall(new Vector3((side * halfW + edge) / 2f, Floor / 2f, halfD + offset), new Vector3(Mathf.Abs(side * halfW - edge), Floor, depth));
            }
            Wall(new Vector3(doorX, (Floor + lintel) / 2f, halfD + offset), new Vector3(opening * 2f, Floor - lintel, depth));
            Wall(new Vector3(0f, Floor + 0.06f, 0f), new Vector3(spec.Width, 0.12f, spec.Depth));

            for (int x = 0; x < spec.Width / 2; x++)
                for (int z = 0; z < spec.Depth / 2; z++)
                {
                    var tile = new Vector3(-halfW + 1f + 2f * x, 0f, -halfD + 1f + 2f * z);
                    Part(root, "Floor_WoodDark", tile + Vector3.up * FloorLevel, 90f);
                    Part(root, "Floor_WoodLight", tile + Vector3.up * (Floor - 0.02f), 0f);
                }
            Part(root, "Floor_WoodDark", new Vector3(doorX, FloorLevel - 0.005f, halfD + 0.02f), 0f, new Vector3(0.56f, 1f, 0.32f));
            for (int beam = 0; beam < spec.Depth / 2 - 1; beam++)
            {
                GameObject wood = Part(root, "HoleCover_Straight", new Vector3(0f, Floor - 0.12f, -halfD + 2f + 2f * beam), 0f);
                wood.transform.localScale = new Vector3(wood.transform.localScale.x * spec.Width / 2f, wood.transform.localScale.y, wood.transform.localScale.z);
            }

            var ground = new GameObject("Floor");
            ground.transform.SetParent(root, false);
            var boards = ground.AddComponent<BoxCollider>();
            boards.center = new Vector3(0f, FloorLevel - 0.14f, 0.15f);
            boards.size = new Vector3(spec.Width, 0.3f, spec.Depth + 0.35f);
            Wiring.Wire(ground.AddComponent<Audio.SurfaceMarker>(), ("_surface", (int)Audio.GroundSurface.Wood));
        }

        private static void Roof(Transform root, HouseSpec spec, float halfD)
        {
            float top = spec.Floors * Floor;
            GameObject roof = Part(root, "Roof_RoundTiles_" + spec.Width + "x" + spec.Depth, new Vector3(0f, top, 0f), 0f);
            roof.AddComponent<MeshCollider>();
            foreach (int side in new[] { 0, 1 })
                Part(root, "Roof_Front_Brick" + spec.Width, new Vector3(0f, top, side == 0 ? halfD : -halfD), side * 180f);
            Part(root, spec.Seed % 2 == 0 ? "Prop_Chimney" : "Prop_Chimney2", new Vector3(spec.Width * 0.22f, top + spec.Width * 0.33f, -halfD * 0.45f), 0f).name = "Chimney";
            if (spec.Dormer) Part(root, "Roof_Dormer_RoundTile", new Vector3(spec.Width * 0.27f, top + 0.9f, halfD * 0.35f), 0f);
            if (spec.Vines)
            {
                Part(root, "Prop_Vine1", new Vector3(-spec.Width / 2f + 0.9f, top - 0.6f, halfD + 0.12f), 0f);
                Part(root, "Prop_Vine5", new Vector3(spec.Width / 2f + 0.12f, top - 0.9f, halfD * 0.2f), 90f);
            }
            Part(root, "../../Props/Models/Lantern_Wall", new Vector3(1.15f, 1.35f, halfD + 0.12f), 0f).transform.localScale = Vector3.one * 0.62f;

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i].name == "MI_RoundTiles") materials[i] = Tinted(materials[i], spec.RoofTint);
                    else if (materials[i].name == "MI_Plaster") materials[i] = Tinted(materials[i], spec.PlasterTint);
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>A per-house variant that always follows its source material, only the tint differs.</summary>
        private static Material Tinted(Material source, string hex)
        {
            Material copy = Paths.LoadOrCreate(Paths.Materials + "/" + source.name + "_" + hex.Substring(1) + ".mat", () => new Material(source));
            copy.shader = source.shader;
            copy.CopyPropertiesFromMaterial(source);
            copy.SetColor("_BaseColor", source.GetColor("_BaseColor") * MaterialLibrary.Hex(hex));
            EditorUtility.SetDirty(copy);
            return copy;
        }

        private static void FlowerBox(Transform root, Vector3 position, float yaw, System.Random random)
        {
            Part(root, "../../Props/Models/FarmCrate_Empty", position, yaw).transform.localScale = new Vector3(1.35f, 0.8f, 0.75f);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 4; i++)
            {
                // Photographed wildflowers (phase 2.8) in place of the stylised ones.
                string flower = WorldBuilder.Vegetation + (random.Next(2) == 0 ? "Wildflower_1" : "Wildflower_2");
                GameObject go = WorldBuilder.Place(flower + ".fbx", root, root.TransformPoint(position + turn * new Vector3(-0.36f + i * 0.24f, 0.05f, 0f)),
                    root.rotation * Quaternion.Euler(0f, random.Next(360), 0f), 0.7f + 0.15f * (float)random.NextDouble());
            }
        }

        /// <summary>Swaps the pane's fake-room glass for clear glass, on this instance only.</summary>
        private static void ClearGlass(GameObject window)
        {
            Material clear = Paths.Require<Material>(Paths.Materials + "/MI_WindowGlassClear.mat");
            foreach (MeshRenderer renderer in window.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && materials[i].shader.name == "Aetherforge/Window") materials[i] = clear;
                renderer.sharedMaterials = materials;
            }
        }

        public static GameObject Part(Transform root, string model, Vector3 position, float yaw, Vector3? scale = null)
        {
            string path = model.StartsWith("../../") ? Paths.Quaternius + "/" + model.Substring(6) : Kit + model;
            GameObject part = WorldBuilder.Place(path + ".fbx", root, root.TransformPoint(position), root.rotation * Quaternion.Euler(0f, yaw, 0f), 1f);
            if (scale.HasValue) part.transform.localScale = Vector3.Scale(part.transform.localScale, scale.Value);
            return part;
        }
    }
}
