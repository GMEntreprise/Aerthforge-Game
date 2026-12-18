using System;
using Aetherforge.Character;
using Aetherforge.Domain.Interaction;
using Aetherforge.Session;
using Aetherforge.World;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// The single place where the player's contextual actions are decided: which object is targeted, what can be
    /// done with it, and the life of the action (approach, align, perform, complete or cancel). Every action ends
    /// by giving the controls back, whatever interrupted it.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public const string Actor = PlayerCarrier.Actor;
        private const float InterestRange = 6f;
        private const float ApproachTimeout = 2.2f;

        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerAnimationController _animation;
        [SerializeField] private PlayerCarrier _carrier;
        [SerializeField] private FishingController _fishing;
        [SerializeField] private Transform _viewpoint;
        [SerializeField] private LayerMask _interactableLayers;
        [SerializeField] private LayerMask _obstacleLayers;
        [SerializeField] private float _eyeHeight = 1.2f;

        private readonly Collider[] _hits = new Collider[24];
        private GatherInteraction _gather;

        // A timed action (gathering, drinking), possibly preceded by walking to its spot.
        private IInteractable _active;
        private float _remaining;
        private WaterSpot _approachSpot;
        private float _approachTime;

        // Sitting.
        private Seat _seat;
        private bool _sitting;
        private float _standTime;

        public event Action<IInteractable> TargetChanged;
        public event Action<IInteractable> Started;
        public event Action<IInteractable, InteractionReport> Completed;
        public event Action<InteractionOffer> OfferChanged;
        /// <summary>The player waved: residents nearby may answer.</summary>
        public event Action Greeted;

        public IInteractable Target { get; private set; }
        public InteractionOffer Offer { get; private set; }
        public PlayerCarrier Carrier => _carrier;
        public Seat Seat => _seat;
        public bool IsSeated => _seat != null;

        /// <summary>An interaction is running and holds the player in place.</summary>
        public bool IsGathering => _active != null;
        public bool IsBusy => _active != null || _seat != null || _approachSpot != null || IsFishing;
        public bool IsFishing => _fishing != null && _fishing.IsActive;

        public void Initialize(GatherInteraction gather) => _gather = gather;

        private void OnEnable()
        {
            _input.InteractPressed += OnInteract;
            _input.SecondaryPressed += OnSecondary;
            _input.RotatePressed += OnRotate;
            _input.GreetPressed += OnGreet;
            _input.JumpPressed += OnJump;
        }

        private void OnDisable()
        {
            _input.InteractPressed -= OnInteract;
            _input.SecondaryPressed -= OnSecondary;
            _input.RotatePressed -= OnRotate;
            _input.GreetPressed -= OnGreet;
            _input.JumpPressed -= OnJump;
            if (_seat != null) LeaveSeat();
            if (IsGathering || _approachSpot != null) Cancel();
        }

        private void Update()
        {
            if (_seat != null) UpdateSeat();
            else if (_approachSpot != null) UpdateApproach();
            else if (IsGathering) Continue();
            else if (IsFishing)
            {
                _animation.Interest = null;
                SetTarget(null);
            }
            else
            {
                bool scanning = _input.GameplayEnabled && !_carrier.IsCarrying;
                if (!scanning) _animation.Interest = null;
                SetTarget(scanning ? FindTarget() : null);
                if (_press.IsPending(Time.time) && _input.GameplayEnabled && !_carrier.IsCarrying) _press.TryUse(Time.time, TryStart);
            }
            UpdateOffer();
        }

        /// <summary>Escape during an action: stops it instead of opening the pause menu. True when something was stopped.</summary>
        public bool CancelActivity()
        {
            if (_carrier.Cancel()) return true;
            if (_fishing != null && _fishing.Stop()) return true;
            if (_seat != null)
            {
                Stand();
                return true;
            }
            if (IsGathering || _approachSpot != null)
            {
                Cancel();
                return true;
            }
            return false;
        }

        public void Cancel()
        {
            _approachSpot = null;
            if (_active == null)
            {
                _motor.MovementLocked = false;
                return;
            }
            if (_active is UnityEngine.Object target && !target) _gather.Cancel();
            else _active.Cancel();
            End();
        }

        // ------------------------------------------------------------ input

        private void OnInteract()
        {
            if (IsFishing)
            {
                _fishing.Press();
                return;
            }
            if (_seat != null)
            {
                Stand();
                return;
            }
            if (_carrier.IsCarrying)
            {
                _carrier.TryPlace();
                return;
            }
            // Kept for a moment if the action cannot start on this very frame (3.1: one press of E is enough).
            _press.Press(Time.time);
            _press.TryUse(Time.time, TryStart);
        }

        private readonly Domain.Interaction.PressBuffer _press = new Domain.Interaction.PressBuffer();

        /// <summary>Starts the action on the current target; false when it cannot start yet (the press is then retried).</summary>
        private bool TryStart()
        {
            if (IsBusy || Target == null || !_motor.IsGrounded) return false;
            IInteractable target = Target;
            if (!target.Begin(new InteractionAttempt(_gather, DistanceTo(target), HasLineOfSight(target), transform.position))) return false;
            switch (target)
            {
                case Seat seat:
                    BeginSitting(seat);
                    return true;
                case WorldObject portable:
                    _carrier.TryTake(portable);
                    SetTarget(null);
                    return true;
                case FishingSpot fishing when _fishing != null:
                    _fishing.Begin(fishing);
                    SetTarget(null);
                    return true;
                case WaterSpot spot:
                    if (!GameContext.Current.State.Places.TryReserve(spot.Id, Actor)) return false;
                    _approachSpot = spot;
                    _approachTime = 0f;
                    _motor.MovementLocked = true;
                    SetTarget(null);
                    return true;
            }
            Perform(target);
            return true;
        }

        private void OnSecondary()
        {
            if (IsBusy || _carrier.IsCarrying || !_input.GameplayEnabled) return;
            if (Target is ISecondaryInteractable secondary && secondary.SecondaryPromptKey != null)
            {
                secondary.Secondary(this);
                SetTarget(null);
            }
        }

        private void OnRotate()
        {
            if (_input.GameplayEnabled) _carrier.Rotate();
        }

        private void OnGreet() => PerformGesture(Domain.Activities.Gesture.Wave);

        /// <summary>What the player is busy with, for the gesture rules.</summary>
        public Domain.Activities.PlayerBusy Busy
        {
            get
            {
                var busy = Domain.Activities.PlayerBusy.None;
                if (!_input.GameplayEnabled) busy |= Domain.Activities.PlayerBusy.Menu;
                if (_carrier != null && _carrier.IsCarrying) busy |= Domain.Activities.PlayerBusy.Carrying;
                if (IsFishing) busy |= Domain.Activities.PlayerBusy.Fishing;
                if (IsSeated) busy |= Domain.Activities.PlayerBusy.Seated;
                if (_active != null || _approachSpot != null) busy |= Domain.Activities.PlayerBusy.Interacting;
                if (!_motor.IsGrounded) busy |= Domain.Activities.PlayerBusy.Airborne;
                return busy;
            }
        }

        /// <summary>A social gesture (G, or the wheel). Refused while the hands or the body are taken; the wave also greets.</summary>
        public bool PerformGesture(Domain.Activities.Gesture gesture)
        {
            if (!Domain.Activities.GestureRules.CanStart(gesture, Busy)) return false;
            _animation.PlayGesture(gesture);
            if (gesture == Domain.Activities.Gesture.Wave) Greeted?.Invoke();
            Gestured?.Invoke(gesture);
            return true;
        }

        public event Action<Domain.Activities.Gesture> Gestured;

        private void OnJump()
        {
            if (_seat != null) Stand();
        }

        // ------------------------------------------------------------ timed actions

        private void Perform(IInteractable target)
        {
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
            _animation.BeginGesture(target);
            SetTarget(null);
        }

        /// <summary>Walks to the drinking spot and turns to the water before drinking.</summary>
        private void UpdateApproach()
        {
            WaterSpot spot = _approachSpot;
            if (!spot || !spot.isActiveAndEnabled || !_input.GameplayEnabled)
            {
                ReleaseSpot(spot);
                Cancel();
                return;
            }
            _approachTime += Time.deltaTime;
            Vector3 facing = spot.Water - spot.Stand;
            facing.y = 0f;
            if (_motor.AlignTo(spot.Stand, facing))
            {
                _approachSpot = null;
                Perform(spot);
            }
            else if (_approachTime > ApproachTimeout)
            {
                ReleaseSpot(spot);
                Cancel();
            }
        }

        private void Continue()
        {
            if (!_input.GameplayEnabled || !(_active is Behaviour target) || !target || !target.isActiveAndEnabled)
            {
                Cancel();
                return;
            }
            if (!(_active is WaterSpot)) _motor.FaceTowards(_active.FocusPoint);
            _remaining -= Time.deltaTime;
            _animation.UpdateGesture(_active, 1f - _remaining / _active.Duration);
            if (_remaining > 0f) return;

            IInteractable completed = _active;
            InteractionReport report = completed.Complete();
            End();
            Completed?.Invoke(completed, report);
        }

        private void End()
        {
            if (_active is WaterSpot spot) ReleaseSpot(spot);
            _active = null;
            _motor.MovementLocked = false;
            _animation.EndGesture();
        }

        private static void ReleaseSpot(WaterSpot spot)
        {
            if (spot != null) GameContext.Current.State.Places.Release(spot.Id, Actor);
        }

        // ------------------------------------------------------------ sitting

        private void BeginSitting(Seat seat)
        {
            if (_motor.Crouch > 0.01f || !seat.TryReserve(Actor)) return;
            _seat = seat;
            _sitting = false;
            _approachTime = 0f;
            _motor.MovementLocked = true;
            _motor.JumpLocked = true;
            SetTarget(null);
        }

        private void UpdateSeat()
        {
            if (!_seat || !_seat.isActiveAndEnabled || !_input.GameplayEnabled && !_sitting)
            {
                LeaveSeat();
                return;
            }
            if (_standTime > 0f)
            {
                _standTime -= Time.deltaTime;
                if (_standTime <= 0f) LeaveSeat();
                return;
            }
            if (_sitting) return;
            _approachTime += Time.deltaTime;
            _animation.Interest = _seat.Surface;
            if (_motor.AlignTo(_seat.Approach, _seat.transform.forward))
            {
                _sitting = true;
                _animation.Interest = null;
                _animation.Sit(_seat.Surface);
            }
            else if (_approachTime > ApproachTimeout) LeaveSeat();
        }

        /// <summary>The capsule stays in the aisle while seated, so standing up never needs to move the player through anything.</summary>
        private void Stand()
        {
            if (_seat == null || _standTime > 0f) return;
            if (!_sitting)
            {
                LeaveSeat();
                return;
            }
            _animation.Stand();
            _standTime = 0.85f;
        }

        private void LeaveSeat()
        {
            if (_seat) _seat.Release(Actor);
            else GameContext.Current?.State.Places.ReleaseAll(Actor);
            _seat = null;
            _sitting = false;
            _standTime = 0f;
            _animation.ClearSeat();
            _motor.MovementLocked = false;
            _motor.JumpLocked = _carrier.IsCarrying;
        }

        // ------------------------------------------------------------ targeting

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
                Vector3? face = candidate switch
                {
                    BridgeGuardian guardian => guardian.Face,
                    VillageResident resident => resident.Face,
                    _ => null
                };
                if (distance < nearest && face.HasValue &&
                    Vector3.Dot(transform.forward, Vector3.ProjectOnPlane(face.Value - transform.position, Vector3.up).normalized) > 0.35f &&
                    HasLineOfSight(candidate))
                {
                    nearest = distance;
                    interest = face;
                }
                if (distance > _gather.Range || !HasLineOfSight(candidate)) continue;
                if (candidate is IGroundReach ground && !ground.InReach(transform.position)) continue;
                // What the camera looks at and what the character faces both count: side by side, the one in front wins.
                Vector3 direction = (candidate.FocusPoint - _viewpoint.position).normalized;
                Vector3 flat = Vector3.ProjectOnPlane(candidate.FocusPoint - transform.position, Vector3.up).normalized;
                float alignment = 0.5f * (Vector3.Dot(_viewpoint.forward, direction) + Vector3.Dot(transform.forward, flat));
                float score = TargetScoring.Score(distance, _gather.Range, alignment, candidate == Target);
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

        // ------------------------------------------------------------ offer

        /// <summary>Only what can be done now, with the reason when the main action is refused.</summary>
        private void UpdateOffer()
        {
            InteractionOffer offer;
            if (!_input.GameplayEnabled && _seat == null) offer = InteractionOffer.None;
            else if (_seat != null) offer = _sitting && _standTime <= 0f ? new InteractionOffer("interaction.stand", cancel: null) : InteractionOffer.None;
            else if (IsFishing)
            {
                Domain.Activities.FishingSession session = _fishing.Session;
                string key = session.HasCatchOnLine ? "fishing.collect"
                    : session.Phase == Domain.Activities.FishingPhase.Reeling ? "fishing.reel"
                    : session.Phase == Domain.Activities.FishingPhase.Waiting ? null
                    : session.Phase == Domain.Activities.FishingPhase.Bite ? "fishing.strike"
                    : "fishing.cast";
                offer = new InteractionOffer(key, cancel: "fishing.stop");
            }
            else if (_carrier.IsCarrying)
            {
                PlayerCarrier.Placement place = _carrier.Candidate;
                offer = new InteractionOffer(place.Valid ? "interaction.put_down" : place.RefusalKey ?? "interaction.refused.no_room",
                    rotate: "interaction.rotate", cancel: "interaction.put_back", primaryRefused: !place.Valid);
            }
            else if (IsBusy || Target == null) offer = InteractionOffer.None;
            else
            {
                bool refused = Target is IRefusable refusable && refusable.IsRefused;
                string secondary = Target is ISecondaryInteractable more ? more.SecondaryPromptKey : null;
                offer = new InteractionOffer(Target.PromptKey, secondary, primaryRefused: refused);
            }
            if (offer.Equals(Offer)) return;
            Offer = offer;
            OfferChanged?.Invoke(offer);
        }
    }
}
