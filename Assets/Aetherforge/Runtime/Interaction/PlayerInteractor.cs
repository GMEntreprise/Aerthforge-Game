using System;
using Aetherforge.Character;
using Aetherforge.Domain.Interaction;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>Finds the most relevant interactable and runs the interaction lifecycle.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        private const float InterestRange = 6f;

        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerAnimationController _animation;
        [SerializeField] private Transform _viewpoint;
        [SerializeField] private LayerMask _interactableLayers;
        [SerializeField] private LayerMask _obstacleLayers;
        [SerializeField] private float _eyeHeight = 1.2f;

        private readonly Collider[] _hits = new Collider[24];
        private GatherInteraction _gather;
        private IInteractable _active;
        private float _remaining;

        public event Action<IInteractable> TargetChanged;
        public event Action<IInteractable> Started;
        public event Action<IInteractable, InteractionReport> Completed;

        public IInteractable Target { get; private set; }

        /// <summary>An interaction is running and holds the player in place.</summary>
        public bool IsGathering => _active != null;

        public void Initialize(GatherInteraction gather) => _gather = gather;

        private void OnEnable() => _input.InteractPressed += OnInteract;

        private void OnDisable()
        {
            _input.InteractPressed -= OnInteract;
            if (IsGathering) Cancel();
        }

        private void Update()
        {
            if (IsGathering) Continue();
            else SetTarget(_input.GameplayEnabled ? FindTarget() : null);
        }

        public void Cancel()
        {
            _active.Cancel();
            End();
        }

        private void OnInteract()
        {
            if (IsGathering || Target == null || !_motor.IsGrounded) return;
            IInteractable target = Target;
            if (!target.Begin(new InteractionAttempt(_gather, DistanceTo(target), HasLineOfSight(target), transform.position))) return;
            if (target.Gesture == InteractionGesture.Use) _animation.PlayUse();
            Started?.Invoke(target);
            if (target.Duration <= 0f)
            {
                Completed?.Invoke(target, target.Complete());
                return;
            }
            _active = target;
            _remaining = target.Duration;
            _motor.MovementLocked = true;
            _animation.SetGathering(target.Gesture == InteractionGesture.Gather);
            SetTarget(null);
        }

        private void Continue()
        {
            _motor.FaceTowards(_active.FocusPoint);
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;

            IInteractable completed = _active;
            InteractionReport report = completed.Complete();
            End();
            Completed?.Invoke(completed, report);
        }

        private void End()
        {
            _active = null;
            _motor.MovementLocked = false;
            _animation.SetGathering(false);
        }

        private IInteractable FindTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, InterestRange, _hits, _interactableLayers, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestScore = float.NegativeInfinity, nearest = InterestRange;
            Vector3? interest = null;
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent(out IInteractable candidate) || !candidate.IsAvailable) continue;
                float distance = DistanceTo(candidate);
                if (distance < nearest)
                {
                    nearest = distance;
                    interest = candidate.FocusPoint;
                }
                if (distance > _gather.Range || !HasLineOfSight(candidate)) continue;
                Vector3 direction = (candidate.FocusPoint - _viewpoint.position).normalized;
                float score = TargetScoring.Score(distance, _gather.Range, Vector3.Dot(_viewpoint.forward, direction), candidate == Target);
                if (score <= bestScore) continue;
                best = candidate;
                bestScore = score;
            }
            _animation.Interest = interest;
            return best;
        }

        private float DistanceTo(IInteractable target)
        {
            Vector3 offset = target.FocusPoint - transform.position;
            offset.y = Mathf.Max(0f, Mathf.Abs(offset.y) - _eyeHeight);
            return offset.magnitude;
        }

        /// <summary>A door or a villager does not hide itself.</summary>
        private bool HasLineOfSight(IInteractable target) =>
            !Physics.Linecast(transform.position + Vector3.up * _eyeHeight, target.FocusPoint, out RaycastHit hit, _obstacleLayers, QueryTriggerInteraction.Ignore)
            || hit.collider.GetComponentInParent<IInteractable>() == target;

        private void SetTarget(IInteractable target)
        {
            if (target == Target) return;
            Target = target;
            TargetChanged?.Invoke(target);
        }
    }
}
