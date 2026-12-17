using System;
using Aetherforge.Domain.Movement;
using Aetherforge.Session;
using Aetherforge.Settings;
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
        [SerializeField] private LayerMask _ceiling = 1;

        private CharacterController _controller;
        private readonly PostureState _posture = new PostureState();
        private CapsuleShape _capsule;
        private LocomotionSimulator _simulator;
        private Vector3 _safePosition;
        private Vector3 _steepNormal;
        private float _turnVelocity;
        private float _previousYaw;

        public event Action Jumped;
        public event Action<float> Landed;

        public float Speed => _simulator.Velocity.Magnitude;
        public float VerticalVelocity => _simulator.VerticalVelocity;
        public bool IsGrounded => _simulator.IsGrounded;
        public Vector3 Velocity => new Vector3(_simulator.Velocity.X, 0f, _simulator.Velocity.Z);
        public Posture Posture => _posture.Current;
        public bool CannotStand => _posture.IsBlocked;

        /// <summary>0 standing, 1 fully crouched; follows the height of the capsule.</summary>
        public float Crouch { get; private set; }

        /// <summary>Signed turning speed in degrees per second, for leaning and stepping on the spot.</summary>
        public float TurnRate { get; private set; }
        public MovementSettings Settings => _config.Settings;
        public bool MovementLocked { get; set; }
        /// <summary>Fastest gait allowed now, for instance walking while carrying a chair. Null for no limit.</summary>
        public Gait? MaxGait { get; set; }
        /// <summary>Hands full or seated: jumping is refused.</summary>
        public bool JumpLocked { get; set; }

        /// <summary>Wading, floating, diving (phase 1.6C). Read by the animation, the HUD and the camera; decided here.</summary>
        public Domain.Movement.SwimState Swim { get; } = new Domain.Movement.SwimState();
        public Domain.Movement.SwimMode SwimMode => Swim.Mode;
        private const float SwimSpeed = 1.4f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.slopeLimit = _config.MaxSlope;
            _controller.stepOffset = _config.StepOffset;
            _capsule = new CapsuleShape(_controller.height, _config.CrouchHeight, _controller.center.y - _controller.height / 2f);
            _simulator = new LocomotionSimulator(_config.Settings);
            _safePosition = transform.position;
            _previousYaw = transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            _input.JumpPressed += OnJumpPressed;
            _input.CrouchPressed += OnCrouchPressed;
            _input.CrouchReleased += _posture.Release;
            _input.SprintPressed += OnSprintPressed;
        }

        private void OnDisable()
        {
            _input.JumpPressed -= OnJumpPressed;
            _input.CrouchPressed -= OnCrouchPressed;
            _input.CrouchReleased -= _posture.Release;
            _input.SprintPressed -= OnSprintPressed;
        }

        /// <summary>Jumping out of a crouch first stands up: the same key never does both.</summary>
        private void OnJumpPressed()
        {
            if (MovementLocked || JumpLocked || Swim.IsSwimming) return;
            if (_posture.Current == Posture.Crouching) _posture.RequestStand();
            else _simulator.PressJump();
        }

        private void OnCrouchPressed()
        {
            // Swimming, the same key dives: it never crouches in the water.
            if (!MovementLocked && IsGrounded && !Swim.TakesCrouchKey) _posture.Press();
        }

        /// <summary>A latched crouch gives way to a sprint; a held one wins over it.</summary>
        private void OnSprintPressed()
        {
            if (_posture.Toggle) _posture.RequestStand();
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

        // The capsule remains in the aisle throughout sitting, including the exit animation.
        public bool AlignTo(Vector3 point, Vector3 forward)
        {
            Vector3 delta = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            Vector3 step = Vector3.ClampMagnitude(delta, 2.4f * Time.deltaTime);
            // Follow the ground down as walking does (3.1, 18:33): stepping horizontally onto the lower drinking
            // shelf left the feet in the air for a few frames and played the fall, arms out.
            step.y = -step.magnitude * Mathf.Tan(_config.MaxSlope * Mathf.Deg2Rad) - 0.002f;
            _controller.Move(step);
            Quaternion facing = Quaternion.LookRotation(forward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 540f * Time.deltaTime);
            return delta.sqrMagnitude < 0.003f && Quaternion.Angle(transform.rotation, facing) < 3f;
        }

        private void Update()
        {
            if (UpdateSwim()) return;
            UpdatePosture();
            MovementIntent intent = ReadIntent();
            float remaining = Mathf.Min(Time.deltaTime, MaxFrame);
            while (remaining > 1e-6f)
            {
                float slice = Mathf.Min(remaining, MaxSlice);
                Simulate(intent, slice);
                remaining -= slice;
            }
            if (!MovementLocked) Turn(new Vector2(intent.Direction.X, intent.Direction.Z));
            if (Time.deltaTime > 0f) TurnRate = Mathf.Lerp(TurnRate, Mathf.DeltaAngle(_previousYaw, transform.eulerAngles.y) / Time.deltaTime, 1f - Mathf.Exp(-Time.deltaTime * 14f));
            _previousYaw = transform.eulerAngles.y;
            RecoverIfLost();
        }

        /// <summary>
        /// In deep water the body floats or dives instead of walking: horizontal from the stick at swimming pace,
        /// vertical from the swimming rules, through the same controller, so collisions with banks and bridge hold.
        /// </summary>
        private bool UpdateSwim()
        {
            World.WaterBody water = World.WaterBody.Current;
            if (water == null || !water.TryDepth(transform.position, out float surface, out float floor)) floor = surface = transform.position.y - 10f;
            Swim.Step(new Domain.Movement.SwimInput
            {
                Feet = transform.position.y, Floor = Mathf.Min(floor, surface), Surface = surface,
                DiveHeld = !MovementLocked && _input.CrouchHeld, RiseHeld = !MovementLocked && _input.JumpHeld
            }, Time.deltaTime);
            if (!Swim.IsSwimming) return false;
            if (_posture.Current == Posture.Crouching) _posture.RequestStand();
            Crouch = Mathf.MoveTowards(Crouch, 0f, Time.deltaTime / _config.CrouchTime);
            _controller.height = _capsule.Height(Crouch);
            _controller.center = new Vector3(0f, _capsule.Center(Crouch), 0f);
            MovementIntent intent = ReadIntent();
            var motion = new Vector3(intent.Direction.X, 0f, intent.Direction.Z) * SwimSpeed;
            motion.y = Swim.VerticalSpeed;
            _controller.Move(motion * Time.deltaTime);
            _simulator.Reset();
            if (!MovementLocked) Turn(new Vector2(intent.Direction.X, intent.Direction.Z));
            _previousYaw = transform.eulerAngles.y;
            RecoverIfLost();
            return true;
        }

        private void UpdatePosture()
        {
            if (GameContext.Current != null) _posture.Toggle = GameContext.Current.Settings.IsOn(SettingId.CrouchToggle);
            bool crouching = _posture.Update(HasHeadroom()) == Posture.Crouching;
            Crouch = Mathf.MoveTowards(Crouch, crouching ? 1f : 0f, Time.deltaTime / _config.CrouchTime);
            _controller.height = _capsule.Height(Crouch);
            _controller.center = new Vector3(0f, _capsule.Center(Crouch), 0f);
        }

        /// <summary>Checks the whole volume the standing capsule would fill, not just a ray.</summary>
        private bool HasHeadroom()
        {
            if (_posture.Current == Posture.Standing) return true;
            float radius = _controller.radius;
            Vector3 low = transform.position + Vector3.up * (_capsule.Height(1f) - radius);
            Vector3 high = transform.position + Vector3.up * (_capsule.Center(0f) + _capsule.Height(0f) / 2f - radius + 0.02f);
            return !Physics.CheckCapsule(low, high, radius, _ceiling, QueryTriggerInteraction.Ignore);
        }

        private MovementIntent ReadIntent()
        {
            if (MovementLocked) return MovementIntent.None;
            Vector2 raw = _input.Move;
            Quaternion heading = Quaternion.Euler(0f, _viewpoint.eulerAngles.y, 0f);
            Vector3 world = heading * new Vector3(raw.x, 0f, raw.y);
            Gait gait = MaxGait.HasValue && _input.Gait > MaxGait.Value ? MaxGait.Value : _input.Gait;
            return new MovementIntent(new PlanarVector(world.x, world.z), gait, _posture.Current);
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
