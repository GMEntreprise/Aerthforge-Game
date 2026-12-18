using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.Tests
{
    public sealed class IdentityRunClipTests
    {
        [TestCase("Jog_Fwd_Loop", "Course_Ombre")]
        [TestCase("Jog_Fwd_Loop", "Course_Forgeron")]
        [TestCase("Sprint_Loop", "Sprint_Ombre")]
        [TestCase("Sprint_Loop", "Sprint_Forgeron")]
        public void IdentityChangesTheUpperBodyAndKeepsTheSourceStride(string sourceName, string variantName)
        {
            AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(ModelImport.Library1)
                .OfType<AnimationClip>().Single(clip => clip.name == sourceName);
            AnimationClip variant = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Aetherforge/Content/Resources/Postures/" + variantName + ".anim");
            Assert.That(variant, Is.Not.Null);
            Assert.That(variant.length, Is.EqualTo(source.length).Within(0.00001f));
            Assert.That(variant.isLooping, Is.True);

            int fixedCurves = 0, changedCurves = 0;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve before = AnimationUtility.GetEditorCurve(source, binding);
                AnimationCurve after = AnimationUtility.GetEditorCurve(variant, binding);
                Assert.That(after, Is.Not.Null, binding.propertyName);
                bool same = before.keys.SequenceEqual(after.keys);
                if (same) fixedCurves++;
                else
                {
                    Assert.That(binding.type, Is.EqualTo(typeof(Animator)));
                    Assert.That(binding.propertyName, Does.StartWith("Spine ").Or.StartWith("Chest ").Or.StartWith("Neck ")
                        .Or.StartWith("Left Arm ").Or.StartWith("Right Arm ").Or.StartWith("Left Forearm ").Or.StartWith("Right Forearm "));
                    changedCurves++;
                }
            }

            Assert.That(fixedCurves, Is.GreaterThan(25));
            Assert.That(changedCurves, Is.GreaterThan(5));
        }
    }
}
