using System.Collections;
using Aetherforge.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 17/12: the title menu showed the old modular character instead of Aubin. The menu's preview (and the book's)
    /// shows the realistic Aubin the player plays; the creator alone keeps the modular body, which it dresses.
    /// </summary>
    public sealed class PreviewAubinTests : TitleSession
    {
        /// <summary>Angle between where the shown body faces (its toes) and the way to the preview's camera.</summary>
        private float FacingAwayFromCamera()
        {
            Animator animator = Title.Stage.View.Body.Animator;
            Vector3 feet = (animator.GetBoneTransform(HumanBodyBones.LeftFoot).position + animator.GetBoneTransform(HumanBodyBones.RightFoot).position) / 2f;
            Vector3 toes = (animator.GetBoneTransform(HumanBodyBones.LeftToes).position + animator.GetBoneTransform(HumanBodyBones.RightToes).position) / 2f;
            Vector3 toCamera = Title.Stage.Lens.transform.position - feet;
            return Vector3.Angle(Vector3.ProjectOnPlane(toes - feet, Vector3.up), Vector3.ProjectOnPlane(toCamera, Vector3.up));
        }

        [UnityTest]
        public IEnumerator TheMenuAndTheCreatorShowAubinFromTheFront()
        {
            // 17/12: the menu and the creator showed Aubin's back (the old capture of 13/12 showed the front).
            yield return Seconds(0.5f);
            float menu = FacingAwayFromCamera();
            Title.Creator.Open(Session.GameContext.DefaultName, Context.Assets.Characters.Schema.Default, null);
            yield return Seconds(0.5f);
            float creator = FacingAwayFromCamera();
            Debug.Log("PREVIEW facing: menu " + menu.ToString("F0") + " deg, creator " + creator.ToString("F0") + " deg from the camera");
            Assert.That(menu, Is.LessThan(35f), "The menu shows his front");
            Assert.That(creator, Is.LessThan(35f), "The creator shows his front");
        }

        [UnityTest]
        public IEnumerator TheMenuAndTheCreatorShowTheSameRealisticAubin()
        {
            // One Aubin everywhere (17/12): the creator showed the old hooded body while the menu showed the new one.
            Assert.That(Title.Stage.View.IsRealistic, "The menu's preview shows the realistic Aubin");
            Title.Creator.Open(Session.GameContext.DefaultName, Context.Assets.Characters.Schema.Default, null);
            yield return Seconds(0.3f);
            Assert.That(Title.Stage.View.IsRealistic, "The creator shows the same realistic Aubin");
            // His body is one piece for now: the options that cannot change it say so instead of doing nothing.
            Title.Creator.ShowCategory(Domain.Character.AppearanceCategory.Hair);
            yield return null;
            Assert.That(Title.Creator.Root.Q("realistic-note"), Is.Not.Null, "The hair options explain why they are not available yet");
        }
    }
}
