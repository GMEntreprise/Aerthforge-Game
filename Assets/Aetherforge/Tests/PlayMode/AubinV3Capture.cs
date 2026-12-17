using System.Collections;
using Aetherforge.Domain.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Aubin V3 (the user's rigged Tripo model, 17/12) with his Mixamo clips: rest, walk, run, crouch, swimming and the
    /// sword-and-shield guard, front, back and side, to check the retargeting (feet on the ground, arms clear of the body).
    /// </summary>
    [Explicit]
    public sealed class AubinV3Capture : BrumevalSession
    {
        private static string Folder => System.Environment.GetEnvironmentVariable("AETHERFORGE_VISUAL_QA_FOLDER") ?? "Documentation/VisualQA/AubinV3";

        [UnityTest, Timeout(400000)]
        public IEnumerator Capture()
        {
            var camera = new Photographer(Hud.GetComponent<UIDocument>(), Camera.main, Folder);
            WorldClock clock = Context.State.Clock;
            clock.Paused = true;
            Context.State.Weather.Paused = true;
            Context.State.Weather.Set(Weather.Clear);
            clock.MinuteOfDay = 11.5f * 60f;
            Hud.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            yield return StandAt(0f, -9.5f, 0f);
            foreach ((float yaw, string name) in new[] { (180f, "01_repos_face"), (0f, "02_repos_dos"), (90f, "03_repos_profil") })
            {
                Look(yaw, 8f);
                MoveZoom(4);
                yield return Seconds(1.2f);
                yield return camera.Shoot(name);
            }
            Look(90f, 8f);
            Press(Keys.dKey);
            yield return Seconds(1.2f);
            yield return camera.Shoot("04_marche_profil");
            Press(Keys.leftShiftKey);
            yield return Seconds(1f);
            yield return camera.Shoot("05_course_profil");
            Release(Keys.leftShiftKey);
            Release(Keys.dKey);
            yield return StandAt(0f, -9.5f, 0f);
            Look(90f, 8f);
            Press(Keys.leftCtrlKey);
            yield return Seconds(1f);
            yield return camera.Shoot("06_accroupi");
            Release(Keys.leftCtrlKey);
            yield return Seconds(0.8f);

            Animator body = Motor.GetComponentInChildren<Character.CharacterView>().Body.Animator;
            body.SetBool("Combat", true);
            Look(150f, 8f);
            yield return Seconds(1.2f);
            yield return camera.Shoot("07_garde_epee_bouclier");
            body.SetTrigger("Attack");
            yield return Seconds(0.45f);
            yield return camera.Shoot("08_coup_epee");
            body.SetBool("Combat", false);
            yield return Seconds(1f);

            float pool = 0f;
            Vector3 deepest = Vector3.zero;
            for (float x = -26f; x <= -15f; x += 0.5f)
                for (float z = 24f; z <= 33f; z += 0.5f)
                {
                    float h = Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, z)) + Terrain.activeTerrain.transform.position.y;
                    if (h < pool)
                    {
                        pool = h;
                        deepest = new Vector3(x, h, z);
                    }
                }
            Motor.Teleport(new Vector3(deepest.x, -1.7f, deepest.z));
            Look(90f, 15f);
            yield return Seconds(2.5f);
            yield return camera.Shoot("09_nage_surplace");
            Press(Keys.wKey);
            yield return Seconds(1.2f);
            yield return camera.Shoot("10_nage");
            Release(Keys.wKey);
        }
    }
}
