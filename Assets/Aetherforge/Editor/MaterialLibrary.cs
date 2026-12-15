using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>One material per named surface, tuned to the Aetherforge palette.</summary>
    internal static class MaterialLibrary
    {
        private const string Village = Paths.Quaternius + "/Village/Textures/";
        private const string Props = Paths.Quaternius + "/Props/Textures/";
        private const string Nature = Paths.Quaternius + "/Nature/Textures/";
        private const string World = Paths.Environments + "/Textures/";
        private const string Hero = Paths.Hero + "/Textures/";

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Get(string name) => Cache[name];
        public static bool TryGet(string name, out Material material) => Cache.TryGetValue(name, out material);

        public static void Build()
        {
            Cache.Clear();
            Surface("MI_Brick", Village + "T_Brick_BaseColor", Village + "T_Brick_Normal", Village + "T_Brick_Roughness", occlusion: 0, moss: 0.35f);
            Surface("MI_RedBrick", Village + "T_RedBrick_BaseColor", Village + "T_Brick_Normal", Village + "T_Brick_Roughness", occlusion: 0, moss: 0.2f);
            Surface("MI_UnevenBrick", Village + "T_UnevenBrick_BaseColor", Village + "T_UnevenBrick_Normal", Village + "T_UnevenBrick_Roughness", occlusion: 0, tint: "#FFF4E2", moss: 0.35f);
            Surface("MI_Plaster", Village + "T_Plaster_BaseColor", Village + "T_Plaster_Normal", Village + "T_Plaster_ORM", tint: "#FFF1D8", variation: 0.16f);
            Surface("MI_RockTrim", Village + "T_RockTrim_BaseColor", Village + "T_RockTrim_Normal", Village + "T_RockTrim_ORM", moss: 0.35f);
            Surface("MI_RoundTiles", Village + "T_RoundTiles_BaseColor", Village + "T_RoundTiles_Normal", Village + "T_RoundTiles_Roughness", occlusion: 0, moss: 0.30f, variation: 0.2f);
            Surface("MI_WoodTrim", Village + "T_WoodTrim_BaseColor", Village + "T_WoodTrim_Normal", Village + "T_WoodTrim_ORM");
            Surface("MI_WoodTrim_Wear", Village + "T_WoodTrim_BaseColor", Village + "T_WoodTrim_Normal", Village + "T_WoodTrim_ORM", tint: "#E9DDCB");
            Surface("MI_MetalOrnaments", Village + "T_MetalOrnaments_BaseColor", null, Village + "T_MetalOrnaments_Roughness", occlusion: 0, metallic: 0.5f);
            Glass();

            Surface("MI_Trim_Cloth", Props + "T_Trim_Cloth_BaseColor", Props + "T_Trim_Cloth_Normal", Props + "T_Trim_Cloth_ORM", metallic: 1);
            Surface("MI_Trim_Furniture", Props + "T_Trim_Furniture_BaseColor", Props + "T_Trim_Furniture_Normal", Props + "T_Trim_Furniture_ORM", metallic: 1);
            foreach (string suffix in new[] { "", "_Vertex" })
            {
                float tint = suffix.Length == 0 ? 0 : 1;
                Surface("MI_Trim_Metal" + suffix, Props + "T_Trim_Metal_BaseColor", Props + "T_Trim_Metal_Normal", Props + "T_Trim_Metal_ORM", metallic: 1, vertexTint: tint);
                Surface("MI_Trim_Props" + suffix, Props + "T_Trim_Props_BaseColor", Props + "T_Trim_Props_Normal", Props + "T_Trim_Props_ORM", metallic: 1, vertexTint: tint);
            }
            Surface("MI_Page_Empty", null, null, null, tint: "#E8D9B8");

            foreach (string bark in new[] { "NormalTree", "TwistedTree", "DeadTree" })
                Surface("Bark_" + bark, Nature + "Bark_" + bark, Nature + "Bark_" + bark + "_Normal", null, moss: 0.25f, tint: "#E6D6C4");
            Surface("Rocks", Nature + "Rocks_Diffuse", null, null, moss: 0.65f, variation: 0.2f);
            Surface("PathRocks", Nature + "PathRocks_Diffuse", null, null, moss: 0.15f, variation: 0.2f);
            Surface("Mushrooms", Nature + "Mushrooms", null, null);

            Surface("MI_AncientStone", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null, tint: "#EDE6D6", moss: 0.6f, variation: 0.25f);
            Surface("MI_WoodTrim_Plank", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null, tint: "#B98A5E", variation: 0.25f);
            Surface("MI_WoodTrim_Log", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null, tint: "#7D5638", moss: 0.3f, variation: 0.25f);
            Surface("MI_DistantStone", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null, tint: "#8F9CB4");
            Surface("MI_AgedGold", null, null, null, tint: "#D9AD58", metallic: 0.55f, roughness: 0.42f);
            Emissive("MI_AetherRune", "#1C4C7A", "#59C8F5", 1.8f);

            Foliage("Leaves_NormalTree", Nature + "Leaves_NormalTree", "#536D3F", "#85A15A", 8.5f, 0.10f, 1.1f, 0.035f);
            Foliage("Leaves_Pine", Nature + "Leaf_Pine", "#355743", "#61836C", 8.5f, 0.07f, 0.9f, 0.018f);
            Foliage("Leaves_TwistedTree", Nature + "Leaves_TwistedTree", "#426B4E", "#7C9B65", 16f, 0.14f, 0.8f, 0.035f);
            Foliage("Material", Nature + "Leaves_NormalTree", "#3F6B2B", "#95B04A", 1.4f, 0.03f, 1.4f, 0.02f);
            Foliage("Leaves", Nature + "Leaves", "#B9CFA8", "#FFFFFF", 1.2f, 0.06f, 1.6f, 0.015f);
            Foliage("Flowers", Nature + "Flowers", "#F2ECE2", "#FFFFFF", 1.5f, 0.10f, 1.7f, 0.01f);
            Foliage("Grass", Nature + "Grass", "#738653", "#A8AB76", 1.3f, 0.22f, 1.8f, 0.02f);
            Foliage("MI_Vine", Village + "T_VineLeaf", "#4C7330", "#7E9C43", 2f, 0.01f, 1.2f, 0.012f);
            Banner();

            WorldShader("MI_Water", "Aetherforge/Water", m => { m.SetTexture("_NormalMap", Texture(World + "T_Water_Normal")); });
            WorldShader("MI_FountainWater", "Aetherforge/Water", m =>
            {
                m.SetTexture("_NormalMap", Texture(World + "T_Water_Normal"));
                m.SetFloat("_Foam", 0.05f);
                m.SetFloat("_Flow", 0.12f);
                m.SetFloat("_Depth", 0.35f);
            });
            WorldShader("MI_Sky", "Aetherforge/Sky", null);
            WorldShader("MI_AetherCrystal", "Aetherforge/Crystal", null);
            WorldShader("MI_Mountains", "Aetherforge/Mountains", m => m.SetTexture("_BaseMap", Texture(World + "T_Noise")));

            Surface("MI_Ranger", Hero + "T_Ranger_BaseColor", Hero + "T_Ranger_Normal", Hero + "T_Ranger_ORM", metallic: 1, variation: 0, rim: 0.5f);
            Surface("MI_Superhero_Male", Hero + "T_Superhero_Male_Dark", Hero + "T_Superhero_Male_Normal", Hero + "T_Superhero_Male_Roughness", occlusion: 0, variation: 0, rim: 0.5f);
            Surface("MI_Hair_1", Hero + "T_Hair_1_BaseColor", null, null, tint: "#6B4630", variation: 0, rim: 0.7f);
            Surface("MI_Eyes", Hero + "T_Eye_Brown", null, null, variation: 0, roughness: 0.25f);
            Surface("MI_HeroScarf", null, null, null, tint: "#B5562F", variation: 0, rim: 0.6f, roughness: 0.95f);
            Surface("MI_HeroLeather", null, null, null, tint: "#7A4F31", variation: 0, rim: 0.4f, roughness: 0.7f);
            Surface("MI_HeroGold", null, null, null, tint: "#D9AD58", metallic: 1, variation: 0, roughness: 0.4f);
            BuildCharacters();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Modular characters. The prefix keeps them apart from the materials of the first hero.</summary>
        private static void BuildCharacters()
        {
            const string player = Paths.Player + "/Textures/";
            foreach (string body in new[] { "Male", "Female" })
                Character("PC_MI_Skin_" + body, player + "T_Skin_" + body + "_BaseColor", player + "T_Skin_" + body + "_Normal", player + "T_Skin_" + body + "_Roughness", null, roughness: 0.97f, scatter: 0.27f, rim: 0.18f, occlusion: 0f)
                    .SetTexture("_MarkMap", Texture(player + "T_Marks_" + body));
            foreach (string hair in new[] { "1", "2" })
                Character("PC_MI_Hair_" + hair, player + "T_Hair_" + hair + "_BaseColor", player + "T_Hair_" + hair + "_Normal", null, null, roughness: 0.84f, sheen: 0.35f, scatter: 0.10f, rim: 0.25f);
            foreach (string cloth in new[] { "Ranger", "Peasant" })
                Character("PC_MI_" + cloth, player + "T_" + cloth + "_BaseColor", player + "T_" + cloth + "_Normal", player + "T_" + cloth + "_ORM", player + "T_" + cloth + "_Mask", metallic: 1f);
            Character("PC_MI_Eyes", player + "T_Eye_BaseColor", null, null, player + "T_Eye_Mask", roughness: 0.28f, rim: 0.08f);
            Character("PC_MI_Scarf", player + "T_Scarf_BaseColor", player + "T_Scarf_Normal", null, null, roughness: 0.98f, scatter: 0.18f, rim: 0.30f);
            Character("PC_MI_Leather", null, null, null, null, roughness: 0.65f, rim: 0.35f);
            Character("PC_MI_Gold", null, null, null, null, roughness: 0.38f, metallic: 1f).SetVector("_Tint", Hex("#D9AD58").linear);

            Surface("MI_LumelinFur", null, null, null, variation: 0.08f, vertexTint: 1, rim: 0.75f);
            Surface("MI_LumelinEye", Paths.Lumelin + "/Textures/T_Lumelin_Eye", null, null, variation: 0, roughness: 0.15f);
            Emissive("MI_LumelinGlow", "#E8F6FF", "#6FD2FF", 1.5f);
        }

        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new System.ArgumentException("Invalid colour " + hex);
            return color;
        }

        public static Texture2D Texture(string path) => Paths.Require<Texture2D>(path + ".png");

        private static Material Create(string name, string shader, System.Action<Material> configure)
        {
            Shader found = Shader.Find(shader);
            if (found == null) throw new System.InvalidOperationException("Shader not found: " + shader);
            Material material = Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () =>
            {
                var m = new Material(found) { enableInstancing = true };
                if (m.HasProperty("_NoiseMap")) m.SetTexture("_NoiseMap", Texture(World + "T_Noise"));
                configure?.Invoke(m);
                return m;
            });
            Cache[name] = material;
            return material;
        }

        private static Material Character(string name, string albedo, string normal, string orm, string mask, float metallic = 0f, float roughness = 0.9f,
            float scatter = 0f, float sheen = 0f, float rim = 0.5f, float occlusion = 1f) => Create(name, "Aetherforge/Character", m =>
        {
            if (albedo != null) m.SetTexture("_BaseMap", Texture(albedo));
            if (normal != null) m.SetTexture("_BumpMap", Texture(normal));
            if (orm != null) m.SetTexture("_OrmMap", Texture(orm));
            if (mask != null) m.SetTexture("_MaskMap", Texture(mask));
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Roughness", roughness);
            m.SetFloat("_Scatter", scatter);
            m.SetFloat("_Sheen", sheen);
            m.SetFloat("_Rim", rim);
            m.SetFloat("_Occlusion", occlusion);
        });

        private static void WorldShader(string name, string shader, System.Action<Material> configure) => Create(name, shader, configure);

        internal static void BethelMasonry()
        {
            Surface("MI_BethelLimestone", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null,
                tint: "#D8CBB7", moss: 0.14f, variation: 0.16f, vertexTint: 1f);
            Surface("MI_BethelDressedStone", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null,
                tint: "#EFE2C8", moss: 0.05f, variation: 0.09f, vertexTint: 1f);
        }

        private static void Surface(string name, string albedo, string normal, string orm, string tint = "#FFFFFF", float metallic = 0,
            float roughness = 0.95f, float occlusion = 1, float moss = 0, float variation = 0.12f, float vertexTint = 0, float rim = 0)
        {
            Create(name, "Aetherforge/Surface", m =>
            {
                if (albedo != null) m.SetTexture("_BaseMap", Texture(albedo));
                if (normal != null) m.SetTexture("_BumpMap", Texture(normal));
                if (orm != null) m.SetTexture("_OrmMap", Texture(orm));
                m.SetColor("_BaseColor", Hex(tint));
                m.SetColor("_MossColor", Hex("#5D7034"));
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Roughness", roughness);
                m.SetFloat("_Occlusion", occlusion);
                m.SetFloat("_Moss", moss);
                m.SetFloat("_Variation", variation);
                m.SetFloat("_VertexTint", vertexTint);
                m.SetFloat("_Rim", rim);
            }).SetFloat("_NearFade", name.StartsWith("Bark_") ? 3.2f : 0f);
        }

        private static void Foliage(string name, string texture, string low, string high, float height, float sway, float speed, float flutter)
        {
            Create(name, "Aetherforge/Foliage", m =>
            {
                m.SetTexture("_BaseMap", Texture(texture));
                m.SetColor("_BaseColor", Hex(low));
                m.SetColor("_TipColor", Hex(high));
                m.SetFloat("_TipHeight", height);
                m.SetFloat("_SwayHeight", height);
                m.SetFloat("_Sway", sway);
                m.SetFloat("_SwaySpeed", speed);
                m.SetFloat("_Flutter", flutter);
                m.SetFloat("_UpNormal", name == "Grass" ? 0.85f : 0.35f);
            }).SetFloat("_NearFade", name == "Grass" || name == "Flowers" || name == "Leaves" ? 1.8f : 3.6f);
        }

        private static void Banner()
        {
            Create("MI_Banner", "Aetherforge/Foliage", m =>
            {
                m.SetTexture("_BaseMap", Texture(Props + "T_Trim_Cloth_BaseColor"));
                m.SetColor("_BaseColor", Hex("#5F86C8"));
                m.SetColor("_TipColor", Hex("#4A6FB2"));
                m.SetFloat("_TipHeight", 2f);
                m.SetFloat("_SwayHeight", 2.2f);
                m.SetFloat("_HangsDown", 1);
                m.SetFloat("_Sway", 0.16f);
                m.SetFloat("_Flutter", 0.02f);
                m.SetFloat("_UpNormal", 0);
                m.SetFloat("_Translucency", 0.4f);
                m.SetFloat("_Cutoff", 0);
                m.SetFloat("_Variation", 0.05f);
            });
        }

        private static void Glass() => Emissive("MI_WindowGlass", "#33404F", "#F2A654", 0.75f);

        private static void Emissive(string name, string colour, string emission, float intensity)
        {
            Create(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", Hex(colour));
                m.SetFloat("_Smoothness", 0.75f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", Hex(emission).linear * intensity);
            });
        }
    }
}
