using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 2.8.2 character lab: the current body and the realistic MPFB candidate under the same light, at rest and
    /// walking with the game's own animator. Also checks that the candidate's humanoid avatar plays the game's clips.
    /// </summary>
    public sealed class CharacterLabTests
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/Phase0282";

        private static IEnumerator Load()
        {
#if UNITY_EDITOR
            // The lab is not part of the game's scene list: the editor loads it by path.
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Aetherforge/Scenes/Lab/CharacterLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("The character lab only exists in the editor");
#endif
            Shader.SetGlobalVector("_AetherSunDirection", new Vector4(-0.45f, 0.62f, 0.64f, 1f));
            Shader.SetGlobalVector("_AetherMoonDirection", new Vector4(0.45f, 0.35f, -0.64f, 0.02f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCandidatePlaysTheGamesWalkWithItsFeetOnTheGround()
        {
            yield return Load();
            Animator candidate = GameObject.Find("Candidate").GetComponent<Animator>();
            Assert.That(candidate.isHuman && candidate.avatar.isValid, "The MPFB candidate maps to Unity's humanoid");
            candidate.SetFloat("Speed", 1.4f);
            float lowest = float.MaxValue, highest = float.MinValue, handSwing = 0f;
            Vector3 hand0 = candidate.GetBoneTransform(HumanBodyBones.RightHand).position;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                yield return null;
                float foot = Mathf.Min(candidate.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, candidate.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
                lowest = Mathf.Min(lowest, foot);
                highest = Mathf.Max(highest, candidate.GetBoneTransform(HumanBodyBones.Head).position.y);
                handSwing = Mathf.Max(handSwing, Vector3.Distance(hand0, candidate.GetBoneTransform(HumanBodyBones.RightHand).position));
            }
            Assert.That(lowest, Is.InRange(-0.02f, 0.16f), "The planted foot stays at the ground");
            Assert.That(highest, Is.InRange(1.45f, 1.75f), "Base of the skull of an adult of about 1.65 to 1.90 m");
            Assert.That(handSwing, Is.GreaterThan(0.1f), "The arms swing: the walk is really playing");
        }

        [UnityTest, Explicit, Timeout(120000)]
        public IEnumerator Capture()
        {
            yield return Load();
            Directory.CreateDirectory(Folder);
            Camera view = Camera.main;
            yield return new WaitForSeconds(0.6f);
            Shoot(view, "01_candidat_repos");
            Transform head = GameObject.Find("Candidate").GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            view.transform.position = head.position + new Vector3(0.25f, 0.1f, -0.9f);
            view.transform.LookAt(head.position + Vector3.up * 0.09f);
            view.fieldOfView = 26f;
            Shoot(view, "02_candidat_visage");
            GameObject.Find("Candidate").GetComponent<Animator>().SetFloat("Speed", 1.4f);
            view.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -4.6f), Quaternion.Euler(4f, 0f, 0f));
            view.fieldOfView = 30f;
            yield return new WaitForSeconds(0.9f);
            Shoot(view, "03_candidat_marche");
        }

        private static void Shoot(Camera view, string name)
        {
            var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes(Folder + "/" + name + ".png", image.EncodeToPNG());
            RenderTexture.active = null;
            view.targetTexture = null;
            Object.Destroy(image);
            target.Release();
        }
    }
}
