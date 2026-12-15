using System.Collections;
using System.Linq;
using Aetherforge.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 2.8.3C.3: the player is the realistic Aubin in the game itself, facing where he walks.</summary>
    public sealed class RealisticPlayerTests : BrumevalSession
    {
        private CharacterView View3D => Motor.GetComponentInChildren<CharacterView>();

        [UnityTest, Timeout(90000)]
        public IEnumerator ThePlayerIsTheRealisticAubinFacingWhereHeWalks()
        {
            Assert.That(View3D.IsRealistic, "The player wears the realistic Aubin");
            CharacterBody body = View3D.Body;
            Assert.That(body.name, Is.EqualTo("Realistic"));
            float top = body.Parts.Max(p => p.bounds.max.y) - Motor.transform.position.y;
            Assert.That(top, Is.InRange(1.75f, 1.92f), "About 1.83 m tall in the game");
            yield return Hold(1.2f, Keys.wKey);
            Animator animator = body.Animator;
            Vector3 face = animator.GetBoneTransform(HumanBodyBones.Head).forward, hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 toes = (animator.GetBoneTransform(HumanBodyBones.LeftToes).position + animator.GetBoneTransform(HumanBodyBones.RightToes).position) / 2f - animator.GetBoneTransform(HumanBodyBones.LeftFoot).position * 0.5f - animator.GetBoneTransform(HumanBodyBones.RightFoot).position * 0.5f;
            float facing = Vector3.Angle(Vector3.ProjectOnPlane(toes, Vector3.up), Vector3.ProjectOnPlane(Motor.transform.forward, Vector3.up));
            Debug.Log("REALISTIC top " + top + " facing " + facing + " hips " + (hips.y - Motor.transform.position.y));
            Assert.That(facing, Is.LessThan(45f), "His feet point where he walks (" + facing.ToString("F0") + "°)");
        }
    }
}
