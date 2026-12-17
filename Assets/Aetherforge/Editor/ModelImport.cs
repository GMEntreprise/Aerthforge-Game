using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Import rules applied once per asset. Re-running only touches assets whose settings differ.</summary>
    internal static class ModelImport
    {
        public const string Library1 = Paths.Quaternius + "/Animations/AnimationLibrary_Unity_Standard.fbx";
        public const string Library2 = Paths.Quaternius + "/Animations/UAL2_Standard.fbx";
        public const string HeroModel = Paths.Hero + "/Hero.fbx";
        public const string BroadBody = Paths.Player + "/Body_Male.fbx";
        public const string SlightBody = Paths.Player + "/Body_Female.fbx";
        public const string LumelinModel = Paths.Lumelin + "/Lumelin.fbx";
        private const string Configured = "aetherforge", LibraryConfigured = "aetherforge-2";

        private static readonly Dictionary<string, string[]> Clips = new Dictionary<string, string[]>
        {
            [Library1] = new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Start", "Jump_Loop", "Jump_Land", "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Idle_Talking_Loop", "Interact", "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Exit" },
            [Library2] = new[] { "Farm_Harvest", "Idle_FoldArms_Loop", "Yes" },
            [LumelinModel] = new[] { "Lumelin_Idle", "Lumelin_Alert", "Lumelin_Walk", "Lumelin_Run", "Lumelin_Rest" }
        };

        public static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Paths.Content }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(TripoProps.Folder) || path.StartsWith(TripoCharacters.Folder)) continue;
                // CC0 scans (Poly Haven, ambientCG) follow their own naming: _diff, _nor, _arm.
                bool scan = path.Contains("/PolyHaven/") || path.Contains("/AmbientCG/");
                string version = scan ? "aetherforge-scan-1" : "aetherforge";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.userData == version) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                bool normal = name.EndsWith("_Normal") || (scan && (name.EndsWith("_nor") || name.EndsWith("_nor_gl")));
                bool data = (scan && name.EndsWith("_arm")) || name.EndsWith("_ORM") || name.EndsWith("_Roughness") || name.EndsWith("_Mask") || name.Contains("Marks") || name.Contains("Noise");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !data && !normal;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = name.StartsWith("Lea") || name == "Flowers" || name == "T_VineLeaf" || name.EndsWith("_rgba");
                bool sprite = path.Contains("/Icons/") || path.Contains("/VFX/");
                importer.alphaTestReferenceValue = 0.4f;
                importer.alphaIsTransparency = importer.mipMapsPreserveCoverage || sprite;
                if (sprite) importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.maxTextureSize = path.Contains("/Hero/") || path.Contains("/Player/") || scan ? 2048 : 1024;
                if (scan) importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.userData = version;
                importer.SaveAndReimport();
            }
        }

        public const string Mixamo = Paths.Content + "/ThirdParty/Mixamo/Animations/";

        /// <summary>
        /// Mixamo clips (phase 2.8.3): skeleton-only humanoid animations, one clip per file, named after the file.
        /// Provenance and rights status in ThirdParty/Mixamo/MANIFEST.json.
        /// </summary>
        public static void ConfigureMixamo()
        {
            const string version = "aetherforge-mixamo-3";
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Mixamo.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                if (importer.userData == version) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.importCameras = importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
                ModelImporterClipAnimation clip = importer.defaultClipAnimations[0];
                clip.name = name;
                clip.loopTime = clip.loop = name.EndsWith("_Idle") || name.EndsWith("_Loop");
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                // Half a turn (17/12): the Mixamo files face +Z where the game's clips (Quaternius) face -Z, which
                // CharacterBuilder turns round. Without it every Mixamo clip turned Aubin round at rest (chest 179 deg from
                // the motor): the carried stool, the rod and his face ended on the wrong side (PostureIdleTests).
                clip.rotationOffset = 180f;
                importer.clipAnimations = new[] { clip };
                importer.userData = version;
                importer.SaveAndReimport();
            }
        }

        public static AnimationClip MixamoClip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Mixamo + name + ".fbx").OfType<AnimationClip>().First(c => c.name == name);

        public static void ConfigureModels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Paths.Content }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                // The realistic character candidate is configured by the character lab (humanoid, own materials).
                if (path == CharacterLabBuilder.Candidate || path == AubinBuilder.Model || path == AubinBuilder.TripoModel || path.StartsWith(Mixamo)) continue;
                // Tripo props (phase 1.4) and living animals (phase 1.7) have their own rules: TripoProps, AnimalImport.
                if (path.StartsWith(TripoProps.Folder) || path.StartsWith(AnimalImport.Folder) || path.StartsWith(AubinBuilder.Animations) || path.StartsWith(TripoCharacters.Folder)) continue;
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool staleMaterials = importer.GetExternalObjectMap().Values.Any(o => o == null);
                bool creature = path == LumelinModel, library = Clips.ContainsKey(path) && !creature;
                string version = path == Library1 ? "aetherforge-seating" : library ? LibraryConfigured : Configured;
                if (importer.userData == version && !staleMaterials) continue;
                bool modular = path == BroadBody || path == SlightBody, hero = path == HeroModel || modular;
                importer.importCameras = importer.importLights = false;
                importer.importBlendShapes = modular;
                if (modular) importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
                importer.animationType = hero || library ? ModelImporterAnimationType.Human : creature ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                if (hero || library || creature) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = library || creature;
                importer.materialImportMode = library ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
                importer.isReadable = path.Contains("/Nature/") || path.Contains("Bridge");
                if (!library) Remap(path, importer);
                importer.userData = version;
                importer.SaveAndReimport();
                if (library || creature) SelectClips(path);
            }
        }

        private static void Remap(string path, ModelImporter importer)
        {
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                if (MaterialLibrary.TryGet((path.StartsWith(Paths.Player) ? "PC_" : string.Empty) + embedded.name, out Material material))
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(embedded), material);
                else Debug.LogWarning("No Aetherforge material for '" + embedded.name + "' in " + path);
            }
        }

        private static void SelectClips(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var selected = new List<ModelImporterClipAnimation>();
            foreach (string wanted in Clips[path])
            {
                ModelImporterClipAnimation clip = importer.defaultClipAnimations.FirstOrDefault(c => c.takeName == wanted || c.takeName.EndsWith("|" + wanted));
                if (clip == null) throw new System.InvalidOperationException("Clip " + wanted + " not found. Available: " + string.Join(", ", importer.defaultClipAnimations.Select(c => c.takeName)));
                clip.name = wanted;
                clip.loopTime = clip.loop = wanted.EndsWith("_Loop") || path == LumelinModel;
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                // Half a turn (17/12): the Mixamo files face +Z where the game's clips (Quaternius) face -Z, which
                // CharacterBuilder turns round. Without it every Mixamo clip turned Aubin round at rest (chest 179 deg from
                // the motor): the carried stool, the rod and his face ended on the wrong side (PostureIdleTests).
                clip.rotationOffset = 180f;
                selected.Add(clip);
            }
            importer.clipAnimations = selected.ToArray();
            importer.SaveAndReimport();
        }
    }
}
