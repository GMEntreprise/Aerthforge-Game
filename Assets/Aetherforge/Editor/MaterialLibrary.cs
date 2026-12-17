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
            Scanned("MI_Brick", "castle_wall_varriation", moss: 0.2f);
            Surface("MI_RedBrick", Village + "T_RedBrick_BaseColor", Village + "T_Brick_Normal", Village + "T_Brick_Roughness", occlusion: 0, moss: 0.2f);
            Scanned("MI_UnevenBrick", "old_stone_wall", moss: 0.12f);
            Scanned("MI_Plaster", "plastered_wall_02", variation: 0.12f, tint: "#DCD2C2");
            Scanned("MI_RockTrim", "castle_wall_varriation", moss: 0.2f);
            Scanned("MI_RoundTiles", "clay_roof_tiles_02", moss: 0.25f, variation: 0.15f, tint: "#B79C8C");
            Scanned("MI_WoodTrim", "old_planks_02", variation: 0.12f, tint: "#C9B8A6");
            Scanned("MI_WoodTrim_Wear", "old_planks_02", variation: 0.12f, tint: "#E2D6C8");
            Surface("MI_MetalOrnaments", Village + "T_MetalOrnaments_BaseColor", null, Village + "T_MetalOrnaments_Roughness", occlusion: 0, metallic: 0.5f);
            Glass();

            Surface("MI_Trim_Cloth", Props + "T_Trim_Cloth_BaseColor", Props + "T_Trim_Cloth_Normal", Props + "T_Trim_Cloth_ORM", metallic: 1);
            Surface("MI_Trim_Furniture", Props + "T_Trim_Furniture_BaseColor", Props + "T_Trim_Furniture_Normal", Props + "T_Trim_Furniture_ORM", metallic: 1);
            // Furniture wood re-photographed by Tools/rephotograph_trim.sh (atlas layout kept, photographed grain).
            Get("MI_Trim_Furniture").SetTexture("_BaseMap", Paths.Require<Texture2D>(Paths.Generated + "/Trims/T_Trim_Furniture_Scan.png"));
            foreach (string suffix in new[] { "", "_Vertex" })
            {
                float tint = suffix.Length == 0 ? 0 : 1;
                Surface("MI_Trim_Metal" + suffix, Props + "T_Trim_Metal_BaseColor", Props + "T_Trim_Metal_Normal", Props + "T_Trim_Metal_ORM", metallic: 1, vertexTint: tint);
                Surface("MI_Trim_Props" + suffix, Props + "T_Trim_Props_BaseColor", Props + "T_Trim_Props_Normal", Props + "T_Trim_Props_ORM", metallic: 1, vertexTint: tint);
            }
            Surface("MI_Page_Empty", null, null, null, tint: "#E8D9B8");

            foreach (string bark in new[] { "NormalTree", "TwistedTree", "DeadTree" })
                Scanned("Bark_" + bark, "bark_brown_02", moss: 0.2f);
            Scanned("Rocks", "rock_face_03", moss: 0.35f, variation: 0.15f);
            Scanned("PathRocks", "rock_face_03", moss: 0.1f, variation: 0.15f);
            Surface("Mushrooms", Nature + "Mushrooms", null, null);

            Scanned("MI_AncientStone", "castle_wall_varriation", moss: 0.45f, variation: 0.2f);
            Scanned("MI_WoodTrim_Plank", "old_planks_02", variation: 0.15f);
            Scanned("MI_WoodTrim_Log", "bark_brown_02", moss: 0.2f, variation: 0.15f);
            Surface("MI_DistantStone", World + "T_Ground_Rock", World + "T_Ground_Rock_Normal", null, tint: "#8F9CB4");
            Surface("MI_AgedGold", null, null, null, tint: "#D9AD58", metallic: 0.55f, roughness: 0.42f);
            Emissive("MI_AetherRune", "#1C4C7A", "#59C8F5", 1.8f);

            Vegetation();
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
            {
                // A clear mountain stream over stones: green-brown silt, not a painted turquoise.
                Material water = Get("MI_Water");
                water.SetColor("_DeepColor", Hex("#2F4A3A"));
                water.SetColor("_ShallowColor", Hex("#6E8C78"));
                water.SetColor("_FoamColor", Hex("#E8EEEA"));
                water.SetFloat("_Depth", 0.9f);
                water.SetFloat("_Ripple", 0.22f);
                water.SetFloat("_Foam", 0.10f);
                EditorUtility.SetDirty(water);
            }
            WorldShader("MI_FountainWater", "Aetherforge/Water", m =>
            {
                m.SetTexture("_NormalMap", Texture(World + "T_Water_Normal"));
                m.SetFloat("_Foam", 0.05f);
                m.SetFloat("_Flow", 0.12f);
                m.SetFloat("_Depth", 0.35f);
            });
            WorldShader("MI_Sky", "Aetherforge/Sky", null);
            Get("MI_Sky").SetFloat("_Turbidity", 2.4f);
            WorldShader("MI_AetherCrystal", "Aetherforge/Crystal", null);
            WorldShader("MI_Mountains", "Aetherforge/Mountains", null);
            {
                // The distant ranges wear a photographed alpine rock; always re-applied with the shader's defaults.
                Material m = Get("MI_Mountains");
                (Texture2D rock, Texture2D rockNormal, _) = Scan("rock_face_04");
                m.SetTexture("_BaseMap", Texture(World + "T_Noise"));
                m.SetTexture("_RockMap", rock);
                m.SetTexture("_RockNormal", rockNormal);
                m.SetFloat("_RockScale", 26f);
                m.SetColor("_RockColor", Hex("#C9C2BA"));
                m.SetColor("_ForestColor", Hex("#17241A"));
                m.SetColor("_SnowColor", Hex("#DCDFE4"));
                m.SetFloat("_HazeStart", 120f);
                m.SetFloat("_HazeEnd", 1400f);
                m.SetFloat("_HazeMax", 0.8f);
                EditorUtility.SetDirty(m);
            }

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
            Scanned("MI_BethelLimestone", "castle_wall_varriation", moss: 0.12f, variation: 0.12f, vertexTint: 1f);
            Scanned("MI_BethelDressedStone", "old_stone_wall", moss: 0.05f, variation: 0.08f, vertexTint: 1f);
        }

        /// <summary>Folders of CC0 scans, fetched by Tools/fetch_cc0.py with their provenance.</summary>
        public static readonly string[] ScanFolders = { Paths.Content + "/ThirdParty/PolyHaven/Textures/", Paths.Content + "/ThirdParty/AmbientCG/Textures/" };

        /// <summary>The three maps of a CC0 scan: albedo, OpenGL normal, occlusion-roughness-metallic.</summary>
        public static (Texture2D albedo, Texture2D normal, Texture2D orm) Scan(string id)
        {
            foreach (string folder in ScanFolders)
            {
                string stem = folder + id + "/" + id;
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(stem + "_diff.jpg") == null) continue;
                return (Paths.Require<Texture2D>(stem + "_diff.jpg"), Paths.Require<Texture2D>(stem + "_nor.png"), Paths.Require<Texture2D>(stem + "_arm.jpg"));
            }
            throw new System.IO.FileNotFoundException("No CC0 scan named " + id + "; fetch it with Tools/fetch_cc0.py");
        }

        /// <summary>
        /// A surface on a photographed material. Its maps are always re-applied, so that the scan, not an older
        /// stylised texture left in the .mat, decides what the surface looks like.
        /// </summary>
        private static void Scanned(string name, string id, float moss = 0f, float variation = 0.1f, float vertexTint = 0f, string tint = "#FFFFFF")
        {
            (Texture2D albedo, Texture2D normal, Texture2D orm) = Scan(id);
            Create(name, "Aetherforge/Surface", null);
            Material m = Cache[name];
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_OrmMap", orm);
            m.SetColor("_BaseColor", Hex(tint));
            m.SetColor("_MossColor", Hex("#4E5E31"));
            m.SetFloat("_BumpScale", 1f);
            m.SetFloat("_Metallic", 1f);   // the scan's blue channel holds the real metalness
            m.SetFloat("_Roughness", 1f);  // and its green channel the real roughness
            m.SetFloat("_Occlusion", 1f);
            m.SetFloat("_Moss", moss);
            m.SetFloat("_Variation", variation);
            m.SetFloat("_VertexTint", vertexTint);
            m.SetFloat("_Rim", 0f);
            m.SetFloat("_NearFade", name.StartsWith("Bark_") ? 3.2f : 0f);
            EditorUtility.SetDirty(m);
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

        public const string FoliageScans = Paths.Content + "/ThirdParty/PolyHaven/Models/";

        /// <summary>
        /// Materials of the trees, grass and ferns built by Tools/Blender/build_vegetation.py from CC0 Poly Haven
        /// atlases. Re-applied every build, so that the atlases, not an older .mat, decide the look.
        /// </summary>
        private static void Vegetation()
        {
            const string fir = FoliageScans + "fir_tree_01/fir_tree_01_";
            Bark("MI_FirBark", fir + "bark_diff.jpg", fir + "bark_nor_gl.png", fir + "bark_arm.jpg");
            Bark("MI_BroadBark", MaterialLibrary.Scan("bark_brown_02"));
            Leaves("MI_FirTwig", fir + "twig_rgba.png", "#AEBB98", "#D6DFBE", 14f, 0.05f, 0.7f, 0.012f, 0.45f, 0.25f);
            Leaves("MI_BroadLeaves", FoliageScans + "tree_small_02/tree_small_02_leaves_rgba.png", "#B8C49C", "#D8DFB4", 10f, 0.08f, 0.9f, 0.02f, 0.55f, 0.2f);
            Leaves("MI_GrassClump", FoliageScans + "grass_medium_01/grass_medium_01_rgba.png", "#94AC6C", "#C9D69A", 0.45f, 0.16f, 1.6f, 0.02f, 0.5f, 0.75f);
            Leaves("MI_WildflowerStar", FoliageScans + "flower_empodium/flower_empodium_rgba.png", "#FFFFFF", "#FFFFFF", 0.4f, 0.05f, 1.4f, 0.012f, 0.45f, 0.4f);
            Leaves("MI_WildflowerButton", FoliageScans + "flower_stinkkruid/flower_stinkkruid_rgba.png", "#FFFFFF", "#FFFFFF", 0.4f, 0.05f, 1.4f, 0.012f, 0.45f, 0.4f);
            Leaves("MI_Fern", FoliageScans + "fern_02/fern_02_rgba.png", "#B2BE92", "#D2D8AC", 0.8f, 0.06f, 1.2f, 0.015f, 0.5f, 0.3f);
        }

        private static void Bark(string name, (Texture2D albedo, Texture2D normal, Texture2D orm) maps)
        {
            Create(name, "Aetherforge/Surface", null);
            Material m = Cache[name];
            m.SetTexture("_BaseMap", maps.albedo);
            m.SetTexture("_BumpMap", maps.normal);
            m.SetTexture("_OrmMap", maps.orm);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Roughness", 1f);
            m.SetFloat("_Occlusion", 1f);
            m.SetFloat("_Moss", 0.15f);
            m.SetColor("_MossColor", Hex("#4E5E31"));
            m.SetFloat("_Variation", 0.12f);
            m.SetFloat("_NearFade", 3.2f);
            EditorUtility.SetDirty(m);
        }

        private static void Bark(string name, string albedo, string normal, string orm) =>
            Bark(name, (Paths.Require<Texture2D>(albedo), Paths.Require<Texture2D>(normal), Paths.Require<Texture2D>(orm)));

        private static void Leaves(string name, string atlas, string low, string high, float height, float sway, float speed, float flutter, float translucency, float upNormal)
        {
            Create(name, "Aetherforge/Foliage", null);
            Material m = Cache[name];
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(atlas));
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetColor("_BaseColor", Hex(low));
            m.SetColor("_TipColor", Hex(high));
            m.SetFloat("_TipHeight", height);
            m.SetFloat("_SwayHeight", height);
            m.SetFloat("_Sway", sway);
            m.SetFloat("_SwaySpeed", speed);
            m.SetFloat("_Flutter", flutter);
            m.SetFloat("_Translucency", translucency);
            m.SetFloat("_UpNormal", upNormal);
            m.SetFloat("_Cutoff", 0.45f);
            m.SetFloat("_Variation", 0.18f);
            m.SetFloat("_NearFade", name == "MI_GrassClump" ? 1.2f : 2.5f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>
        /// Dyed woollen banners of Bethel: a photographed rough linen weave (CC0) under a deep indigo dye, still moved
        /// by the wind through the foliage shader. Re-applied every build.
        /// </summary>
        private static void Banner()
        {
            Create("MI_Banner", "Aetherforge/Foliage", null);
            Material m = Cache["MI_Banner"];
            // 3.1A, capture of 17:44: a plain indigo weave read as a flat blue shape. The cloth now carries Béthel's
            // gate in gold under a star, inside a gold braid (Tools/Blender/bethel_banner.py over the CC0 linen,
            // laid out on the Quaternius cloth's UV island: u 0.018-0.227, v 0.62-0.997).
            var emblem = AssetDatabase.LoadAssetAtPath<Texture2D>(Paths.Content + "/Textures/World/T_BethelBanner.png");
            if (emblem == null) throw new System.InvalidOperationException("T_BethelBanner.png is missing");
            m.SetTexture("_BaseMap", emblem);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetColor("_BaseColor", Hex("#FFFFFF"));
            m.SetColor("_TipColor", Hex("#E6E6EE"));
            m.SetFloat("_TipHeight", 2f);
            m.SetFloat("_SwayHeight", 2.2f);
            m.SetFloat("_HangsDown", 1);
            m.SetFloat("_Sway", 0.12f);
            m.SetFloat("_Flutter", 0.015f);
            m.SetFloat("_UpNormal", 0);
            m.SetFloat("_Translucency", 0.3f);
            m.SetFloat("_Cutoff", 0);
            m.SetFloat("_Variation", 0.05f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Dark blown glass that reflects the hour's sky; the rooms light up at night (Shaders/Window.shader).</summary>
        private static void Glass()
        {
            Create("MI_WindowGlass", "Aetherforge/Window", null);
            Material m = Cache["MI_WindowGlass"];
            if (m.shader.name != "Aetherforge/Window") m.shader = Shader.Find("Aetherforge/Window");
            m.SetColor("_GlassColor", Hex("#0A0C0D"));
            m.SetColor("_RoomColor", Hex("#FF9E4D"));
            m.SetFloat("_RoomIntensity", 1.6f);
            m.SetTexture("_NoiseMap", Texture(World + "T_Noise"));
            EditorUtility.SetDirty(m);

            // Ground-floor panes: clear glass onto the real furnished rooms (3.1D, see Shaders/WindowClear.shader).
            Create("MI_WindowGlassClear", "Aetherforge/WindowClear", null);
            Material clear = Cache["MI_WindowGlassClear"];
            if (clear.shader.name != "Aetherforge/WindowClear") clear.shader = Shader.Find("Aetherforge/WindowClear");
            clear.SetTexture("_NoiseMap", Texture(World + "T_Noise"));
            EditorUtility.SetDirty(clear);
        }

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
