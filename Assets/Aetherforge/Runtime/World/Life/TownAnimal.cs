using Aetherforge.Domain.Life;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// A town animal (phase 1.7G): the stable's dog, the inn's cat. Walks on the town's NavMesh (AI Navigation) around
    /// its home, keeps away from hooves, looks for a dry place under a roof in the rain, and comes closer to a player it
    /// trusts. Its identity, place and bond belong to the shared <see cref="TownLife.Animals"/>, so they survive saving
    /// and reloading and are never duplicated.
    /// </summary>
    public sealed class TownAnimal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _id;
        [SerializeField] private string _promptKey;
        [SerializeField] private Transform _home;
        [SerializeField] private Transform _dryPlace;
        [SerializeField] private float _range = 5f;
        [SerializeField] private float _hoofDistance = 4f;
        [SerializeField] private bool _approaches;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _focus;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private HorseState _state;
        private Horse _horse;
        private Transform _player;
        private RainLife _rain;
        private float _nextDecision;
        private System.Random _random;

        private static TownLife Life => GameContext.Current.State.Life;
        public string Id => _id;
        public HorseState State => _state;
        public bool IsFleeing { get; private set; }

        public string PromptKey => _promptKey;
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => isActiveAndEnabled;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;

        private void Start()
        {
            _random = new System.Random(_id.GetHashCode());
            _state = Life.Animals.Add(_id, _home.name);
            _horse = FindAnyObjectByType<Horse>();
            _player = FindAnyObjectByType<Character.PlayerMotor>()?.transform;
            _rain = FindAnyObjectByType<RainLife>();
            // Back where it was, or home; always onto the NavMesh, never in the air or in a wall.
            Vector3 start = _state.AtBox ? _home.position : new Vector3(_state.X, _home.position.y, _state.Z);
            if (NavMesh.SamplePosition(start, out NavMeshHit hit, 3f, NavMesh.AllAreas)) _agent.Warp(hit.position);
            else _agent.Warp(_home.position);
        }

        public bool Begin(InteractionAttempt attempt) => attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;

        /// <summary>A gentle hand: trust grows slowly, never by repetition alone.</summary>
        public InteractionReport Complete()
        {
            _state.Bond.Pet(Time.time);
            return InteractionReport.Silent;
        }

        public void Cancel() { }

        private void Update()
        {
            if (_state == null || !_agent.isOnNavMesh) return;
            _animator.SetFloat(Speed, _agent.velocity.magnitude, 0.1f, Time.deltaTime);
            _state.X = transform.position.x;
            _state.Z = transform.position.z;
            _state.Bond.Calm(Time.deltaTime);
            if (Time.time < _nextDecision) return;
            _nextDecision = Time.time + 0.5f + (float)_random.NextDouble() * 0.5f;

            // Hooves first: a horse on the move nearby sends it away, to a point beyond, on the mesh.
            IsFleeing = false;
            if (_horse != null)
            {
                Vector3 away = transform.position - _horse.transform.position;
                away.y = 0f;
                if (away.magnitude < _hoofDistance && _horse.Gait > HorseGait.Halt)
                {
                    IsFleeing = true;
                    _state.Bond.Startle(0.5f);
                    GoTo(transform.position + away.normalized * (_hoofDistance + 2f), 2.4f);
                    return;
                }
            }
            if (_rain != null && _rain.Rain > 0.5f && _dryPlace != null)
            {
                GoTo(_dryPlace.position, 1.2f);
                return;
            }
            // A friend: comes to sit near the player once trust is there.
            if (_approaches && _player != null && _state.Bond.Trust > 0.12f && (_player.position - transform.position).sqrMagnitude < 12f * 12f)
            {
                GoTo(_player.position - (_player.position - transform.position).normalized * 1.3f, 1.4f);
                return;
            }
            if (!_agent.hasPath || _agent.remainingDistance < 0.3f)
            {
                if (_random.NextDouble() < 0.35) return;
                Vector2 wander = new Vector2((float)_random.NextDouble() - 0.5f, (float)_random.NextDouble() - 0.5f) * 2f * _range;
                GoTo(_home.position + new Vector3(wander.x, 0f, wander.y), 0.8f);
            }
        }

        private void GoTo(Vector3 point, float speed)
        {
            _agent.speed = speed;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) _agent.SetDestination(hit.position);
        }
    }
}
