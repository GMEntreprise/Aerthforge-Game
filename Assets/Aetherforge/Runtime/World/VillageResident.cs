using System;
using System.Collections.Generic;
using Aetherforge.Character;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;
using Random = System.Random;

namespace Aetherforge.World
{
    /// <summary>
    /// A resident of the village. Its day is decided by a <see cref="ResidentRoutine"/>; this component walks,
    /// sits, works and greets accordingly, and does less when the player is far away.
    /// </summary>
    public sealed class VillageResident : MonoBehaviour, IInteractable, ISpeaker
    {
        [Serializable]
        public struct Step
        {
            public ResidentActivity Activity;
            public string Spot;
            public float Seconds;
            public int From, To;
            /// <summary>Points walked through before the place, around houses or the fountain.</summary>
            public Vector2[] Via;
        }

        private static readonly int Speed = Animator.StringToHash("Speed"), Gathering = Animator.StringToHash("Gathering"), Use = Animator.StringToHash("Use");

        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private CharacterView _view;
        [SerializeField] private string[] _appearance;
        [SerializeField] private Step[] _steps;
        [SerializeField] private float _pace = 1f;
        /// <summary>Door of the house this resident lives in, for knocking.</summary>
        [SerializeField] private string _homeDoor;
        [SerializeField] private AudioSource _voice;
        /// <summary>Keeps watch at night instead of going home (Elian, the watchman).</summary>
        [SerializeField] private bool _nightWatch;

        /// <summary>Night hours, when most residents are home. Seen by nobody, they simply are no longer outside.</summary>
        public static bool IsNight(int hour) => hour >= 21 || hour < 6;
        private bool _night;

        /// <summary>Out of sight at home for the night.</summary>
        public bool IsHome => _hidden && _night;
        /// <summary>At home during the day, behind its door (the Inside step of its routine).</summary>
        public bool IsInside => _routine != null && _routine.Phase == ResidentPhase.Performing && _routine.Activity == ResidentActivity.Inside;

        private readonly Dictionary<string, ResidentSpot> _spots = new Dictionary<string, ResidentSpot>(StringComparer.Ordinal);
        private readonly Dictionary<string, Seat> _seats = new Dictionary<string, Seat>(StringComparer.Ordinal);
        private ResidentRoutine _routine;
        private GroundWalker _walker;
        private Animator _animator;
        private BodyPlacement _placement;
        private Renderer[] _renderers;
        private Collider _body;
        private string _goingTo;
        private readonly Queue<Vector3> _route = new Queue<Vector3>();
        private bool _blocked;
        private float _talkUntil, _waveTime = -1f, _nextGesture, _stoodAt = -1f;
        private bool _seated, _hidden;
        private Vector3 _seatOffset;

        public string Id => _id;
        public Vector3 Face => _animator != null && _animator.isHuman && _animator.GetBoneTransform(HumanBodyBones.Head) is Transform head
            ? head.position : transform.position + Vector3.up * 1.53f;
        public string NameKey => _nameKey;
        public string HomeDoor => _homeDoor;
        public ResidentRoutine Routine => _routine;
        public bool IsHidden => _hidden;
        public bool IsSeated => _seated;
        public bool IsTalking => _inDialogue || Time.time < _talkUntil;
        /// <summary>Another resident this one is talking with (phase 1.4E), faced instead of the player.</summary>
        private VillageResident _partner;

        private Vector3? _shelter;
        public bool IsSheltering => _shelter.HasValue;
        /// <summary>Goes into a building to wait (the inn in the rain), or comes out again.</summary>
        public void GoIndoors(bool inside)
        {
            if (inside == _indoors) return;
            _indoors = inside;
            if (inside) _walker.Stop();
            Show(!inside);
        }

        private bool _indoors;

        /// <summary>A straight walk there is clear: the only kind of walk this resident takes.</summary>
        public bool CanWalkTo(Vector3 place) => _walker != null && _walker.IsPathClear(place);

        /// <summary>
        /// Rain (phase 1.4F): leaves what it was doing for a booked place under a shelter and waits there; null sends
        /// it back to its day, which picks up where it was.
        /// </summary>
        public void Shelter(Vector3? place)
        {
            _shelter = place;
            _animator.SetBool(Gathering, false);
            if (place.HasValue) _walker.GoTo(place.Value);
            else
            {
                _walker.Stop();
                _goingTo = null;
                _route.Clear();
            }
        }

        /// <summary>Stops for a conversation with another resident: faces them, then resumes the routine.</summary>
        public void TalkWith(VillageResident other, float seconds)
        {
            _partner = other;
            _talkUntil = Time.time + seconds;
            _walker.Stop();
        }
        private bool _inDialogue;
        public CharacterView View => _view;

        public Vector3 FocusPoint => transform.position + Vector3.up * 1.25f;
        public string PromptKey => "resident." + _id + ".talk";
        public bool IsAvailable => !_hidden && isActiveAndEnabled;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;
        public bool Begin(InteractionAttempt attempt) => !_hidden && attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;
        /// <summary>The resident stops, faces the player and holds the conversation until it ends.</summary>
        public InteractionReport Complete()
        {
            _inDialogue = true;
            if (_hidden) Show(true);
            if (_view.TryGetComponent(out CharacterFace face)) face.Show(Expression.Smile, 3.5f);
            return InteractionReport.Silent;
        }
        public void Cancel() { }

        public void EndDialogue()
        {
            _inDialogue = false;
            _talkUntil = Time.time + 1.5f;
        }

        private void Start()
        {
            GameContext game = GameContext.Current;
            _view.PostureIdentity = _id;
            _view.Apply(CharacterLook.StartingOutfit(game.Assets.Characters.Apply(new LookPreset { Values = _appearance })));
            _animator = _view.Body.Animator;
            _placement = _view.Body.GetComponent<BodyPlacement>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _body = GetComponent<Collider>();
            foreach (ResidentSpot spot in FindObjectsByType<ResidentSpot>(FindObjectsInactive.Exclude)) _spots[spot.Id] = spot;
            foreach (Seat seat in FindObjectsByType<Seat>(FindObjectsInactive.Exclude)) _seats[seat.Id] = seat;
            var steps = new RoutineStep[_steps.Length];
            for (int i = 0; i < steps.Length; i++)
                steps[i] = new RoutineStep(_steps[i].Activity, _steps[i].Spot, _steps[i].Seconds) { From = _steps[i].From, To = _steps[i].To };
            _routine = new ResidentRoutine(_id, steps, new Random((int)(IdentityPosture.Phase(_id) * 65536))) { Places = game.State.Places };
            int solid = 1 | LayerMask.GetMask("Props");
            _walker = new GroundWalker(transform, solid, LayerMask.GetMask("Player", "Interactable"), 0.3f, -0.4f);
            _animator.SetBool("Grounded", true);
            _animator.SetFloat("CycleRate", 1f);
        }

        private void OnDestroy()
        {
            GameContext.Current?.State.Places.ReleaseAll(_id);
        }

        /// <summary>One decision of the routine; called a few times a second near the player, less far away.</summary>
        public void Decide(float elapsed, int hour)
        {
            if (_routine == null || _shelter.HasValue) return;
            _night = !_nightWatch && IsNight(hour);
            var perception = new ResidentPerception
            {
                Arrived = _goingTo != null && _route.Count == 0 && _walker.HasArrived && !_walker.GaveUp && Near(_goingTo),
                // Given up, or stopped short of a place it cannot reach in a straight line.
                Blocked = _goingTo != null && (_blocked || _walker.GaveUp || _walker.HasArrived && _route.Count == 0 && !Near(_goingTo)),
                Stood = _stoodAt >= 0f && Time.time - _stoodAt > 0.9f,
                Talking = IsTalking,
                Hour = hour
            };
            ResidentPhase before = _routine.Phase;
            string destination = _routine.Destination;
            _routine.Tick(elapsed, perception);
            Follow(before, destination);
        }

        private bool Near(string spot)
        {
            Vector3 point = Target(spot);
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.magnitude < 0.45f;
        }

        /// <summary>Turns the routine's decision into movement and posture.</summary>
        private void Follow(ResidentPhase before, string previous)
        {
            switch (_routine.Phase)
            {
                case ResidentPhase.Walking:
                    if (_hidden && !_night) Show(true);
                    if (_goingTo != _routine.Destination || before != ResidentPhase.Walking)
                    {
                        _goingTo = _routine.Destination;
                        _route.Clear();
                        foreach (Step step in _steps)
                            if (step.Spot == _goingTo && step.Via != null)
                                foreach (Vector2 via in step.Via) _route.Enqueue(new Vector3(via.x, transform.position.y, via.y));
                        _route.Enqueue(Target(_goingTo));
                        _blocked = false;
                        NextLeg();
                    }
                    else if (_walker.HasArrived && !_walker.GaveUp && _route.Count > 0) NextLeg();
                    break;
                case ResidentPhase.Performing:
                    if (before != ResidentPhase.Performing) BeginActivity();
                    break;
                case ResidentPhase.Leaving:
                    if (_seated && _stoodAt < 0f) StandUp();
                    break;
                case ResidentPhase.Idle:
                    if (before == ResidentPhase.Leaving || _seated) FinishStanding();
                    if (before == ResidentPhase.Performing) EndActivity();
                    _goingTo = null;
                    break;
            }
        }

        private void NextLeg()
        {
            Vector3 next = _route.Dequeue();
            if (_walker.IsPathClear(next)) _walker.GoTo(next);
            else _blocked = true;
        }

        private Vector3 Target(string spot)
        {
            if (_seats.TryGetValue(spot, out Seat seat)) return seat.Approach;
            return _spots.TryGetValue(spot, out ResidentSpot place) ? place.Position : transform.position;
        }

        private void BeginActivity()
        {
            _walker.Stop();
            switch (_routine.Activity)
            {
                case ResidentActivity.Sit:
                    if (_seats.TryGetValue(_routine.Destination, out Seat seat))
                    {
                        transform.rotation = seat.transform.rotation;
                        _animator.CrossFadeInFixedTime("Sit down", 0.15f, 0);
                        _seated = true;
                        _stoodAt = -1f;
                    }
                    break;
                case ResidentActivity.Work:
                    _animator.SetBool(Gathering, true);
                    break;
                case ResidentActivity.Inside:
                    _nextGesture = Time.time + 0.6f;
                    break;
            }
        }

        private void EndActivity()
        {
            _animator.SetBool(Gathering, false);
            if (_hidden && !_night) Show(true);
        }

        private void StandUp()
        {
            _animator.CrossFadeInFixedTime("Stand up", 0.12f, 0);
            _stoodAt = Time.time;
        }

        private void FinishStanding()
        {
            if (!_seated) return;
            _seated = false;
            _stoodAt = -1f;
            _animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            _view.transform.localPosition -= _seatOffset;
            _seatOffset = Vector3.zero;
        }

        /// <summary>Hidden indoors only where nobody sees it vanish.</summary>
        private void Show(bool visible)
        {
            _hidden = !visible;
            foreach (Renderer part in _renderers) part.enabled = visible;
            if (_body) _body.enabled = visible;
            if (visible) _view.Apply(_view.Look);
        }

        /// <summary>Movement and animation, every frame near the player, in larger steps further away.</summary>
        public void Animate(float deltaTime, Vector3 player, bool near, bool seen)
        {
            if (_routine == null) return;
            Vector3? facing = null;
            bool partner = _partner != null && !_inDialogue && Time.time < _talkUntil;
            if (!partner) _partner = null;
            if (partner) facing = _partner.transform.position - transform.position;
            else if (IsTalking || _waveTime >= 0f) facing = player - transform.position;
            else if (_routine.Phase == ResidentPhase.Performing && _spots.TryGetValue(_routine.Destination, out ResidentSpot spot)) facing = spot.Facing;
            if (!_seated) _walker.Step(deltaTime, _pace, _view.CivilTurnSpeed, facing);
            bool inside = _routine.Phase == ResidentPhase.Performing && _routine.Activity == ResidentActivity.Inside;
            if (!seen && inside && !_hidden && Time.time > _nextGesture) Show(false);
            // At night: gone home where nobody sees it leave (a seated resident stays on its bench, keeping its seat
            // honest); back at dawn, again unseen.
            else if (!seen && _night && !_hidden && !_seated && !IsTalking) Show(false);
            else if (!seen && !_night && _hidden && !inside && !_indoors) Show(true);
            if (_hidden) return;

            bool pivoting = !_seated && _walker.Speed < 0.2f && Mathf.Abs(_walker.TurnRate) > 45f;
            _animator.SetFloat(Speed, _seated ? 0f : Mathf.Max(_walker.Speed, pivoting ? 0.5f : 0f), 0.12f, deltaTime);
            _placement.ActualSpeed = _walker.Speed;
            _placement.GazeForward = transform.forward;
            _placement.Grounded = near && !_seated;
            Vector3? look = null;
            if (partner) look = _partner.Face;
            else if (IsTalking || _waveTime >= 0f) look = player + Vector3.up * 1.5f;
            else if (_routine.Phase == ResidentPhase.Performing && _spots.TryGetValue(_routine.Destination, out ResidentSpot watched)) look = watched.LookAt;
            _placement.GazeTarget = near ? look : null;
            Wave();
        }

        private void LateUpdate()
        {
            if (!_seated || _hidden || !_animator.isInitialized) return;
            if (!_seats.TryGetValue(_routine.Destination ?? string.Empty, out Seat seat)) return;
            // The pelvis rests on the seat: the visible body moves, the walker's position stays in the aisle.
            Vector3 left = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            Vector3 right = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
            Vector3 goal = seat.Surface + Vector3.up * 0.11f - (left + right) * 0.5f;
            Vector3 step = Vector3.MoveTowards(Vector3.zero, goal, Time.deltaTime * 1.8f);
            _view.transform.position += step;
            _seatOffset += _view.transform.parent.InverseTransformVector(step);
        }

        // ------------------------------------------------------------ greeting

        /// <summary>Raises the hand briefly; seated residents only nod.</summary>
        public void Greet()
        {
            if (_view.TryGetComponent(out CharacterFace face)) face.Show(Expression.Smile, 2.5f);
            if (_seated) _animator.SetTrigger(Use);
            else _waveTime = 0f;
        }

        private void Wave()
        {
            if (_waveTime < 0f) return;
            _waveTime += Time.deltaTime;
            const float duration = 1.6f;
            if (_waveTime >= duration)
            {
                _waveTime = -1f;
                _placement.RightHand = null;
                return;
            }
            Transform shoulder = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            float lift = Mathf.InverseLerp(0f, 0.3f, _waveTime) * (1f - Mathf.InverseLerp(duration - 0.35f, duration, _waveTime));
            float swing = Mathf.Sin((_waveTime - 0.3f) * 9f) * 0.09f * lift;
            _placement.RightHand = new HandGoal(shoulder.position + Vector3.up * 0.34f + transform.right * (0.2f + swing) + transform.forward * 0.12f,
                Quaternion.LookRotation(transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, -10f), lift);
        }

        /// <summary>The voice goes through the Voices group of the mixer, whose volume is a setting.</summary>
        public void Say(AudioClip clip)
        {
            if (clip != null && _voice != null) _voice.PlayOneShot(clip);
        }

        /// <summary>Visible from the player's eyes, not through a wall.</summary>
        public bool IsVisibleFrom(Vector3 eyes) =>
            !_hidden && !Physics.Linecast(FocusPoint, eyes, 1 | LayerMask.GetMask("Props"), QueryTriggerInteraction.Ignore);

        /// <summary>Someone knocked at the home door: comes to open it if inside.</summary>
        public bool AnswerDoor()
        {
            if (!_hidden && !(_routine.Phase == ResidentPhase.Performing && _routine.Activity == ResidentActivity.Inside)) return false;
            if (_hidden) Show(true);
            _talkUntil = Time.time + 3f;
            if (_view.TryGetComponent(out CharacterFace face)) face.Show(Expression.Curious, 2f);
            return true;
        }
    }
}
