using Aetherforge.Domain.Life;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// A branch that can be gathered at the ford (phase 1.4C), apart from the decorative twigs. Its identity, its
    /// holder and its regrowth belong to the shared <see cref="Firewood"/>: the branch leaves the ground only once the
    /// arms accept it, and a reload never brings back one already taken.
    /// </summary>
    public sealed class BranchPickup : MonoBehaviour, IInteractable, IGroundReach
    {
        public const string Player = "player";

        [SerializeField] private string _id;
        [SerializeField] private BranchSize _size;
        [SerializeField] private Transform _focus;
        [SerializeField] private GameObject _visual;

        private static Firewood Wood => GameContext.Current.State.Life.Firewood;

        public string Id => _id;
        public string PromptKey => "interaction.take_branch";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => Wood.IsOnGround(_id);
        public float Duration => 0.9f;
        public InteractionGesture Gesture => InteractionGesture.Gather;

        private void Start()
        {
            Wood.Register(_id, _size);
            Wood.Changed += OnChanged;
            OnChanged(_id);
        }

        private void OnDestroy()
        {
            if (GameContext.Current != null) Wood.Changed -= OnChanged;
        }

        private void OnChanged(string id)
        {
            if (id == _id) _visual.SetActive(Wood.IsOnGround(_id));
        }

        /// <summary>Reserved during the approach: nobody else takes it from under the hand.</summary>
        public bool Begin(InteractionAttempt attempt) =>
            attempt.HasLineOfSight && InReach(attempt.From) && Wood.Reserve(_id, Player);

        /// <summary>Stooping range: 1.3 m from the feet, and no more than 0.8 m above or below them.</summary>
        public const float Reach = 1.3f, Drop = 0.8f;

        public bool InReach(Vector3 feet)
        {
            Vector3 offset = FocusPoint - feet;
            return Mathf.Abs(offset.y) <= Drop && new Vector2(offset.x, offset.z).magnitude <= Reach;
        }

        public InteractionReport Complete()
        {
            TakeWood result = Wood.Take(_id, Player);
            if (result == TakeWood.Taken) return new InteractionReport(true, "interaction.took_branch");
            Cancel();
            return new InteractionReport(false, result == TakeWood.Full ? "interaction.arms_full" : "interaction.failed");
        }

        public void Cancel() => GameContext.Current.State.Life.Places.Release(_id, Player);
    }
}
