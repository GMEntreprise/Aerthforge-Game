using Aetherforge.Domain.Interaction;
using UnityEngine;

namespace Aetherforge.Interaction
{
    public interface IInteractable
    {
        string PromptKey { get; }
        Vector3 FocusPoint { get; }
        bool IsAvailable { get; }
        float Duration { get; }

        GatherResult Begin(GatherInteraction gather, float distance, bool hasLineOfSight);
        void OnCompleted(GatherResult result);
    }
}
