using Aetherforge.Domain.Life;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// The wood box by the inn's hearth (phase 1.4C): the branches carried are tied into a bundle and handed to the
    /// kitchen's stock, once; a bundle never counts twice and never stays in the arms at the same time.
    /// </summary>
    public sealed class WoodDelivery : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _place = "inn";
        [SerializeField] private Transform _focus;

        private static TownLife Life => GameContext.Current.State.Life;

        public string PromptKey => "interaction.deliver_wood";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => Life.Firewood.HeldBy(BranchPickup.Player) > 0;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.Use;

        public bool Begin(InteractionAttempt attempt) => attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;

        public InteractionReport Complete()
        {
            string bundle = Life.Firewood.Bundle(BranchPickup.Player);
            int delivered = Life.Firewood.Deliver(BranchPickup.Player, bundle, Life.Kitchens, _place);
            return delivered > 0 ? new InteractionReport(true, "interaction.delivered_wood") : new InteractionReport(false, "interaction.failed");
        }

        public void Cancel() { }
    }
}
