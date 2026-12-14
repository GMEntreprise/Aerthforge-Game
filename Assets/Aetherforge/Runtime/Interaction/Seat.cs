using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// One place on a bench, a chair, a stool or the fountain rim. Who sits there is held by
    /// the shared reservations of the game state, under a stable identifier, shared by the player and the residents.
    /// </summary>
    public sealed class Seat : MonoBehaviour, IInteractable, ISecondaryInteractable, IRefusable
    {
        [SerializeField] private string _id;
        /// <summary>From the seat to where the feet stand: shorter on a high stone rim with a step below.</summary>
        [SerializeField] private float _approachDistance = 0.77f;
        [SerializeField] private LayerMask _solid = 1;

        private WorldObject _chair;
        private bool _searched;

        public string Id => _id;
        private static Reservations Places => GameContext.Current.State.Places;

        public bool IsFree => Places.IsFree(_id);
        public string Occupant => Places.OwnerOf(_id);
        /// <summary>The top of the seat, where the pelvis rests.</summary>
        public Vector3 Surface => transform.position;
        /// <summary>Just above the seat: looking at it is never blocked by the seat itself.</summary>
        public Vector3 FocusPoint => transform.position + Vector3.up * 0.2f;
        /// <summary>Where the feet are while seated, and where the body stands again.</summary>
        public Vector3 Approach => Surface + transform.forward * _approachDistance;

        /// <summary>A movable chair this seat belongs to, if any.</summary>
        public WorldObject Chair
        {
            get
            {
                if (_searched) return _chair;
                _searched = true;
                WorldObject owner = GetComponentInParent<WorldObject>();
                _chair = owner != null && owner.Kind == ObjectKind.Movable ? owner : null;
                return _chair;
            }
        }

        // An occupied place stays visible to the player, so that the refusal is explained.
        public bool IsAvailable => isActiveAndEnabled && (Chair == null || !Chair.IsCarried);
        public bool IsRefused => !IsFree || !ApproachIsClear();
        public string PromptKey => !IsFree ? "interaction.seat_taken" : !ApproachIsClear() ? "interaction.blocked" : "interaction.sit";
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;

        public string SecondaryPromptKey => Chair != null && IsFree ? "interaction.move_chair" : null;
        public void Secondary(PlayerInteractor player) => player.Carrier.TryTake(Chair);

        public bool Begin(InteractionAttempt attempt) => IsFree && attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range
            && Vector3.Dot(attempt.From - Surface, transform.forward) > 0.2f && ApproachIsClear();

        public InteractionReport Complete() => InteractionReport.Silent;
        public void Cancel() { }

        private static readonly Collider[] Hits = new Collider[8];

        /// <summary>A standing body fits in front of the seat, on the real ground: no wall, other furniture or person there.</summary>
        public bool ApproachIsClear() => ApproachObstacle() == null;

        /// <summary>What stands where the feet would go; null when the way is free. Its own bench or chair does not count.</summary>
        public string ApproachObstacle()
        {
            Vector3 feet = Approach;
            if (Physics.Raycast(feet + Vector3.up * 0.6f, Vector3.down, out RaycastHit ground, 1.6f, _solid, QueryTriggerInteraction.Ignore)) feet = ground.point;
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.55f, feet + Vector3.up * 1.5f, 0.24f, Hits, _solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = Hits[i].transform;
                if (Hits[i] is TerrainCollider || transform.IsChildOf(hit) || Chair != null && hit.IsChildOf(Chair.transform)) continue;
                return Hits[i].name;
            }
            return null;
        }

        public bool TryReserve(string actor) => isActiveAndEnabled && Places.TryReserve(_id, actor);
        public void Release(string actor) => Places.Release(_id, actor);

        private void OnDisable()
        {
            // A seat that disappears never keeps anyone attached to it.
            if (GameContext.Current != null && Occupant != null) Places.Release(_id, Occupant);
        }
    }
}
