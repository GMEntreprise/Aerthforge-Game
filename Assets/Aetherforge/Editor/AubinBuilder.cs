using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Aubin V2 (phase 2.8.3C), the protagonist as a realistic modular humanoid: imports the model made by
    /// Tools/Blender/build_aubin.py as a Unity humanoid, dresses it in the official palette (Documentation/AUBIN_V2.md)
    /// and saves a validation prefab driven by the game's own animator. The game's player body is not replaced here:
    /// that happens once the validation (CharacterLab, AubinValidationTests) is approved.
    /// </summary>
    internal static class AubinBuilder
    {
        public const string Folder = Paths.Content + "/Characters/Aubin/";
        public const string Model = Folder + "Aubin.fbx";
        public const string Prefab = Folder + "Aubin_V2.prefab";

        /// <summary>The studio's Tripo generation, rebuilt on V2's skeleton by Tools/Blender/build_aubin_tripo.py.</summary>
        public const string TripoModel = Folder + "AubinTripo.fbx", TripoPrefab = Folder + "Aubin_Tripo.prefab";
        private const string Textures = Folder + "Textures/";

        /// <summary>The official palette, as the final average colour of each surface (sRGB hex).</summary>
        public static class Palette
        {
            public const string Hood = "#192D46", Tunic = "#304C6B", Scarf = "#DED4B9", Leather = "#60412D", Boots = "#39291F",
                Embroidery = "#B79A58", Trousers = "#343D48", Hair = "#1E1813", Beard = "#2A1E17";

            /// <summary>Warm medium-brown skin over the neutral skin scan (linear multiplier); a player choice later.</summary>
            public static readonly Vector4 SkinTone = new Vector4(0.456f, 0.302f, 0.218f, 1f);
        }

        // Neutral grey weave and leather (mean 0.8 sRGB, made from the CC0 scans): the tint alone sets the colour.
        private const float NeutralLinear = 0.604f;

        public static void Build()
        {
            MaterialLibrary.Build();
            Configure();
            SavePrefab(Model, Prefab, "Aubin_V2");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TripoModel) == null) return;
            ConfigureTripo();
            SavePrefab(TripoModel, TripoPrefab, "Aubin_Tripo");
        }

        private static void SavePrefab(string modelPath, string prefabPath, string name)
        {
            var model = Paths.Require<GameObject>(modelPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = Paths.Require<AnimatorController>(ContentSetup.Animator);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (SkinnedMeshRenderer r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
            }
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
        }

        /// <summary>One fused body with baked PBR maps (colour, OpenGL normal, occlusion-roughness-metal).</summary>
        private static void ConfigureTripo()
        {
            foreach ((string map, bool colour) in new[] { ("AubinTripo_BaseColor", true), ("AubinTripo_Normal", false), ("AubinTripo_ORM", false) })
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath(Textures + map + ".png");
                bool normal = map.EndsWith("Normal");
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (texture.textureType == type && texture.sRGBTexture == colour && texture.maxTextureSize == 2048) continue;
                texture.textureType = type;
                texture.sRGBTexture = colour;
                texture.maxTextureSize = 2048;
                texture.SaveAndReimport();
            }
            Material body = Paths.LoadOrCreate(Paths.Materials + "/AU_TripoBody.mat", () => new Material(Shader.Find("Aetherforge/Character")));
            body.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + "AubinTripo_BaseColor.png"));
            body.SetTexture("_BumpMap", Paths.Require<Texture2D>(Textures + "AubinTripo_Normal.png"));
            body.SetTexture("_OrmMap", Paths.Require<Texture2D>(Textures + "AubinTripo_ORM.png"));
            body.SetVector("_Tint", Vector4.one);
            body.SetFloat("_Roughness", 1f);
            body.SetFloat("_Metallic", 1f);
            body.SetFloat("_Occlusion", 1f);
            body.SetFloat("_Scatter", 0.12f);
            body.SetFloat("_Rim", 0.1f);
            EditorUtility.SetDirty(body);
            var importer = (ModelImporter)AssetImporter.GetAtPath(TripoModel);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(TripoModel).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(embedded), body);
            importer.SaveAndReimport();
            // Same skeleton as V2, whose automatic mapping found every finger; the Tripo import's did not (stiff
            // hands, no finger poses): take V2's bone mapping, keep this model's own rest skeleton.
            var v2 = (ModelImporter)AssetImporter.GetAtPath(Model);
            HumanDescription description = importer.humanDescription;
            HumanBone[] mapping = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().First().humanDescription.human;
            if (description.human == null || description.human.Length < mapping.Length)
            {
                description.human = mapping;
                if (description.skeleton == null || description.skeleton.Length == 0)
                    description.skeleton = AssetDatabase.LoadAllAssetsAtPath(TripoModel).OfType<Avatar>().First().humanDescription.skeleton;
                importer.humanDescription = description;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            EnforceTPose(importer);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(TripoModel).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman || !avatar.isValid) throw new System.InvalidOperationException("Aubin (Tripo) did not map to a valid humanoid avatar");
            if (!avatar.humanDescription.human.Any(b => b.humanName == "Right Middle Proximal")) throw new System.InvalidOperationException("Aubin (Tripo) lost its fingers in the humanoid mapping");
        }

        /// <summary>
        /// The avatar's reference pose as a true T pose (17/12). The Tripo body is bound in an A pose (arms 50° below the
        /// horizontal, fingers 20-50° down) that the avatar took for its T pose: every humanoid clip was applied against
        /// that, so at rest his arms stood out (23°) with the fingers spread (PreviewAubinTests). Like Unity's "Enforce
        /// T-Pose": only the calibration skeleton changes, the mesh and its binding stay as they are.
        /// </summary>
        private static void EnforceTPose(ModelImporter importer)
        {
            HumanDescription description = importer.humanDescription;
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TripoModel));
            try
            {
                Dictionary<string, Transform> byName = model.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                Transform Bone(string human) => description.human.Where(h => h.humanName == human).Select(h => byName.TryGetValue(h.boneName, out Transform t) ? t : null).FirstOrDefault();
                Transform leftLeg = Bone("LeftUpperLeg"), rightLeg = Bone("RightUpperLeg");
                Vector3 right = Vector3.ProjectOnPlane(rightLeg.position - leftLeg.position, Vector3.up).normalized;
                Vector3 forward = Vector3.Cross(right, Vector3.up).normalized;
                // A bone points at the next one in its chain; turned in world space, parent first, so its children follow.
                void Aim(Transform bone, Transform next, Vector3 direction)
                {
                    if (bone == null || next == null) return;
                    bone.rotation = Quaternion.FromToRotation(next.position - bone.position, direction) * bone.rotation;
                }
                foreach (string side in new[] { "Left", "Right" })
                {
                    Vector3 outward = side == "Right" ? right : -right;
                    Transform upper = Bone(side + "UpperArm"), lower = Bone(side + "LowerArm"), hand = Bone(side + "Hand");
                    Aim(upper, lower, outward);
                    Aim(lower, hand, outward);
                    // Unity's human names: "LeftHand", but "Left Index Proximal" with spaces for the fingers.
                    Aim(hand, Bone(side + " Middle Proximal"), outward);
                    foreach (string finger in new[] { "Index", "Middle", "Ring", "Little" })
                    {
                        Aim(Bone(side + " " + finger + " Proximal"), Bone(side + " " + finger + " Intermediate"), outward);
                        Aim(Bone(side + " " + finger + " Intermediate"), Bone(side + " " + finger + " Distal"), outward);
                    }
                    // The thumb points out and forward at 45°, as in Unity's own T pose.
                    Vector3 thumb = (outward + forward).normalized;
                    Aim(Bone(side + " Thumb Proximal"), Bone(side + " Thumb Intermediate"), thumb);
                    Aim(Bone(side + " Thumb Intermediate"), Bone(side + " Thumb Distal"), thumb);
                }
                SkeletonBone[] skeleton = description.skeleton;
                bool changed = false;
                for (int i = 0; i < skeleton.Length; i++)
                {
                    if (!byName.TryGetValue(skeleton[i].name, out Transform t) || t == model.transform) continue;
                    if (Quaternion.Angle(skeleton[i].rotation, t.localRotation) > 0.01f) changed = true;
                    skeleton[i].rotation = t.localRotation;
                }
                if (!changed) return;
                description.skeleton = skeleton;
                importer.humanDescription = description;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        private static void Configure()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Textures.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var texture = (TextureImporter)AssetImporter.GetAtPath(path);
                if (System.IO.Path.GetFileName(path).StartsWith("AubinTripo")) continue;   // ConfigureTripo
                bool mask = path.EndsWith("Aubin_Beard.png");
                bool cut = path.Contains("eyebrow") || path.Contains("eyelash") || path.Contains("short02");
                if (texture.sRGBTexture == !mask && texture.alphaIsTransparency == cut && texture.maxTextureSize == 2048) continue;
                texture.sRGBTexture = !mask;
                texture.alphaIsTransparency = cut;
                texture.mipMapsPreserveCoverage = cut;
                texture.alphaTestReferenceValue = 0.4f;
                texture.maxTextureSize = 2048;
                texture.SaveAndReimport();
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = importer.importLights = false;
            importer.importBlendShapes = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(embedded), MaterialFor(embedded.name));
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman || !avatar.isValid) throw new System.InvalidOperationException("Aubin V2 did not map to a valid humanoid avatar");
        }

        public static Material MaterialFor(string embedded)
        {
            string key = embedded.ToLowerInvariant();
            if (key.Contains("scarf_trim")) return Cloth("AU_Embroidery", "AU_Weave", "rough_linen", Palette.Embroidery, 14f, 0.35f);
            if (key.Contains("scarf")) return Cloth("AU_Scarf", "AU_Weave", "rough_linen", Palette.Scarf, 9f, 0f);
            if (key.Contains("hood")) return Cloth("AU_Hood", "AU_Weave", "rough_linen", Palette.Hood, 7f, 0f);
            if (key.Contains("sweater") || key.Contains("skirt")) return Cloth("AU_Tunic", "AU_Weave", "rough_linen", Palette.Tunic, 7f, 0f);
            if (key.Contains("pants")) return Cloth("AU_Trousers", "AU_Weave", "rough_linen", Palette.Trousers, 7f, 0f);
            if (key.Contains("boot")) return Cloth("AU_Boots", "AU_Leather", "brown_leather", Palette.Boots, 3f, 0f);
            if (key.Contains("belt") || key.Contains("pouch") || key.Contains("wrap")) return Cloth("AU_Leather", "AU_Leather", "brown_leather", Palette.Leather, 3f, 0f);
            if (key.Contains("low-poly")) return Lit("AU_Eyes", "brown_eye", "#FFFFFF", 0.85f, false);
            if (key.Contains("eyebrow")) return Lit("AU_Eyebrows", "eyebrow001", "#FFFFFF", 0.2f, true);
            if (key.Contains("eyelash")) return Lit("AU_Eyelashes", "eyelashes01", "#FFFFFF", 0.2f, true);
            // The hair scan averages sRGB (0.33, 0.26, 0.22) where it covers: scaled to the palette's near-black brown.
            if (key.Contains("short02") || key.Contains("hair")) return Lit("AU_Hair", "short02_diffuse", "#5C5A57", 0.34f, true);
            if (key.Contains("teeth")) return Lit("AU_Teeth", "teeth", "#FFFFFF", 0.5f, false);
            if (key.Contains("tongue")) return Lit("AU_Tongue", "tongue01_diffuse", "#FFFFFF", 0.55f, false);
            return Skin();
        }

        /// <summary>Linear tint that brings the neutral texture's average to the palette colour.</summary>
        public static Color TintFor(string hex)
        {
            Color target = MaterialLibrary.Hex(hex).linear;
            return new Color(target.r / NeutralLinear, target.g / NeutralLinear, target.b / NeutralLinear, 1f).gamma;
        }

        private static Material Cloth(string name, string neutral, string scan, string hex, float tiling, float metallic)
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () => new Material(Shader.Find("Aetherforge/Surface")));
            (Texture2D _, Texture2D normal, Texture2D orm) = MaterialLibrary.Scan(scan);
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + neutral + ".png"));
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_OrmMap", orm);
            m.SetColor("_BaseColor", TintFor(hex));
            m.SetFloat("_Roughness", 1f);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Occlusion", 1f);
            m.SetFloat("_Variation", 0f);
            m.SetFloat("_Moss", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Skin()
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/AU_Skin.mat", () => new Material(Shader.Find("Aetherforge/Character")));
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + "young_lightskinned_male_diffuse2.png"));
            m.SetVector("_Tint", Palette.SkinTone);
            // The short beard: its mask is the skin's mark map (R), its colour and density player choices.
            m.SetTexture("_MarkMap", Paths.Require<Texture2D>(Textures + "Aubin_Beard.png"));
            m.SetVector("_MarkWeights", new Vector4(0.88f, 0f, 0f, 0f));
            Color beard = MaterialLibrary.Hex(Palette.Beard).linear;
            m.SetVector("_MarkTint", new Vector4(beard.r, beard.g, beard.b, 1f));
            m.SetFloat("_Roughness", 0.72f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Scatter", 0.32f);
            m.SetFloat("_Rim", 0.12f);
            m.SetFloat("_Occlusion", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Lit(string name, string texture, string tint, float smoothness, bool cutout)
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + texture + ".png"));
            m.SetColor("_BaseColor", MaterialLibrary.Hex(tint));
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.4f);
            m.SetFloat("_Cull", cutout ? 0f : 2f);
            if (cutout) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = cutout ? (int)RenderQueue.AlphaTest : -1;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
