using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>A rod left by the jetty for anyone who wants to fish. Taken once; the fact is saved.</summary>
    public sealed class RodRack : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _id = "rack.bridge";
        [SerializeField] private GameObject _rod;

        private static GameContext Game => GameContext.Current;
        private bool Taken => Game.State.World.Has(WorldFact.Collected, _id);

        public string PromptKey => "interaction.take_rod";
        public Vector3 FocusPoint => transform.position + Vector3.up * 0.8f;
        public bool IsAvailable => !Taken && isActiveAndEnabled;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.Use;

        private void Start() => _rod.SetActive(!Taken);

        public bool Begin(InteractionAttempt attempt) => IsAvailable && attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;

        /// <summary>The rod goes to the bag first; only then is the rack emptied. A full bag leaves it where it is.</summary>
        public InteractionReport Complete()
        {
            var rod = new ItemId(FishingSpot.Rod);
            if (Game.State.Inventory.Add(rod, 1) != InventoryResult.Success) return new InteractionReport(false, "inventory.full");
            Game.State.World.Set(WorldFact.Collected, _id);
            _rod.SetActive(false);
            return new InteractionReport(true, null, new ItemAmount(rod, 1));
        }

        public void Cancel() { }
    }
}
