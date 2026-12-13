using System;
using Aetherforge.Character;
using Aetherforge.Domain.Interaction;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>Finds the most relevant interactable and runs the interaction lifecycle.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerAnimationController _animation;
        [SerializeField] private Transform _viewpoint;
        [SerializeField] private LayerMask _interactableLayers;
        [SerializeField] private LayerMask _obstacleLayers;
        [SerializeField] private float _eyeHeight = 1.2f;

        private readonly Collider[] _hits = new Collider[16];
        private GatherInteraction _gather;
        private IInteractable _active;
        private float _remaining;

        public event Action<IInteractable> TargetChanged;
        public event Action<IInteractable> Started;
        public event Action<IInteractable, GatherResult> Completed;

        public IInteractable Target { get; private set; }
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
            if (IsGathering) ContinueGathering();
            else SetTarget(_input.GameplayEnabled ? FindTarget() : null);
        }

        public void Cancel()
        {
            _gather.Cancel();
            EndGathering();
        }

        private void OnInteract()
        {
            if (IsGathering || Target == null || !_motor.IsGrounded) return;
            IInteractable target = Target;
            if (target.Begin(_gather, DistanceTo(target), HasLineOfSight(target)) != GatherResult.Started) return;
            _active = target;
            _remaining = target.Duration;
            _motor.MovementLocked = true;
            _animation.SetGathering(true);
            SetTarget(null);
            Started?.Invoke(target);
        }

        private void ContinueGathering()
        {
            _motor.FaceTowards(_active.FocusPoint);
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;

            IInteractable completed = _active;
            GatherResult result = _gather.Complete();
            EndGathering();
            completed.OnCompleted(result);
            Completed?.Invoke(completed, result);
        }

        private void EndGathering()
        {
            _active = null;
            _motor.MovementLocked = false;
            _animation.SetGathering(false);
        }

        private IInteractable FindTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _gather.Range + 1f, _hits,
                _interactableLayers, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent(out IInteractable candidate) || !candidate.IsAvailable) continue;
                float distance = DistanceTo(candidate);
                if (distance > _gather.Range || !HasLineOfSight(candidate)) continue;
                Vector3 direction = (candidate.FocusPoint - _viewpoint.position).normalized;
                float score = TargetScoring.Score(distance, _gather.Range, Vector3.Dot(_viewpoint.forward, direction), candidate == Target);
                if (score <= bestScore) continue;
                best = candidate;
                bestScore = score;
            }
            return best;
        }

        private float DistanceTo(IInteractable target)
        {
            Vector3 offset = target.FocusPoint - transform.position;
            offset.y = Mathf.Max(0f, Mathf.Abs(offset.y) - _eyeHeight);
            return offset.magnitude;
        }

        private bool HasLineOfSight(IInteractable target) =>
            !Physics.Linecast(transform.position + Vector3.up * _eyeHeight, target.FocusPoint, _obstacleLayers, QueryTriggerInteraction.Ignore);

        private void SetTarget(IInteractable target)
        {
            if (target == Target) return;
            Target = target;
            TargetChanged?.Invoke(target);
        }
    }
}
