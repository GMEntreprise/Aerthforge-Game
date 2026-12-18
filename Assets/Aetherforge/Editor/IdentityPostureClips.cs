using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal static class IdentityPostureClips
    {
        private const string Folder = "Assets/Aetherforge/Content/Resources/Postures";

        [MenuItem("Aetherforge/Animation/Construire les repos civils")]
        public static void Build()
        {
            var witness = ModelImport.MixamoClip(ContentSetup.RestClip);
            Paths.EnsureFolder(Folder);
            // Keyed muscle offsets over the validated rest. Feet, root, contacts and hand layers are not edited.
            Clip(witness, "Ombre", 0.07f, -0.035f, -0.10f, -0.04f, 0.045f);
            Clip(witness, "Ancien", 0.04f, 0.025f, -0.27f, 0.02f, -0.032f,
                ("Right Arm Down-Up", -0.13f), ("Left Forearm Stretch", -0.10f), ("Right Forearm Stretch", -0.10f));
            Clip(witness, "Garde", -0.045f, 0.012f, 0.04f, 0f, 0.022f);
            Clip(witness, "Marchand", -0.015f, 0.045f, -0.01f, -0.03f, 0.037f);
            Clip(witness, "Forgeron", -0.025f, -0.025f, 0.045f, 0.02f, -0.032f);
            Clip(witness, "Aubergiste", -0.02f, 0.025f, -0.055f, -0.028f, 0.02f);
            Clip(witness, "Passant", 0.015f, -0.018f, -0.015f, 0.015f, -0.026f);
            Clip(witness, "GardeArc", 0.02f, -0.07f, -0.025f, 0.01f, 0.025f,
                ("Left Arm Front-Back", 0.20f), ("Left Forearm Stretch", -0.35f),
                ("Left Hand Down-Up", 0.12f), ("Left Arm Twist In-Out", -0.10f));
            AssetDatabase.SaveAssets();
        }

        private static void Clip(AnimationClip source, string name, float spine, float turn, float arms, float neck, float offset, params (string muscle, float bias)[] pose)
        {
            string path = Folder + "/" + name + ".anim";
            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = name;
            var bindings = AnimationUtility.GetCurveBindings(copy);
            if (!copy.humanMotion || bindings.Length == 0)
                throw new InvalidOperationException("The civil rest witness must expose editable humanoid curves.");
            Adjust("Spine Front-Back", spine);
            Adjust("Spine Twist Left-Right", turn, offset);
            Adjust("Chest Twist Left-Right", turn * 0.55f);
            Adjust("Neck Nod Down-Up", neck);
            Adjust("Left Arm Down-Up", arms);
            Adjust("Right Arm Down-Up", arms * 0.65f);
            foreach (var (muscle, bias) in pose) Adjust(muscle, bias);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            var prior = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (prior == null) AssetDatabase.CreateAsset(copy, path);
            else
            {
                EditorUtility.CopySerialized(copy, prior);
                UnityEngine.Object.DestroyImmediate(copy);
                EditorUtility.SetDirty(prior);
            }

            void Adjust(string muscle, float bias, float wave = 0f)
            {
                EditorCurveBinding binding = bindings.FirstOrDefault(b => b.type == typeof(Animator) && b.propertyName == muscle);
                if (binding.type == null)
                    throw new InvalidOperationException("Missing expected muscle: " + muscle);
                AnimationCurve original = AnimationUtility.GetEditorCurve(copy, binding);
                var keys = new Keyframe[121];
                for (int i = 0; i < keys.Length; i++)
                {
                    float t = i / 120f;
                    float time = t * source.length;
                    float value = original.Evaluate(time) + bias + wave * (1f - Mathf.Cos(t * Mathf.PI * 2f)) * 0.5f;
                    keys[i] = new Keyframe(time, Mathf.Clamp(value, -1f, 1f));
                }
                var edit = new AnimationCurve(keys);
                for (int i = 0; i < keys.Length; i++) edit.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(copy, binding, edit);
            }
        }
    }
}
