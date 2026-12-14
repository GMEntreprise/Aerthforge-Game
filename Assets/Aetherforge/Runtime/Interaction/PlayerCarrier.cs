using System;
using Aetherforge.Character;
using Aetherforge.Domain.Movement;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// Carries one object in the player's hands, then sets it down where it fits. Ownership is decided by
    /// <see cref="WorldObjects"/>: this component only holds the visible object and checks the destination.
    /// </summary>
    public sealed class PlayerCarrier : MonoBehaviour
    {
        public const string Actor = "player";
        private const float ChestHeight = 1.15f;

        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerAnimationController _animation;
        [SerializeField] private LayerMask _solid;
        [SerializeField] private LayerMask _interactables;
        /// <summary>Below this height the ground is the stream bed: nothing is set down in the water.</summary>
        [SerializeField] private float _waterLevel = -0.3f;
        [SerializeField] private AudioSource _sound;
        [SerializeField] private AudioClip _takeClip, _placeClip, _refusedClip;

        private readonly Collider[] _nearby = new Collider[16];
        private WorldObject _held;
        private float _yaw, _takenHeading;
        // Where the middle of the object is, from its pivot: models are rarely centred on their origin.
        private Vector3 _centre;
        private Placement _candidate;

        public event Action<WorldObject> HeldChanged;

        public WorldObject Held => _held;
        public bool IsCarrying => _held != null;
        /// <summary>Where the object would go if the player set it down now.</summary>
        public Placement Candidate => _candidate;

        private static WorldObjects Objects => GameContext.Current.State.Objects;
        private static Reservations Places => GameContext.Current.State.Places;

        /// <summary>Result of checking a destination: valid or the reason it is refused, as a text key.</summary>
        public readonly struct Placement
        {
            public readonly bool Valid;
            public readonly Vector3 Position;
            public readonly string Surface;
            public readonly string RefusalKey;
            /// <summary>What was in the way, for diagnostics.</summary>
            public readonly string Obstacle;

            public Placement(bool valid, Vector3 position, string surface, string refusalKey, string obstacle = null)
            {
                Valid = valid;
                Position = position;
                Surface = surface;
                RefusalKey = refusalKey;
                Obstacle = obstacle;
            }

            public override string ToString() => Valid ? "valid at " + Position + " on " + (Surface ?? "ground") : RefusalKey + " at " + Position + (Obstacle != null ? " because of " + Obstacle : "");
        }

        public bool TryTake(WorldObject target)
        {
            if (target == null || _held != null) return false;
            // Nobody pulls a chair from under someone.
            foreach (Seat seat in target.GetComponentsInChildren<Seat>())
                if (!seat.IsFree) return false;
            TakeResult result = Objects.TryTake(target.Id, Actor, Places);
            if (result != TakeResult.Taken) return false;
            _held = target;
            _yaw = 0f;
            _takenHeading = Mathf.DeltaAngle(_motor.transform.eulerAngles.y, target.Heading);
            Renderer[] parts = target.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
            _centre = target.transform.InverseTransformVector(bounds.center - target.transform.position);
            Restrict(true);
            Play(_takeClip);
            HeldChanged?.Invoke(_held);
            return true;
        }

        public void Rotate()
        {
            if (_held != null) _yaw = Mathf.Repeat(_yaw + 45f, 360f);
        }

        /// <summary>Sets the object down at the checked place. A refused place keeps it in hand.</summary>
        public bool TryPlace()
        {
            if (_held == null) return false;
            _candidate = Evaluate();
            if (!_candidate.Valid)
            {
                Play(_refusedClip);
                return false;
            }
            float yaw = Facing();
            if (!Objects.TryPlace(Actor, WorldObject.ToPose(_candidate.Position, yaw), true, _candidate.Surface)) return false;
            Release();
            Play(_placeClip);
            return true;
        }

        /// <summary>Puts the object back where it was taken. Always possible.</summary>
        public bool Cancel()
        {
            if (_held == null) return false;
            Objects.Cancel(Actor);
            Release();
            return true;
        }

        private void Release()
        {
            _held = null;
            Restrict(false);
            _animation.Placement.LeftHand = _animation.Placement.RightHand = null;
            _animation.SetGrip(0f, 0f);
            HeldChanged?.Invoke(null);
        }

        private void Restrict(bool carrying)
        {
            _motor.MaxGait = carrying ? (_held != null && (_held.TwoHanded || _held.Kind == ObjectKind.Movable) ? Gait.Walk : Gait.Run) : (Gait?)null;
            _motor.JumpLocked = carrying;
        }

        private void OnDisable()
        {
            // Leaving the scene or losing the player never loses the object: it goes back to its last place.
            if (_held != null) Cancel();
        }

        private void Update()
        {
            if (_held == null) return;
            if (!_held)
            {
                // The object was destroyed under the player's hands.
                Objects.Cancel(Actor);
                _held = null;
                Restrict(false);
                HeldChanged?.Invoke(null);
                return;
            }
            _candidate = Evaluate();
        }

        private void LateUpdate()
        {
            if (_held == null || !_held) return;
            Hold();
        }

        // ------------------------------------------------------------ holding

        /// <summary>Taken as it stood, turned with the player, plus the quarter turns asked for.</summary>
        private float Facing() => _motor.transform.eulerAngles.y + _yaw + _takenHeading;

        /// <summary>
        /// Small objects in the right hand at the side, jars at the belly in both hands, chairs in front at
        /// hip height. Pulled back when a wall is right in front, so they never go through it.
        /// </summary>
        private void Hold()
        {
            Transform body = _motor.transform;
            bool chair = _held.Kind == ObjectKind.Movable;
            // A chair is lifted a little, close to the body, hands on its sides at the waist.
            // Arms are short: a chair is carried against the belly, its feet well off the ground.
            float reach = chair ? 0.22f + _held.Radius : _held.TwoHanded ? 0.32f + _held.Radius * 0.5f : 0.38f;
            float height = chair ? 0.98f - _held.Height * 0.5f : _held.TwoHanded ? 0.9f - _held.Height * 0.5f : 0.95f;
            Vector3 chest = body.position + Vector3.up * ChestHeight;
            if (Physics.SphereCast(chest, Mathf.Min(0.2f, _held.Radius), body.forward, out RaycastHit wall, reach + _held.Radius, _solid, QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(0.22f, wall.distance - _held.Radius * 0.5f);
            Vector3 side = _held.TwoHanded || chair ? Vector3.zero : body.right * 0.12f;
            Quaternion rotation = Quaternion.Euler(0f, Facing(), 0f) * _held.Upright;
            // The middle of the object goes where the hands are, whatever its pivot.
            Vector3 middle = body.position + body.forward * reach + Vector3.up * (height + _held.Height * 0.5f) + side;
            Vector3 offset = rotation * Vector3.Scale(_centre, _held.transform.localScale);
            _held.transform.SetPositionAndRotation(middle - offset, rotation);

            // The hands close on the sides of the object, a little above its middle for a chair.
            BodyPlacement placement = _animation.Placement;
            Vector3 centre = middle + Vector3.up * (chair ? 0.1f : -0.05f);
            float half = chair ? Mathf.Min(0.26f, _held.Radius * 0.85f) : Mathf.Max(0.07f, _held.Radius * 0.95f);
            Quaternion palmsIn = Quaternion.LookRotation(body.forward, Vector3.up);
            if (_held.TwoHanded || chair)
            {
                placement.LeftHand = new HandGoal(centre - body.right * half, palmsIn * Quaternion.Euler(0f, 0f, 90f));
                placement.RightHand = new HandGoal(centre + body.right * half, palmsIn * Quaternion.Euler(0f, 0f, -90f));
                _animation.SetGrip(0.85f, 0.85f);
            }
            else
            {
                placement.LeftHand = null;
                placement.RightHand = new HandGoal(centre + body.right * (half * 0.6f), palmsIn * Quaternion.Euler(0f, 0f, -90f));
                _animation.SetGrip(0f, 0.9f);
            }
        }

        // ------------------------------------------------------------ setting down

        /// <summary>
        /// The place in front of the player: a table top within reach, or level dry ground. Refused when it would
        /// overlap anything, hang in the air, sit in a doorway or lie behind a wall.
        /// </summary>
        private Placement Evaluate()
        {
            Transform body = _motor.transform;
            bool chair = _held.Kind == ObjectKind.Movable;
            float ahead = (chair ? 0.75f : 0.6f) + _held.Radius;
            Vector3 chest = body.position + Vector3.up * ChestHeight;
            Vector3 point = body.position + body.forward * ahead;

            // A surface in front, at table or shelf height, takes small objects.
            string surfaceId = null;
            float floor;
            int count = Physics.OverlapSphereNonAlloc(point + Vector3.up * 0.8f, 0.45f, _nearby, ~0, QueryTriggerInteraction.Ignore);
            PlacementSurface surface = null;
            for (int i = 0; i < count && !chair; i++)
                if (_nearby[i].TryGetComponent(out PlacementSurface candidate) && candidate.Holds(point, _held.Radius)) surface = candidate;
            if (surface != null)
            {
                floor = surface.Top;
                surfaceId = surface.Id;
            }
            else if (Physics.Raycast(point + Vector3.up * 1.3f, Vector3.down, out RaycastHit ground, 2.2f, _solid, QueryTriggerInteraction.Ignore))
            {
                if (ground.normal.y < 0.92f) return Refuse(point, "interaction.refused.uneven");
                if (!IsGround(ground.collider)) return new Placement(false, point, null, "interaction.refused.no_room", "standing on " + ground.collider.name);
                floor = ground.point.y;
            }
            else return Refuse(point, "interaction.refused.no_room");

            Vector3 position = new Vector3(point.x, floor, point.z);
            if (floor < _waterLevel) return Refuse(position, "interaction.refused.water");
            if (floor - body.position.y > 1.35f || floor - body.position.y < -0.6f) return Refuse(position, "interaction.refused.no_room");
            // Doorways stay free.
            count = Physics.OverlapSphereNonAlloc(position, 1.0f, _nearby, _interactables, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (_nearby[i].GetComponentInParent<Door>() != null) return Refuse(position, "interaction.refused.doorway");
            // Something in the way between the chest and the place: a wall, a closed door.
            if (Physics.Linecast(chest, position + Vector3.up * 0.15f, out RaycastHit block, _solid, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<PlacementSurface>() != surface)
                return Refuse(position, "interaction.refused.blocked");
            // Room for the whole object: nothing overlapping its footprint, from just above the floor to its top.
            // The ground or the table it stands on is not an obstacle; anything else within its volume is.
            Vector3 bottom = position + Vector3.up * (0.08f + _held.Radius), top = position + Vector3.up * Mathf.Max(0.08f + _held.Radius, _held.Height - _held.Radius);
            count = Physics.OverlapCapsuleNonAlloc(bottom, top, _held.Radius * 0.9f, _nearby, _solid | (1 << _motor.gameObject.layer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = _nearby[i];
                if (other is TerrainCollider || IsGround(other) || surface != null && other.GetComponent<PlacementSurface>() == surface) continue;
                return new Placement(false, position, null, "interaction.refused.no_room", other.name);
            }
            return new Placement(true, position, surfaceId, null);
        }

        /// <summary>Terrain and walkable floors carry objects; the top of a bed or a crate does not.</summary>
        private static bool IsGround(Collider collider) => collider is TerrainCollider || collider.GetComponent<Audio.SurfaceMarker>() != null;

        private static Placement Refuse(Vector3 position, string reason) => new Placement(false, position, null, reason);

        private void Play(AudioClip clip)
        {
            if (_sound != null && clip != null) _sound.PlayOneShot(clip, 0.7f);
        }
    }
}
