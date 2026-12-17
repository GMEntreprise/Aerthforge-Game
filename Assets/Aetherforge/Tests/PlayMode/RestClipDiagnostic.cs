#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Diagnostic (17/12): the head and hands of the real Aubin at rest for each candidate rest clip.</summary>
    public sealed class RestClipDiagnostic : BrumevalSession
    {
        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator CompareRestClips()
        {
            yield return StandAt(0f, -9.5f, 5f);
            Animator body = Motor.GetComponentInChildren<Aetherforge.Character.CharacterView>().Body.Animator;
            RuntimeAnimatorController original = body.runtimeAnimatorController;
            AnimationClip rest = original.animationClips.First(c => c.name == "Neutral_Idle" || c.name == "Breathing_Idle");   // the rest clip in the controller
            foreach (string name in new[] { "Breathing_Idle", "Neutral_Idle", "Idle", "Happy_Idle", "Standing_Idle" })
            {
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Aetherforge/Content/ThirdParty/Mixamo/Animations/" + name + ".fbx").OfType<AnimationClip>().First(c => c.name == name);
                var swap = new AnimatorOverrideController(original);
                swap[rest] = clip;
                body.runtimeAnimatorController = swap;
                float drop = 0f, dropMin = 90f, apart = 10f, ahead = -10f;
                for (float t = 0f; t < 4f; t += 1f / 60f)
                {
                    yield return null;
                    if (t < 1f) continue;
                    Transform frame = Motor.transform;
                    Vector3 skull = body.GetBoneTransform(HumanBodyBones.Head).position - body.GetBoneTransform(HumanBodyBones.Neck).position;
                    Vector3 crown = body.GetBoneTransform(HumanBodyBones.Head).up;   // the bone's own axis, towards the top of the skull
                    float d = Mathf.Atan2(Vector3.Dot(crown, frame.forward), Vector3.Dot(crown, Vector3.up)) * Mathf.Rad2Deg;
                    drop = Mathf.Max(drop, d); dropMin = Mathf.Min(dropMin, d);
                    Vector3 hips = body.GetBoneTransform(HumanBodyBones.Hips).position, l = body.GetBoneTransform(HumanBodyBones.LeftHand).position, r = body.GetBoneTransform(HumanBodyBones.RightHand).position;
                    apart = Mathf.Min(apart, Vector3.Distance(l, r));
                    ahead = Mathf.Max(ahead, Mathf.Max(Vector3.Dot(l - hips, frame.forward), Vector3.Dot(r - hips, frame.forward)));
                }
                Debug.Log("REST " + name + ": head bowed " + dropMin.ToString("F0") + ".." + drop.ToString("F0") + " deg, hands " + apart.ToString("F2") + " m apart, " + ahead.ToString("F2") + " m ahead of the hips");
            }
            body.runtimeAnimatorController = original;
            Assert.Pass();
        }
    }
}
#endif
