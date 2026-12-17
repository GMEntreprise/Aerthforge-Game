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
            AnimationClip rest = original.animationClips.First(c => c.name == "Idle_17");   // ContentSetup.RestClip   // the rest clip in the controller
            foreach (string name in new[] { "Idle_17", "Neutral_Idle", "Breathing_Idle", "Happy_Idle", "Idle" })
            {
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Aetherforge/Content/ThirdParty/Mixamo/Animations/" + name + ".fbx").OfType<AnimationClip>().First(c => c.name == name);
                var swap = new AnimatorOverrideController(original);
                swap[rest] = clip;
                body.runtimeAnimatorController = swap;
                float drop = 0f, ahead = -10f, sideL = 0f, sideR = 0f, belowL = 0f, belowR = 0f, elbowL = 0f, elbowR = 0f; int n = 0;
                for (float t = 0f; t < 4f; t += 1f / 60f)
                {
                    yield return null;
                    if (t < 1f) continue;
                    Transform frame = Motor.transform;
                    Vector3 crown = body.GetBoneTransform(HumanBodyBones.Head).up;
                    drop = Mathf.Max(drop, Mathf.Atan2(Vector3.Dot(crown, frame.forward), Vector3.Dot(crown, Vector3.up)) * Mathf.Rad2Deg);
                    Vector3 hips = body.GetBoneTransform(HumanBodyBones.Hips).position;
                    Vector3 l = body.GetBoneTransform(HumanBodyBones.LeftHand).position, r = body.GetBoneTransform(HumanBodyBones.RightHand).position;
                    ahead = Mathf.Max(ahead, Mathf.Max(Vector3.Dot(l - hips, frame.forward), Vector3.Dot(r - hips, frame.forward)));
                    sideL += Mathf.Abs(Vector3.Dot(l - hips, frame.right)); sideR += Mathf.Abs(Vector3.Dot(r - hips, frame.right));
                    belowL += body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position.y - l.y; belowR += body.GetBoneTransform(HumanBodyBones.RightUpperArm).position.y - r.y;
                    elbowL += Vector3.Angle(body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position - body.GetBoneTransform(HumanBodyBones.LeftLowerArm).position, l - body.GetBoneTransform(HumanBodyBones.LeftLowerArm).position);
                    elbowR += Vector3.Angle(body.GetBoneTransform(HumanBodyBones.RightUpperArm).position - body.GetBoneTransform(HumanBodyBones.RightLowerArm).position, r - body.GetBoneTransform(HumanBodyBones.RightLowerArm).position);
                    n++;
                }
                Debug.Log("REST " + name + ": hands " + (sideL / n * 100).ToString("F0") + " / " + (sideR / n * 100).ToString("F0") + " cm from the mid-plane, " + (belowL / n * 100).ToString("F0") + " / " + (belowR / n * 100).ToString("F0")
                    + " cm below the shoulders, elbows " + (elbowL / n).ToString("F0") + " / " + (elbowR / n).ToString("F0") + " deg, ahead " + (ahead * 100).ToString("F0") + " cm, head " + drop.ToString("F0") + " deg");
            }
            body.runtimeAnimatorController = original;
            Assert.Pass();
        }
    }
}
#endif
