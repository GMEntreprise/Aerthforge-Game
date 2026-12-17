using Aetherforge.Character;
using Aetherforge.Domain.Life;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// Silex, the stable's horse (phase 1.7D). Its place, bond and rider belong to the shared <see cref="Stable"/>.
    /// It can be petted, mounted from a side with room, ridden with the player's own movement keys (the player's
    /// intentions are passed to the horse: one mover at a time), and dismounted only where a side is safe. Near people
    /// and in the stable yard it slows down; with someone right in front it stops.
    /// </summary>
    public sealed class Horse : MonoBehaviour, IInteractable, ISecondaryInteractable
    {
        public const string Player = "player";

        [SerializeField] private string _id = "horse.silex";
        [SerializeField] private string _box = "box.silex";
        [SerializeField] private Transform _boxPoint;
        [SerializeField] private Animator _animator;
        [SerializeField] private CharacterController _body;
        [SerializeField] private Transform _saddle;
        [SerializeField] private Transform _focus;
        [SerializeField] private Transform _yard;
        [SerializeField] private float _yardRadius = 6f;
        [SerializeField] private LayerMask _solid = 1;
        [SerializeField] private LayerMask _people;
        [SerializeField] private AudioSource _voice;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly Collider[] Hits = new Collider[8];

        private HorseState _state;
        private PlayerMotor _riderMotor;
        private PlayerInputReader _riderInput;
        private PlayerInteractor _riderInteractor;
        private float _speed, _gravity;

        private static TownLife Life => GameContext.Current.State.Life;

        public string Id => _id;
        public HorseState State => _state;
        public bool IsRidden => _state != null && _state.Rider == Player;
        public HorseGait Gait { get; private set; }
        /// <summary>Text key of the last refusal (no room, hands full, shying), shown to the player.</summary>
        public string LastRefusal { get; private set; }

        public string PromptKey => IsRidden ? "horse.dismount" : "horse.mount";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => isActiveAndEnabled && !IsRidden;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;
        public string SecondaryPromptKey => IsRidden ? null : "horse.pet";

        private void Start()
        {
            _state = Life.Stable.Add(_id, _box);
            if (_state.AtBox) transform.SetPositionAndRotation(_boxPoint.position, _boxPoint.rotation);
            else
            {
                _body.enabled = false;
                transform.SetPositionAndRotation(new Vector3(_state.X, Ground(new Vector3(_state.X, transform.position.y + 3f, _state.Z)), _state.Z), Quaternion.Euler(0f, _state.Yaw, 0f));
                _body.enabled = true;
            }
            // Saved in the saddle: back in the saddle, never a second horse.
            if (_state.Rider == Player) Attach(FindAnyObjectByType<PlayerMotor>());
        }

        public bool Begin(InteractionAttempt attempt) => attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range + 1f;

        /// <summary>E next to the horse: mount from the side with room, hands free.</summary>
        public InteractionReport Complete()
        {
            var motor = FindAnyObjectByType<PlayerMotor>();
            PlayerInteractor interactor = motor.GetComponent<PlayerInteractor>();
            bool handsFree = interactor.Carrier == null || !interactor.Carrier.IsCarrying;
            MountCheck check = Life.Stable.CanMount(_id, Player, handsFree, Room());
            LastRefusal = check == MountCheck.HandsFull ? "horse.hands_full" : check == MountCheck.NoRoom ? "horse.no_room"
                : check == MountCheck.Shying ? "horse.shying" : check == MountCheck.Taken ? "horse.taken" : null;
            if (LastRefusal != null || !Life.Stable.Mount(_id, Player)) return new InteractionReport(false, LastRefusal ?? "interaction.failed");
            Attach(motor);
            return InteractionReport.Silent;
        }

        public void Cancel() { }

        /// <summary>A calm stroke of the neck.</summary>
        public void Secondary(PlayerInteractor player)
        {
            _state.Bond.Pet(Time.time);
            // Something that really happened, which the residents may talk about (Conversations, topic horse_brushed).
            Life.Events.Add("event.horse_brushed");
            if (_voice != null) _voice.Play();
        }

        /// <summary>Which sides have room for a standing body, 1.1 m from the horse's middle, on real ground.</summary>
        public MountRoom Room()
        {
            bool Free(float side)
            {
                Vector3 feet = transform.position + transform.right * side * 1.1f;
                int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.3f, Hits, _solid | _people, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (!Hits[i].transform.IsChildOf(transform) && !(Hits[i] is TerrainCollider) && !(_riderMotor != null && Hits[i].transform.IsChildOf(_riderMotor.transform))) return false;
                return Physics.Raycast(feet + Vector3.up * 0.8f, Vector3.down, 1.6f, _solid, QueryTriggerInteraction.Ignore);
            }
            bool left = Free(-1f), right = Free(1f);
            return left && right ? MountRoom.Both : left ? MountRoom.Left : right ? MountRoom.Right : MountRoom.None;
        }

        private void Attach(PlayerMotor motor)
        {
            _riderMotor = motor;
            _riderInput = motor.GetComponent<PlayerInputReader>();
            _riderInteractor = motor.GetComponent<PlayerInteractor>();
            _riderInteractor.Cancel();
            _riderInteractor.enabled = false;
            motor.GetComponent<CharacterController>().enabled = false;
            motor.enabled = false;
            motor.transform.SetParent(_saddle, false);
            motor.transform.localPosition = Vector3.zero;
            motor.transform.localRotation = Quaternion.identity;
            // The riding pose belongs to the player's animation: it is told, and chooses the pose.
            motor.GetComponent<PlayerAnimationController>()?.SetMounted(true);
            _riderInput.InteractPressed += OnRiderInteract;
        }

        private void OnRiderInteract()
        {
            MountCheck side = Life.Stable.Dismount(_id, Player, Room());
            if (side == MountCheck.NoRoom || side == MountCheck.Unknown)
            {
                LastRefusal = "horse.no_room_dismount";
                var hud = FindAnyObjectByType<Presentation.GameHud>();
                if (hud != null) hud.Say(string.Empty, GameContext.Current.Texts.Get(LastRefusal));
                return;
            }
            Detach(side == MountCheck.Left ? -1f : 1f);
        }

        private void Detach(float side)
        {
            PlayerMotor motor = _riderMotor;
            _riderInput.InteractPressed -= OnRiderInteract;
            motor.transform.SetParent(null, true);
            motor.enabled = true;
            Vector3 feet = transform.position + transform.right * side * 1.1f;
            motor.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            motor.Teleport(new Vector3(feet.x, Ground(feet + Vector3.up * 2f) + 0.05f, feet.z));
            motor.GetComponent<PlayerAnimationController>()?.SetMounted(false);
            _riderInteractor.enabled = true;
            _riderMotor = null;
            _speed = 0f;
        }

        private void Update()
        {
            if (_state == null) return;
            float target = 0f;
            Vector3 direction = transform.forward;
            if (IsRidden && _riderInput != null)
            {
                Vector2 stick = _riderInput.Move;
                if (stick.sqrMagnitude > 0.04f)
                {
                    Transform view = Camera.main != null ? Camera.main.transform : transform;
                    direction = Quaternion.Euler(0f, view.eulerAngles.y, 0f) * new Vector3(stick.x, 0f, stick.y);
                    HorseGait wanted = _riderInput.Sprint ? HorseGait.Gallop : stick.magnitude < 0.6f || _riderInput.WalkToggled ? HorseGait.Walk : HorseGait.Trot;
                    Gait = Riding.AllowedGait(wanted, NearestPerson(), InYard());
                    target = Riding.Speed(Gait);
                }
                else Gait = HorseGait.Halt;
            }
            else Gait = HorseGait.Halt;

            // Acceleration and braking take time; turning is slower at speed.
            _speed = Mathf.MoveTowards(_speed, target, (target > _speed ? 3f : 6f) * Time.deltaTime);
            if (direction.sqrMagnitude > 0.01f && _speed > 0.05f)
            {
                float turn = Mathf.Lerp(160f, 60f, _speed / 8f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up)), turn * Time.deltaTime);
            }
            // A wall or a person right ahead of the head stops the horse, whatever the gait.
            if (_speed > 0f && Physics.SphereCast(transform.position + Vector3.up * 1.2f, 0.35f, transform.forward, out _, 1.2f + _speed * 0.15f, _solid | _people, QueryTriggerInteraction.Ignore))
                _speed = 0f;
            _gravity = _body.isGrounded ? -1f : _gravity - 9.81f * Time.deltaTime;
            if (_body.enabled) _body.Move((transform.forward * _speed + Vector3.up * _gravity) * Time.deltaTime);
            _animator.SetFloat(Speed, _speed, 0.1f, Time.deltaTime);
            _state.X = transform.position.x;
            _state.Z = transform.position.z;
            _state.Yaw = transform.eulerAngles.y;
            _state.Bond.Calm(Time.deltaTime);
        }

        private bool InYard() => _yard != null && (transform.position - _yard.position).sqrMagnitude < _yardRadius * _yardRadius;

        private float NearestPerson()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + transform.forward * 1f, 10f, Hits, _people, QueryTriggerInteraction.Ignore);
            float best = 99f;
            for (int i = 0; i < count; i++)
            {
                if (_riderMotor != null && Hits[i].transform.IsChildOf(_riderMotor.transform) || Hits[i].transform.IsChildOf(transform)) continue;
                Vector3 offset = Hits[i].transform.position - transform.position;
                // Only people ahead of the horse count.
                if (Vector3.Dot(offset, transform.forward) < 0f) continue;
                best = Mathf.Min(best, new Vector2(offset.x, offset.z).magnitude - 1.2f);
            }
            return Mathf.Max(0f, best);
        }

        private float Ground(Vector3 from) =>
            Physics.Raycast(from, Vector3.down, out RaycastHit hit, 10f, _solid, QueryTriggerInteraction.Ignore) ? hit.point.y : from.y - 3f;
    }
}
