using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Interaction
{
    public enum InteractionGesture { None, Gather, Use, Drink, DrinkStanding }

    /// <summary>What an object may rely on when the player reaches for it.</summary>
    /// <summary>
    /// A thing picked up from the ground is within reach of the hands, not of the general interaction range
    /// (3.1: branches were taken from 2 m away, or from the top of a bank).
    /// </summary>
    public interface IGroundReach
    {
        bool InReach(Vector3 feet);
    }

    public readonly struct InteractionAttempt
    {
        public readonly GatherInteraction Gather;
        public readonly float Distance;
        public readonly bool HasLineOfSight;
        public readonly Vector3 From;

        public InteractionAttempt(GatherInteraction gather, float distance, bool hasLineOfSight, Vector3 from)
        {
            Gather = gather;
            Distance = distance;
            HasLineOfSight = hasLineOfSight;
            From = from;
        }
    }

    /// <summary>Outcome shown to the player. An empty report needs no message.</summary>
    public readonly struct InteractionReport
    {
        public static readonly InteractionReport Silent = new InteractionReport(true, null);

        public readonly bool Success;
        public readonly string MessageKey;
        public readonly ItemAmount[] Gained;

        public InteractionReport(bool success, string messageKey, params ItemAmount[] gained)
        {
            Success = success;
            MessageKey = messageKey;
            Gained = gained;
        }
    }

    public interface IInteractable
    {
        string PromptKey { get; }
        Vector3 FocusPoint { get; }
        bool IsAvailable { get; }
        /// <summary>Zero for an immediate effect; otherwise the player stays busy for that long.</summary>
        float Duration { get; }
        InteractionGesture Gesture { get; }

        bool Begin(InteractionAttempt attempt);
        InteractionReport Complete();
        void Cancel();
    }
}
