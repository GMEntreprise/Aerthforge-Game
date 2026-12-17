using System.Collections;
using Aetherforge.Character;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// The body of a resident who works or visits a place (phases 1.4D and 1.7): walks routes on the real ground,
    /// sits on a real seat, works, carries a dish in both hands, speaks. It decides nothing: the place's service
    /// (for example <see cref="InnService"/>) runs it from the shared game state.
    /// </summary>
    public sealed class LifeActor : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed"), Gathering = Animator.StringToHash("Gathering");

        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private CharacterView _view;
        [SerializeField] private string[] _appearance;
        [SerializeField] private AudioSource _voice;
        [SerializeField] private float _pace = 1f;

        private GroundWalker _walker;
        private Animator _animator;
        private BodyPlacement _placement;
        private Renderer[] _renderers;
        private Collider _body;
        private Vector3? _facing;
        private Seat _seat;
        private Vector3 _seatOffset;
        private Transform _carried;

        public string Id => _id;
        public string NameKey => _nameKey;
        public bool IsHidden { get; private set; }
        public bool IsSeated => _seat != null;
        public bool IsCarrying => _carried != null;
        /// <summary>The last walk stopped short: an obstacle stood in the way for too long.</summary>
        public bool WasBlocked { get; private set; }
        public Vector3? LookAt { get; set; }

        private void Awake() =>
            _walker = new GroundWalker(transform, 1 | LayerMask.GetMask("Props"), LayerMask.GetMask("Player", "Interactable"), 0.3f, -0.4f);

        private void Start()
        {
            GameContext game = GameContext.Current;
            _view.Apply(CharacterLook.StartingOutfit(game.Assets.Characters.Apply(new LookPreset { Values = _appearance })));
            _animator = _view.Body.Animator;
            _placement = _view.Body.GetComponent<BodyPlacement>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _body = GetComponent<Collider>();
            _animator.SetBool("Grounded", true);
            _animator.SetFloat("CycleRate", 1f);
        }

        private void Update()
        {
            if (_animator == null || IsHidden) return;
            if (_seat == null) _walker.Step(Time.deltaTime, _pace, 160f, _facing);
            _animator.SetFloat(Speed, _seat != null ? 0f : _walker.Speed, 0.12f, Time.deltaTime);
            _placement.Grounded = _seat == null;
            _placement.GazeTarget = LookAt;
            HoldCarried();
        }

        /// <summary>Walks a route point after point. Stops, marked blocked, when a leg cannot be walked.</summary>
        public IEnumerator Walk(params Vector3[] route)
        {
            while (_animator == null) yield return null;
            WasBlocked = false;
            _facing = null;
            foreach (Vector3 point in route)
            {
                float limit = Time.time + 25f;
                _walker.GoTo(point);
                while (!_walker.HasArrived)
                {
                    if (_walker.GaveUp || Time.time > limit)
                    {
                        WasBlocked = true;
                        _walker.Stop();
                        yield break;
                    }
                    yield return null;
                }
            }
        }

        /// <summary>Puts the body at a place at once: only while nobody sees it (loading, or hidden).</summary>
        public void Place(Vector3 position, Quaternion rotation)
        {
            _walker?.Stop();
            transform.SetPositionAndRotation(position, rotation);
        }

        public void Face(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            _facing = d.sqrMagnitude > 1e-4f ? d : (Vector3?)null;
        }

        public void Work(bool on)
        {
            if (_animator != null) _animator.SetBool(Gathering, on);
        }

        /// <summary>Sits on a seat whose approach the body stands at; the seat must already be reserved for it.</summary>
        public IEnumerator SitOn(Seat seat)
        {
            while (_animator == null) yield return null;
            _walker.Stop();
            transform.rotation = seat.transform.rotation;
            _seat = seat;
            _animator.CrossFadeInFixedTime("Sit down", 0.15f, 0);
            yield return new WaitForSeconds(1.2f);
        }

        public IEnumerator StandUp()
        {
            if (_seat == null) yield break;
            _animator.CrossFadeInFixedTime("Stand up", 0.12f, 0);
            yield return new WaitForSeconds(0.9f);
            _seat = null;
            _animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            _view.transform.localPosition -= _seatOffset;
            _seatOffset = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_seat == null || IsHidden || !_animator.isInitialized) return;
            // The pelvis rests on the seat: the visible body moves, the walker's position stays in the aisle.
            Vector3 left = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            Vector3 right = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
            Vector3 goal = _seat.Surface + Vector3.up * 0.11f - (left + right) * 0.5f;
            Vector3 step = Vector3.MoveTowards(Vector3.zero, goal, Time.deltaTime * 1.8f);
            _view.transform.position += step;
            _seatOffset += _view.transform.parent.InverseTransformVector(step);
        }

        /// <summary>Takes a dish in both hands, held in front of the waist.</summary>
        public void Carry(Transform item)
        {
            _carried = item;
            item.SetParent(transform, true);
            HoldCarried();
        }

        /// <summary>Sets what is carried down at a point and lets go of it.</summary>
        public Transform PutDown(Vector3 point, Transform parent)
        {
            Transform item = _carried;
            _carried = null;
            _placement.LeftHand = _placement.RightHand = null;
            if (item == null) return null;
            item.SetParent(parent, true);
            item.SetPositionAndRotation(point, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            return item;
        }

        private void HoldCarried()
        {
            if (_carried == null) return;
            Vector3 front = transform.position + transform.forward * 0.36f + Vector3.up * 1.0f;
            _carried.SetPositionAndRotation(front, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            Quaternion palm = Quaternion.LookRotation(transform.forward, Vector3.up);
            _placement.LeftHand = new HandGoal(front - transform.right * 0.12f + Vector3.up * 0.01f, palm, 0.85f);
            _placement.RightHand = new HandGoal(front + transform.right * 0.12f + Vector3.up * 0.01f, palm, 0.85f);
        }

        /// <summary>Indoors or away: invisible and without collision.</summary>
        public void Show(bool visible)
        {
            IsHidden = !visible;
            _renderers ??= GetComponentsInChildren<Renderer>(true);
            _body ??= GetComponent<Collider>();
            foreach (Renderer part in _renderers) if (part != null && (_carried == null || !part.transform.IsChildOf(_carried))) part.enabled = visible;
            if (_body) _body.enabled = visible;
            if (visible && _animator != null) _view.Apply(_view.Look);
        }

        public void Say(AudioClip clip)
        {
            if (clip != null && _voice != null) _voice.PlayOneShot(clip);
        }
    }
}
