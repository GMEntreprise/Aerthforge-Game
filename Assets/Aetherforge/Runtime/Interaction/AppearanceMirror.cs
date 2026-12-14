using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>A physical entrance to the wardrobe shared with the character screen.</summary>
    public sealed class AppearanceMirror : MonoBehaviour, IInteractable
    {
        public string PromptKey => "interaction.mirror";
        public Vector3 FocusPoint => transform.position;
        public bool IsAvailable => true;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.Use;
        public bool Begin(InteractionAttempt attempt) => attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;
        public InteractionReport Complete() => InteractionReport.Silent;
        public void Cancel() { }
    }
}
