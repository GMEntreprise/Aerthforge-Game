using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Living animals (phase 1.7): the Quaternius CC0 horse, dog and cat, the only animal models of the user's library
    /// with a skeleton and animations (all Tripo animals are rigid, see Documentation/Tripo_A_Generer.md). Generic rigs,
    /// looping clips, and one small Animator per species driven by a "Speed" parameter.
    /// </summary>
    internal static class AnimalImport
    {
        public const string Folder = Paths.Content + "/Animals/";
        private const string Version = "aetherforge-animal-1";

        /// <summary>Species, its clips (take name suffix → clip name) and the speed at which each plays in the blend.</summary>
        private static readonly Dictionary<string, (string take, string clip, float speed)[]> Species = new Dictionary<string, (string, string, float)[]>
        {
            ["Horse"] = new[] { ("Idle", "Idle", 0f), ("WalkSlow", "WalkSlow", 1.4f), ("Walk", "Walk", 3.5f), ("Run", "Run", 8f) },
            ["Dog"] = new[] { ("Idle", "Idle", 0f), ("Walking", "Walk", 1.4f) },
            ["Cat"] = new[] { ("Idle", "Idle", 0f), ("Walking", "Walk", 0.9f) }
        };

        public static string Model(string species) => Folder + species + ".fbx";
        public static string Controller(string species) => Folder + species + ".controller";

        public static void Configure()
        {
            foreach (KeyValuePair<string, (string take, string clip, float speed)[]> species in Species)
            {
                string path = Model(species.Key);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) continue;
                if (importer.userData != Version)
                {
                    importer.animationType = ModelImporterAnimationType.Generic;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importAnimation = true;
                    importer.importCameras = importer.importLights = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    importer.SaveAndReimport();
                    var clips = new List<ModelImporterClipAnimation>();
                    foreach ((string take, string clip, float _) in species.Value)
                    {
                        ModelImporterClipAnimation found = importer.defaultClipAnimations.First(c => c.takeName.EndsWith("|" + take) || c.takeName == take);
                        found.name = clip;
                        found.loopTime = found.loop = true;
                        found.lockRootRotation = found.lockRootHeightY = found.lockRootPositionXZ = true;
                        found.keepOriginalOrientation = found.keepOriginalPositionY = found.keepOriginalPositionXZ = true;
                        clips.Add(found);
                    }
                    importer.clipAnimations = clips.ToArray();
                    importer.userData = Version;
                    importer.SaveAndReimport();
                }
                BuildController(species.Key, species.Value);
            }
        }

        private static void BuildController(string species, (string take, string clip, float speed)[] clips)
        {
            string path = Controller(species);
            // Made once: running again creates nothing new and keeps the references of the scenes.
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) return;
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimationClip[] all = AssetDatabase.LoadAllAssetsAtPath(Model(species)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            AnimatorState state = controller.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach ((string _, string clip, float speed) in clips) tree.AddChild(all.First(c => c.name == clip), speed);
            controller.layers[0].stateMachine.defaultState = state;
            AssetDatabase.SaveAssets();
        }
    }
}
