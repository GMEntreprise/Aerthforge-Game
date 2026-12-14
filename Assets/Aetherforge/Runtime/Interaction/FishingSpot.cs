using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Inventory;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>A place on the bank to fish from: where to stand, where the line lands, and what water it is.</summary>
    public sealed class FishingSpot : MonoBehaviour, IInteractable, IRefusable
    {
        public const string Rod = "tool.fishing_rod";

        [SerializeField] private string _placeId;
        [SerializeField] private Waters _water = Waters.Running;
        [SerializeField] private Transform _target;

        public string PlaceId => _placeId;
        public Waters Water => _water;
        public Vector3 Stand => transform.position;
        /// <summary>Where the float lands, on the surface of the water.</summary>
        public Vector3 Target => _target.position;

        private static bool HasRod => GameContext.Current.State.Inventory.QuantityOf(new ItemId(Rod)) > 0;

        public string PromptKey => HasRod ? "interaction.fish" : "interaction.need_rod";
        public bool IsRefused => !HasRod;
        public Vector3 FocusPoint => transform.position + Vector3.up * 0.6f;
        public bool IsAvailable => isActiveAndEnabled;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;

        public bool Begin(InteractionAttempt attempt)
        {
            Vector3 offset = attempt.From - transform.position;
            offset.y = 0f;
            return HasRod && attempt.HasLineOfSight && offset.magnitude < 3f && Vector3.Dot(offset, transform.forward) < 0.4f;
        }

        public InteractionReport Complete() => InteractionReport.Silent;
        public void Cancel() { }
    }
}
