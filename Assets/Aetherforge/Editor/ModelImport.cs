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

        private static readonly Dictionary<string, string[]> Clips = new Dictionary<string, string[]>
        {
            [Library1] = new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Start", "Jump_Loop", "Jump_Land" },
            [Library2] = new[] { "Farm_Harvest" }
        };

        public static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Paths.Content }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.userData == "aetherforge") continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                bool normal = name.EndsWith("_Normal");
                bool data = name.EndsWith("_ORM") || name.EndsWith("_Roughness") || name.Contains("Noise");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !data && !normal;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = name.StartsWith("Lea") || name == "Flowers" || name == "T_VineLeaf";
                bool sprite = path.Contains("/Icons/") || path.Contains("/VFX/");
                importer.alphaTestReferenceValue = 0.4f;
                importer.alphaIsTransparency = importer.mipMapsPreserveCoverage || sprite;
                if (sprite) importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.maxTextureSize = path.Contains("/Hero/") ? 2048 : 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.userData = "aetherforge";
                importer.SaveAndReimport();
            }
        }

        public static void ConfigureModels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Paths.Content }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool staleMaterials = importer.GetExternalObjectMap().Values.Any(o => o == null);
                if (importer.userData == "aetherforge" && !staleMaterials) continue;
                bool hero = path == HeroModel, library = Clips.ContainsKey(path);
                importer.importCameras = importer.importLights = importer.importBlendShapes = false;
                importer.animationType = hero || library ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
                if (hero || library) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = library;
                importer.materialImportMode = library ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
                importer.isReadable = path.Contains("/Nature/") || path.Contains("Bridge");
                if (!library) Remap(path, importer);
                importer.userData = "aetherforge";
                importer.SaveAndReimport();
                if (library) SelectClips(path);
            }
        }

        private static void Remap(string path, ModelImporter importer)
        {
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                if (MaterialLibrary.TryGet(embedded.name, out Material material))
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
                clip.loopTime = clip.loop = wanted.EndsWith("_Loop");
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                selected.Add(clip);
            }
            importer.clipAnimations = selected.ToArray();
            importer.SaveAndReimport();
        }
    }
}
