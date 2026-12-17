using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The user's rigged Tripo characters (17/12, ~/Desktop/animation, Documentation/Assets/MODELES_ANIMATION.csv),
    /// converted by Tools/Blender/build_tripo_character.py into Content/Characters/Tripo/&lt;Name&gt;/: the same 67-bone
    /// humanoid as Aubin V3, so they get the same mapping, T pose, materials and animations as him. One prefab each.
    /// Unrigged models are not here: they wait for their rig (listed in the CSV).
    /// </summary>
    internal static class TripoCharacters
    {
        public const string Folder = Paths.Content + "/Characters/Tripo/";
        private const string Version = "tripo-character-2";

        public static string[] Names => AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))
            ? AssetDatabase.GetSubFolders(Folder.TrimEnd('/')).Select(Path.GetFileName).OrderBy(n => n).ToArray() : new string[0];

        public static string Model(string name) => Folder + name + "/" + name + ".fbx";
        public static string Prefab(string name) => Folder + name + "/" + name + ".prefab";

        public static void Build()
        {
            foreach (string name in Names)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Model(name)) == null) continue;
                Material body = Material(name);
                var importer = (ModelImporter)AssetImporter.GetAtPath(Model(name));
                if (importer.userData != Version)
                {
                    foreach ((string map, bool colour) in new[] { ("_BaseColor", true), ("_Normal", false), ("_ORM", false) })
                        if (AssetImporter.GetAtPath(Folder + name + "/" + name + map + ".png") is TextureImporter texture)
                        {
                            texture.textureType = map == "_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                            texture.sRGBTexture = colour;
                            texture.maxTextureSize = 1024; // 3.1F: 26 catalogue bodies; Aubin keeps 2K
                            texture.SaveAndReimport();
                        }
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importCameras = importer.importLights = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    importer.importAnimation = true;
                    foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(Model(name)).OfType<Material>())
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(embedded), body);
                    importer.humanDescription = AubinBuilder.MapByName(Model(name), importer.humanDescription);
                    importer.SaveAndReimport();
                    importer.clipAnimations = AubinBuilder.AubinClips(importer, name + "_");
                    importer.SaveAndReimport();
                    AubinBuilder.EnforceTPose(importer, Model(name));
                    importer.userData = Version;
                    importer.SaveAndReimport();
                }
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Model(name)).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isHuman || !avatar.isValid) throw new System.InvalidOperationException(name + " did not map to a valid humanoid avatar");
                SavePrefab(name);
            }
        }

        private static Material Material(string name)
        {
            Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + "/" + name + suffix + ".png");
            Material m = Paths.LoadOrCreate(Folder + name + "/" + name + ".mat", () => new Material(Shader.Find("Aetherforge/Character")));
            m.SetTexture("_BaseMap", Map("_BaseColor"));
            m.SetTexture("_BumpMap", Map("_Normal"));
            m.SetTexture("_OrmMap", Map("_ORM"));
            m.SetVector("_Tint", Vector4.one);
            m.SetFloat("_Roughness", 1f);
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Occlusion", 1f);
            m.SetFloat("_Scatter", 0.12f);
            m.SetFloat("_Rim", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Plays Aubin's animations (his override of the game's controller): the same gestures for everyone.</summary>
        private static void SavePrefab(string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(Model(name)));
            instance.name = name;
            Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            RuntimeAnimatorController own = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AubinBuilder.Override);
            animator.runtimeAnimatorController = own != null ? own : Paths.Require<RuntimeAnimatorController>(ContentSetup.Animator);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(instance, Prefab(name));
            Object.DestroyImmediate(instance);
        }
    }
}
