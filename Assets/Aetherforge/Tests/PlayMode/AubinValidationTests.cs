using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Aubin V2 validation (phase 2.8.3C), before it replaces the player body: the prefab stands in the character lab
    /// and plays every motion of the game's animator. Each motion is checked for a believable body (feet at the
    /// ground, joints that bend the right way, nothing stretched or lost) and photographed for review.
    /// </summary>
    public sealed class AubinValidationTests
    {
        private static string Folder => Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/AubinV2";

        private static IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Aetherforge/Scenes/Lab/CharacterLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("The character lab only exists in the editor");
#endif
            Shader.SetGlobalVector("_AetherSunDirection", new Vector4(-0.45f, 0.62f, 0.64f, 1f));
            Shader.SetGlobalVector("_AetherMoonDirection", new Vector4(0.45f, 0.35f, -0.64f, 0.02f));
            yield return null;
        }

        /// <summary>Both candidates: the modular MPFB build and the studio's Tripo generation on the same skeleton.</summary>
        private static readonly string[] Candidates = { "Aubin_V2", "Aubin_Tripo" };

        private static Animator Find(string name)
        {
            GameObject found = GameObject.Find(name);
            if (found == null) Assert.Ignore(name + " is not built in the lab (its source model is missing)");
            return found.GetComponent<Animator>();
        }

        /// <summary>A motion of the game: how to start it on the animator, and where its hips may be.</summary>
        private sealed class Motion
        {
            public string Name;
            public Action<Animator> Start;
            public float LowHips = 0.75f, HighHips = 1.15f;
            public bool FeetDown = true;
        }

        private static readonly Motion[] Motions =
        {
            new Motion { Name = "01_repos", Start = a => { } },
            new Motion { Name = "02_marche", Start = a => a.SetFloat("Speed", 1.4f) },
            new Motion { Name = "03_course", Start = a => a.SetFloat("Speed", 4.2f) },
            new Motion { Name = "04_accroupi", Start = a => a.SetFloat("Crouch", 1f), LowHips = 0.4f, HighHips = 0.85f },
            new Motion { Name = "05_assis", Start = a => a.Play("Seated", 0), LowHips = 0.25f, HighHips = 0.75f, FeetDown = false },
            new Motion { Name = "06_boire", Start = a => a.SetBool("Drinking", true), LowHips = 0.2f, HighHips = 0.8f, FeetDown = false },
            new Motion { Name = "07_salut", Start = a => a.SetTrigger("Greet") },
            new Motion { Name = "08_cueillette", Start = a => a.SetBool("Gathering", true), LowHips = 0.3f, HighHips = 1.15f, FeetDown = false },
            new Motion { Name = "09_conversation", Start = a => a.SetBool("Talking", true) },
        };

        private static void Reset(Animator a)
        {
            a.SetFloat("Speed", 0f);
            a.SetFloat("Crouch", 0f);
            foreach (string flag in new[] { "Drinking", "Gathering", "Talking" }) a.SetBool(flag, false);
            a.Play("Locomotion", 0);
        }

        private static float PosedTop(SkinnedMeshRenderer part)
        {
            var baked = new Mesh();
            part.BakeMesh(baked, true);
            float top = float.MinValue;
            foreach (Vector3 v in baked.vertices) top = Mathf.Max(top, part.transform.TransformPoint(v).y);
            UnityEngine.Object.Destroy(baked);
            return top;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AubinIsAHumanoidOf183cmWithHisFeetOnTheGround([ValueSource(nameof(Candidates))] string name)
        {
            yield return Load();
            Animator aubin = Find(name);
            Assert.That(aubin.isHuman && aubin.avatar.isValid, name + " maps to Unity's humanoid");
            yield return new WaitForSeconds(1f);
            // V2's separate pieces keep generous skinned bounds: its height is read on the hair; Tripo is one body.
            // The posed body itself (17/12): its skinned vertices in the rest clip, not the renderer's bounds, which keep the
            // margin of the bind pose (the V3 body read 1.96 m by its bounds and stands 1.80 m).
            SkinnedMeshRenderer[] parts = aubin.GetComponentsInChildren<SkinnedMeshRenderer>();
            float top = (parts.Any(r => r.name.Contains("short02")) ? parts.Where(r => r.name.Contains("short02")) : parts).Max(PosedTop);
            Debug.Log("AUBIN " + name + " top " + top);
            Assert.That(top, Is.InRange(1.78f, 1.9f), "About 1.83 m standing, hair included");
            float foot = Mathf.Min(aubin.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, aubin.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
            Assert.That(foot, Is.InRange(0.03f, 0.16f), "Ankles just above the ground at rest");
            if (name != "Aubin_V2") yield break;   // the Tripo body is one fused mesh
            foreach (string piece in new[] { "tunic_skirt", "hood", "scarf", "belt", "pouch", "wrist_wrap_l", "wrist_wrap_r", "sweater", "pants", "boots" })
                Assert.That(aubin.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name.Contains(piece)), "Separate garment: " + piece);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EveryGameMotionKeepsABelievableBody([ValueSource(nameof(Candidates))] string name)
        {
            yield return Load();
            Animator aubin = Find(name);
            var problems = new List<string>();
            foreach (Motion motion in Motions)
            {
                Reset(aubin);
                yield return new WaitForSeconds(0.4f);
                motion.Start(aubin);
                float lowFoot = float.MaxValue, hipsLow = float.MaxValue, hipsHigh = float.MinValue, worstKnee = 180f, worstElbow = 180f;
                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                {
                    yield return null;
                    if (t < 0.8f) continue;
                    Vector3 hips = aubin.GetBoneTransform(HumanBodyBones.Hips).position;
                    hipsLow = Mathf.Min(hipsLow, hips.y);
                    hipsHigh = Mathf.Max(hipsHigh, hips.y);
                    lowFoot = Mathf.Min(lowFoot, Lowest(aubin));
                    worstKnee = Mathf.Min(worstKnee, Joint(aubin, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), Joint(aubin, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot));
                    worstElbow = Mathf.Min(worstElbow, Joint(aubin, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), Joint(aubin, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand));
                    if (aubin.GetComponentsInChildren<Transform>().Any(b => float.IsNaN(b.position.x))) problems.Add(motion.Name + ": a bone was lost (NaN)");
                }
                Debug.Log("AUBIN " + name + " " + motion.Name + " hips " + hipsLow.ToString("F2") + "-" + hipsHigh.ToString("F2") + " foot " + lowFoot.ToString("F2") + " knee " + worstKnee.ToString("F0") + " elbow " + worstElbow.ToString("F0"));
                if (hipsLow < motion.LowHips || hipsHigh > motion.HighHips) problems.Add(motion.Name + ": hips at " + hipsLow.ToString("F2") + "-" + hipsHigh.ToString("F2") + " m");
                // The lab has no foot placement (in game BodyPlacement plants the feet): the run's toe-off dips the
                // ball of the foot 5 cm under, measured; beyond 6 cm the retarget itself would be wrong.
                if (motion.FeetDown && (lowFoot < -0.06f || lowFoot > 0.18f)) problems.Add(motion.Name + ": lowest point of the feet at " + lowFoot.ToString("F2") + " m");
                if (worstKnee < 25f) problems.Add(motion.Name + ": a knee folded to " + worstKnee.ToString("F0") + "°");
                if (worstElbow < 25f) problems.Add(motion.Name + ": an elbow folded to " + worstElbow.ToString("F0") + "°");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>The lowest point of the feet: ankle or ball of the foot (crouching lifts the heels).</summary>
        private static float Lowest(Animator a) => new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }
            .Select(a.GetBoneTransform).Where(b => b != null).Min(b => b.position.y);

        /// <summary>Inner angle of a limb at its middle joint: 180° straight.</summary>
        private static float Joint(Animator a, HumanBodyBones upper, HumanBodyBones middle, HumanBodyBones lower)
        {
            Vector3 m = a.GetBoneTransform(middle).position;
            return Vector3.Angle(a.GetBoneTransform(upper).position - m, a.GetBoneTransform(lower).position - m);
        }

        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator Capture([ValueSource(nameof(Candidates))] string name)
        {
            yield return Load();
            string folder = name == "Aubin_V2" ? Folder : Folder + "/Tripo";
            Directory.CreateDirectory(folder);
            Animator aubin = Find(name);
            GameObject.Find("Candidate").SetActive(false);
            foreach (string other in Candidates.Where(c => c != name)) GameObject.Find(other)?.SetActive(false);
            Camera view = Camera.main;
            view.fieldOfView = 28f;
            Vector3 centre = aubin.transform.position;
            yield return new WaitForSeconds(0.8f);
            foreach ((string shot, Vector3 offset) in new[] { ("00_face", new Vector3(0f, 1.05f, 4.4f)), ("00_dos", new Vector3(0f, 1.05f, -4.4f)), ("00_profil", new Vector3(4.4f, 1.05f, 0f)) })
            {
                view.transform.position = centre + offset;
                view.transform.LookAt(centre + Vector3.up * 0.95f);
                Shoot(view, folder, shot);
            }
            Transform head = aubin.GetBoneTransform(HumanBodyBones.Head);
            view.fieldOfView = 24f;
            // Aubin V2 faces +Z, the game's forward.
            view.transform.position = head.position + new Vector3(0.3f, 0.06f, 0.95f);
            view.transform.LookAt(head.position + Vector3.up * 0.07f);
            Shoot(view, folder, "00_portrait");
            view.fieldOfView = 30f;
            foreach (Motion motion in Motions)
            {
                Reset(aubin);
                yield return new WaitForSeconds(0.4f);
                motion.Start(aubin);
                yield return new WaitForSeconds(1.4f);
                view.transform.position = centre + new Vector3(-2.4f, 1.2f, 3.6f);
                view.transform.LookAt(aubin.GetBoneTransform(HumanBodyBones.Hips).position + Vector3.up * 0.1f);
                Shoot(view, folder, motion.Name);
            }
        }

        private static void Shoot(Camera view, string folder, string name)
        {
            var target = new RenderTexture(1200, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1200, 1200, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1200, 1200), 0, 0);
            File.WriteAllBytes(folder + "/" + name + ".png", image.EncodeToPNG());
            RenderTexture.active = null;
            view.targetTexture = null;
            UnityEngine.Object.Destroy(image);
            target.Release();
        }
    }
}
