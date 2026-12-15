using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Mirrors authoritative movement state into the visible body. Computes no gameplay value.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed"), Crouch = Animator.StringToHash("Crouch"), CycleRate = Animator.StringToHash("CycleRate"),
            Grounded = Animator.StringToHash("Grounded"), VerticalVelocity = Animator.StringToHash("VerticalVelocity"), Jump = Animator.StringToHash("Jump"),
            Gathering = Animator.StringToHash("Gathering"), Use = Animator.StringToHash("Use"), Fidget = Animator.StringToHash("Fidget"), Drinking = Animator.StringToHash("Drinking"),
            GripLeft = Animator.StringToHash("GripLeft"), GripRight = Animator.StringToHash("GripRight");

        [SerializeField] private CharacterView _view;
        [SerializeField] private Transform _pivot;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField, Range(0f, 0.3f)] private float _speedDamping = 0.08f;
        [SerializeField] private float _leanPerDegree = 0.022f;
        [SerializeField] private float _maxLean = 7f;
        [SerializeField] private Vector2 _fidgetInterval = new Vector2(14f, 26f);

        private Vector3? _seat;
        private Vector3 _seatOffset;
        private BodyPlacement _placement;

        public void Sit(Vector3 seat)
        {
            _seat = seat;
            Animator.CrossFadeInFixedTime("Sit down", 0.15f, 0);
        }

        public void Stand()
        {
            _seat = null;
            Animator.CrossFadeInFixedTime("Stand up", 0.12f, 0);
        }

        public void ClearSeat()
        {
            if (_seat.HasValue && _view.Body) Animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            _seat = null;
            _pivot.localPosition -= _seatOffset;
            _seatOffset = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (!_seat.HasValue && _seatOffset == Vector3.zero) return;
            Vector3 goal = Vector3.zero;
            if (_seat.HasValue)
            {
                // The imported humanoid hips are at the rig origin. The leg sockets locate the pelvis.
                Vector3 left = Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
                Vector3 right = Animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
                Vector3 pelvis = (left + right) * 0.5f;
                goal = _seatOffset + _pivot.parent.InverseTransformVector(_seat.Value + Vector3.up * 0.11f - pelvis);
            }
            Vector3 next = Vector3.MoveTowards(_seatOffset, goal, Time.deltaTime * 1.8f);
            _pivot.localPosition += next - _seatOffset;
            _seatOffset = next;
        }
        private Vector3 _previousVelocity;
        private float _lean, _pitch, _effort, _idleFor, _nextFidget = 18f, _hop;

        public CharacterView View => _view;
        public BodyPlacement Placement => _placement;

        /// <summary>World point the head turns to, or null. Set by whoever finds something interesting.</summary>
        public Vector3? Interest { get; set; }
        public Vector3? FishingGaze { get; set; }

        private Animator Animator => _view.Body.Animator;

        private void OnEnable()
        {
            _view.BodyChanged += OnBodyChanged;
            _motor.Jumped += OnJumped;
            if (_view.Body != null) OnBodyChanged(_view.Body);
        }

        private void OnDisable()
        {
            _view.BodyChanged -= OnBodyChanged;
            _motor.Jumped -= OnJumped;
        }

        public void PlayUse() => Animator.SetTrigger(Use);

        /// <summary>How closed each hand is: 0 relaxed, 1 holding something.</summary>
        public void SetGrip(float left, float right)
        {
            _gripLeft = left;
            _gripRight = right;
        }

        // ------------------------------------------------------------ timed gestures

        private Interaction.IInteractable _gesture;
        private bool _touched;
        private float _gripLeft, _gripRight, _wave = -1f;

        public void BeginGesture(Interaction.IInteractable target)
        {
            _gesture = target;
            _touched = false;
            Animator.SetBool(Gathering, target.Gesture == Interaction.InteractionGesture.Gather);
            Animator.SetBool(Drinking, target.Gesture == Interaction.InteractionGesture.Drink);
        }

        /// <summary>
        /// Drinking: the hands go to the water, cup it, rise to the mouth and come back. The animation gives the
        /// posture; the hands are placed by IK on the real water and the real head.
        /// </summary>
        public void UpdateGesture(Interaction.IInteractable target, float progress)
        {
            if (!(target is Interaction.WaterSpot spot) || _placement == null) return;
            Transform head = Animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 mouth = head.position + _motor.transform.forward * 0.11f - Vector3.up * 0.07f;
            Vector3 water = spot.Water + Vector3.up * 0.02f;
            float down = Mathf.InverseLerp(0.15f, 0.42f, progress) * (1f - Mathf.InverseLerp(0.48f, 0.62f, progress));
            float up = Mathf.InverseLerp(0.5f, 0.66f, progress) * (1f - Mathf.InverseLerp(0.82f, 0.96f, progress));
            if (!_touched && progress > 0.42f)
            {
                _touched = true;
                spot.Touch();
            }
            float reach = Mathf.Max(down, up);
            Vector3 point = up > down ? mouth : water;
            Vector3 side = _motor.transform.right * 0.045f;
            Quaternion cupped = Quaternion.LookRotation(_motor.transform.forward, Vector3.up);
            _placement.LeftHand = reach > 0.01f ? new HandGoal(point - side, cupped * Quaternion.Euler(0f, 0f, 70f), reach) : (HandGoal?)null;
            _placement.RightHand = reach > 0.01f ? new HandGoal(point + side, cupped * Quaternion.Euler(0f, 0f, -70f), reach) : (HandGoal?)null;
            Interest = progress < 0.45f ? water : (Vector3?)null;
            // Bending towards the water: the look-at turns the spine as well as the head.
            _placement.LookBody = Mathf.Max(down, 0f) * (target.Gesture == Interaction.InteractionGesture.Drink ? 0.35f : 0.6f);
            SetGrip(0.45f * reach, 0.45f * reach);
        }

        public void EndGesture()
        {
            Animator.SetBool(Gathering, false);
            Animator.SetBool(Drinking, false);
            if (_gesture is Interaction.WaterSpot && _placement != null)
            {
                _placement.LeftHand = _placement.RightHand = null;
                _placement.LookBody = 0f;
            }
            _gesture = null;
            Interest = null;
            SetGrip(0f, 0f);
        }

        /// <summary>A short wave of the right hand, at shoulder height.</summary>
        public void Wave()
        {
            _wave = 0f;
            if (_view.TryGetComponent(out CharacterFace face)) face.Show(Expression.Smile, 2.2f);
        }

        private void UpdateWave()
        {
            if (_wave < 0f || _placement == null) return;
            _wave += Time.deltaTime;
            const float duration = 1.7f;
            if (_wave >= duration)
            {
                _wave = -1f;
                _placement.RightHand = null;
                return;
            }
            Transform body = _motor.transform;
            Transform shoulder = Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            float lift = Mathf.InverseLerp(0f, 0.3f, _wave) * (1f - Mathf.InverseLerp(duration - 0.35f, duration, _wave));
            float swing = Mathf.Sin((_wave - 0.3f) * 9f) * 0.09f * lift;
            Vector3 hand = shoulder.position + Vector3.up * 0.34f + body.right * (0.2f + swing) + body.forward * 0.12f;
            _placement.RightHand = new HandGoal(hand, Quaternion.LookRotation(body.forward, Vector3.up) * Quaternion.Euler(0f, 0f, -10f), lift);
        }

        private void OnBodyChanged(CharacterBody body) => _placement = body.GetComponent<BodyPlacement>();
        private void OnJumped() => Animator.SetTrigger(Jump);

        private void Update()
        {
            if (_view.Body == null || Time.deltaTime <= 0f) return;
            float scale = _view.transform.lossyScale.y;
            // Turning on the spot borrows small steps, because pivoting on frozen feet looks like skating.
            _hop = Mathf.MoveTowards(_hop, _motor.Speed < 0.2f && Mathf.Abs(_motor.TurnRate) > 70f ? 0.7f : 0f, Time.deltaTime * 4f);
            float speed = Mathf.Max(_motor.Speed, _hop);
            Animator.SetFloat(Speed, speed, _speedDamping, Time.deltaTime);
            Animator.SetFloat(Crouch, _motor.Crouch);
            Animator.SetFloat(VerticalVelocity, _motor.VerticalVelocity);
            Animator.SetBool(Grounded, _motor.IsGrounded);

            // Shorter legs step faster; a long sprint leaves the character breathing hard for a moment.
            _effort = Mathf.MoveTowards(_effort, _motor.Speed > _motor.Settings.RunSpeed + 0.5f ? 1f : 0f, Time.deltaTime * (_motor.Speed > 5f ? 0.25f : 0.2f));
            Animator.SetFloat(CycleRate, speed > 0.3f ? 1f / scale : 1f + 0.9f * _effort);

            UpdateFidget();
            UpdateLean();
            UpdateWave();
            Animator.SetFloat(GripLeft, _gripLeft, 0.1f, Time.deltaTime);
            Animator.SetFloat(GripRight, _gripRight, 0.1f, Time.deltaTime);
            _placement.Grounded = _motor.IsGrounded && !_seat.HasValue;
            _placement.HeadOnlyGaze = FishingGaze.HasValue;
            _placement.GazeTarget = FishingGaze ?? (_motor.Speed < 5f ? Interest : null);
        }

        private void UpdateFidget()
        {
            bool still = _motor.Speed < 0.05f && _motor.IsGrounded && _motor.Crouch < 0.01f && !_motor.MovementLocked && _hop <= 0f;
            _idleFor = still ? _idleFor + Time.deltaTime : 0f;
            if (_idleFor < _nextFidget) return;
            _idleFor = 0f;
            _nextFidget = Random.Range(_fidgetInterval.x, _fidgetInterval.y);
            Animator.SetTrigger(Fidget);
        }

        private void UpdateLean()
        {
            bool reduced = GameContext.Current.Settings.IsOn(SettingId.ReducedMotion);
            Vector3 acceleration = (_motor.Velocity - _previousVelocity) / Mathf.Max(Time.deltaTime, 1f / 120f);
            _previousVelocity = _motor.Velocity;
            float forward = Vector3.Dot(acceleration, _motor.transform.forward);
            float strength = reduced || !_motor.IsGrounded ? 0f : Mathf.Clamp01(_motor.Speed / _motor.Settings.RunSpeed);
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 8f);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(-_motor.TurnRate * _leanPerDegree, -_maxLean, _maxLean) * strength, blend);
            _pitch = Mathf.Lerp(_pitch, Mathf.Clamp(forward * 0.22f, -5f, 5f) * (reduced ? 0f : 1f), blend);
            _pivot.localRotation = Quaternion.Euler(_pitch, 0f, _lean);
        }
    }
}
