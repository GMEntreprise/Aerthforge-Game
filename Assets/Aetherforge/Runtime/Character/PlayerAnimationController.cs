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
            Gathering = Animator.StringToHash("Gathering"), Use = Animator.StringToHash("Use"), Fidget = Animator.StringToHash("Fidget");

        [SerializeField] private CharacterView _view;
        [SerializeField] private Transform _pivot;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField, Range(0f, 0.3f)] private float _speedDamping = 0.08f;
        [SerializeField] private float _leanPerDegree = 0.022f;
        [SerializeField] private float _maxLean = 7f;
        [SerializeField] private Vector2 _fidgetInterval = new Vector2(14f, 26f);

        private BodyPlacement _placement;
        private Vector3 _previousVelocity;
        private float _lean, _pitch, _effort, _idleFor, _nextFidget = 18f, _hop;

        public CharacterView View => _view;
        public BodyPlacement Placement => _placement;

        /// <summary>World point the head turns to, or null. Set by whoever finds something interesting.</summary>
        public Vector3? Interest { get; set; }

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

        public void SetGathering(bool value) => Animator.SetBool(Gathering, value);
        public void PlayUse() => Animator.SetTrigger(Use);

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
            _placement.Grounded = _motor.IsGrounded;
            _placement.GazeTarget = _motor.Speed < 5f ? Interest : null;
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
