using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal static class IdentityRunClips
    {
        private const string Folder = "Assets/Aetherforge/Content/Resources/Postures";

        [MenuItem("Aetherforge/Animation/Construire les courses par identité")]
        public static void Build()
        {
            foreach (var (source, prefix) in new[] { ("Jog_Fwd_Loop", "Course_"), ("Sprint_Loop", "Sprint_") })
            {
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ModelImport.Library1)
                    .OfType<AnimationClip>().Single(candidate => candidate.name == source);
                BuildVariant(clip, prefix + "Ombre",
                    ("Spine Front-Back", 0.84f, 0.07f), ("Spine Twist Left-Right", 0.64f, 0f),
                    ("Chest Twist Left-Right", 0.62f, 0f), ("Neck Nod Down-Up", 0.8f, -0.035f),
                    ("Left Arm Down-Up", 1f, -0.09f), ("Right Arm Down-Up", 1f, -0.09f),
                    ("Left Arm Front-Back", 0.73f, 0.10f), ("Right Arm Front-Back", 0.73f, 0.10f),
                    ("Left Forearm Stretch", 0.87f, -0.11f), ("Right Forearm Stretch", 0.87f, -0.11f));
                BuildVariant(clip, prefix + "Forgeron",
                    ("Spine Front-Back", 0.84f, -0.025f), ("Spine Twist Left-Right", 0.78f, 0f),
                    ("Chest Twist Left-Right", 0.96f, 0f), ("Neck Nod Down-Up", 0.82f, 0.03f),
                    ("Left Arm Down-Up", 1f, 0.075f), ("Right Arm Down-Up", 1f, 0.075f),
                    ("Left Arm Front-Back", 0.84f, -0.055f), ("Right Arm Front-Back", 0.84f, -0.055f),
                    ("Left Forearm Stretch", 0.76f, 0.075f), ("Right Forearm Stretch", 0.76f, 0.075f));
            }

            AssetDatabase.SaveAssets();
        }

        private static void BuildVariant(AnimationClip source, string name, params (string muscle, float amplitude, float offset)[] changes)
        {
            if (!source.humanMotion) throw new InvalidOperationException(source.name + " must be Humanoid.");
            var clip = UnityEngine.Object.Instantiate(source);
            clip.name = name;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            var edited = new Dictionary<EditorCurveBinding, AnimationCurve>();
            foreach (var (muscle, amplitude, offset) in changes)
            {
                EditorCurveBinding binding = bindings.Single(curve => curve.type == typeof(Animator) && curve.propertyName == muscle);
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                Keyframe[] keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value = keys[i].value * amplitude + offset;
                    keys[i].inTangent *= amplitude;
                    keys[i].outTangent *= amplitude;
                }
                curve.keys = keys;
                edited.Add(binding, curve);
            }
            // Only edit upper-body muscles. The source duration, roots and leg tracks keep the blend tree's stride calibration.
            AnimationUtility.SetEditorCurves(clip, edited.Keys.ToArray(), edited.Values.ToArray());
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string path = Folder + "/" + name + ".anim";
            var previous = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (previous == null) AssetDatabase.CreateAsset(clip, path);
            else
            {
                EditorUtility.CopySerialized(clip, previous);
                EditorUtility.SetDirty(previous);
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }
    }
}
