using System;
using Aetherforge.Domain.Movement;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Sole authority moving the player. Feeds the simulator and applies its steps to the controller.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        // A stall is simulated in slices so the capsule cannot tunnel through thin colliders.
        private const float MaxSlice = 1f / 30f;
        private const float MaxFrame = 0.25f;

        [SerializeField] private PlayerMovementConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _viewpoint;

        private CharacterController _controller;
        private LocomotionSimulator _simulator;
        private Vector3 _safePosition;
        private Vector3 _steepNormal;
        private float _turnVelocity;

        public event Action Jumped;
        public event Action<float> Landed;

        public float Speed => _simulator.Velocity.Magnitude;
        public float VerticalVelocity => _simulator.VerticalVelocity;
        public bool IsGrounded => _simulator.IsGrounded;
        public MovementSettings Settings => _config.Settings;
        public bool MovementLocked { get; set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.slopeLimit = _config.MaxSlope;
            _controller.stepOffset = _config.StepOffset;
            _simulator = new LocomotionSimulator(_config.Settings);
            _safePosition = transform.position;
        }

        private void OnEnable() => _input.JumpPressed += OnJumpPressed;
        private void OnDisable() => _input.JumpPressed -= OnJumpPressed;

        private void OnJumpPressed()
        {
            if (!MovementLocked) _simulator.PressJump();
        }

        public void Teleport(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            _simulator.Reset();
        }

        /// <summary>Turns towards a point over several frames; used while gathering.</summary>
        public void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            Turn(new Vector2(direction.x, direction.z));
        }

        private void Update()
        {
            MovementIntent intent = ReadIntent();
            float remaining = Mathf.Min(Time.deltaTime, MaxFrame);
            while (remaining > 1e-6f)
            {
                float slice = Mathf.Min(remaining, MaxSlice);
                Simulate(intent, slice);
                remaining -= slice;
            }
            if (!MovementLocked) Turn(new Vector2(intent.Direction.X, intent.Direction.Z));
            RecoverIfLost();
        }

        private MovementIntent ReadIntent()
        {
            if (MovementLocked) return MovementIntent.None;
            Vector2 raw = _input.Move;
            Quaternion heading = Quaternion.Euler(0f, _viewpoint.eulerAngles.y, 0f);
            Vector3 world = heading * new Vector3(raw.x, 0f, raw.y);
            return new MovementIntent(new PlanarVector(world.x, world.z), _input.WalkToggled && !_input.Sprint, _input.Sprint);
        }

        private void Simulate(MovementIntent intent, float deltaTime)
        {
            bool onSteepSlope = _steepNormal != Vector3.zero;
            LocomotionStep step = _simulator.Step(intent, _controller.isGrounded && !onSteepSlope, deltaTime);
            var motion = new Vector3(step.Horizontal.X, step.VerticalDisplacement, step.Horizontal.Z);

            if (_simulator.IsGrounded)
            {
                // Follow descending slopes up to the walkable limit instead of hopping down them.
                float drop = step.Horizontal.Magnitude * Mathf.Tan(_config.MaxSlope * Mathf.Deg2Rad);
                motion.y = Mathf.Min(motion.y, -drop);
            }
            else if (onSteepSlope)
            {
                motion = Vector3.ProjectOnPlane(motion, _steepNormal);
            }

            _steepNormal = Vector3.zero;
            Vector3 before = transform.position;
            CollisionFlags flags = _controller.Move(motion);
            if ((flags & (CollisionFlags.Sides | CollisionFlags.Above)) != 0)
            {
                Vector3 actual = (transform.position - before) / deltaTime;
                _simulator.ApplyCollisions(new PlanarVector(actual.x, actual.z), (flags & CollisionFlags.Above) != 0);
            }

            if (step.Jumped) Jumped?.Invoke();
            if (step.Landed) Landed?.Invoke(step.ImpactSpeed);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            bool underFeet = hit.point.y < transform.position.y + _controller.radius;
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (underFeet && angle > _config.MaxSlope && angle < 85f && !IsLedge(hit)) _steepNormal = hit.normal;
        }

        /// <summary>A capsule touching the edge of a step reports a slanted normal although the step itself is flat.</summary>
        private bool IsLedge(ControllerColliderHit hit)
        {
            Vector3 inwards = new Vector3(-hit.normal.x, 0f, -hit.normal.z).normalized * 0.04f;
            var ray = new Ray(hit.point + inwards + Vector3.up * _config.StepOffset, Vector3.down);
            return hit.collider.Raycast(ray, out RaycastHit surface, _config.StepOffset * 2f) && Vector3.Angle(surface.normal, Vector3.up) <= _config.MaxSlope;
        }

        private void Turn(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.01f) return;
            float target = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, target, ref _turnVelocity, _config.TurnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void RecoverIfLost()
        {
            Vector3 position = transform.position;
            bool lost = float.IsNaN(position.x + position.y + position.z) || position.y < _config.RecoveryHeight;
            if (lost) Teleport(_safePosition + Vector3.up * 0.1f);
        }
    }
}
