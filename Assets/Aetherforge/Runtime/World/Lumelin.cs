using Aetherforge.Character;
using Aetherforge.Domain.Creatures;
using Aetherforge.Domain.Movement;
using UnityEngine;
using Random = System.Random;

namespace Aetherforge.World
{
    /// <summary>Body of the small forest creature. Its temperament lives in <see cref="LumelinBrain"/>.</summary>
    public sealed class Lumelin : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed"), Resting = Animator.StringToHash("Resting"), Alert = Animator.StringToHash("Alert");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private const float DecisionInterval = 0.15f;

        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _head;
        [SerializeField] private Renderer _tail;
        [SerializeField] private Light _glow;
        [SerializeField] private PlayerMotor _player;
        [SerializeField] private float _territory = 9f;
        [SerializeField] private LayerMask _ground = 1;
        [SerializeField] private LayerMask _bodies;
        [SerializeField] private AudioSource _voice;
        [SerializeField] private AudioClip[] _calls;
        [SerializeField] private AudioClip[] _steps;

        private readonly Random _random = new Random();
        private LumelinBrain _brain;
        private GroundWalker _walker;
        private MaterialPropertyBlock _block;
        private Color _emission;
        private Vector3 _home, _previousPlayer;
        private LumelinPhase _phase;
        private float _sinceDecision, _still, _stride, _gaze, _light = 1f;
        private Quaternion _look = Quaternion.identity;

        public LumelinPhase Phase => _brain.Phase;
        public Vector3 Home => _home;
        public float Territory => _territory;

        private void Start()
        {
            _brain = new LumelinBrain(_random);
            _walker = new GroundWalker(transform, _ground, _bodies, 0.2f, -0.35f);
            _home = transform.position;
            _block = new MaterialPropertyBlock();
            _emission = _tail.sharedMaterial.GetColor(Emission);
        }

        private void Update()
        {
            Vector3 offset = _player.transform.position - transform.position;
            float distance = offset.magnitude;
            _still = _player.Speed < 0.1f ? _still + Time.deltaTime : 0f;
            _sinceDecision += Time.deltaTime;
            if (_sinceDecision >= DecisionInterval)
            {
                _brain.Step(_sinceDecision, new PlayerSense(distance, _player.Speed, _player.Posture == Posture.Crouching, _still), _walker.HasArrived);
                _sinceDecision = 0f;
                bool cornered = _phase == LumelinPhase.MoveAway && _walker.HasArrived && distance < 3.5f && _player.Speed > 1f;
                if (_brain.Phase != _phase || cornered) Enter(_brain.Phase, offset);
            }

            float pace = _phase == LumelinPhase.MoveAway ? 4.2f : _phase == LumelinPhase.ApproachCuriously ? 0.6f : 1.1f;
            _walker.Step(Time.deltaTime, pace, _phase == LumelinPhase.MoveAway ? 420f : 170f, _phase == LumelinPhase.ObservePlayer ? offset : (Vector3?)null);
            _animator.SetFloat(Speed, Mathf.Max(_walker.Speed, Mathf.Abs(_walker.TurnRate) > 30f ? 0.4f : 0f), 0.08f, Time.deltaTime);

            _stride += _walker.Speed * Time.deltaTime;
            if (_stride > 0.55f)
            {
                _stride = 0f;
                _voice.PlayOneShot(_steps[_random.Next(_steps.Length)], 0.12f);
            }
            Glow(distance);
        }

        private void Enter(LumelinPhase phase, Vector3 toPlayer)
        {
            _phase = phase;
            _animator.SetBool(Resting, phase == LumelinPhase.Rest);
            _animator.SetBool(Alert, phase == LumelinPhase.ObservePlayer);
            switch (phase)
            {
                case LumelinPhase.Wander: Travel(_home, _territory); break;
                case LumelinPhase.MoveAway:
                    Call(1.15f);
                    Vector3 away = transform.position - new Vector3(toPlayer.x, 0f, toPlayer.z).normalized * 6f;
                    // Never flees further than its own clearing, so that it can always be found again.
                    Travel(_home + Vector3.ClampMagnitude(away - _home, _territory * 1.2f), 3f);
                    break;
                case LumelinPhase.ApproachCuriously:
                    Call(1f);
                    Vector3 near = _player.transform.position - toPlayer.normalized * 1.9f;
                    if (Vector3.Distance(near, _home) < _territory * 1.5f && _walker.IsPathClear(near)) _walker.GoTo(near);
                    else _walker.Stop();
                    break;
                default: _walker.Stop(); break;
            }
        }

        private void Travel(Vector3 centre, float radius)
        {
            if (Domain.Creatures.Territory.TryPick(new PlanarVector(centre.x, centre.z), radius, _random,
                p => _walker.IsPathClear(new Vector3(p.X, transform.position.y, p.Z)), out PlanarVector target)) _walker.GoTo(new Vector3(target.X, transform.position.y, target.Z));
            else _walker.Stop();
        }

        private void Call(float pitch)
        {
            _voice.pitch = pitch * (0.94f + 0.12f * (float)_random.NextDouble());
            _voice.PlayOneShot(_calls[_random.Next(_calls.Length)], 0.5f);
        }

        private void Glow(float distance)
        {
            float target = _phase == LumelinPhase.Rest ? 0.45f : _phase == LumelinPhase.ObservePlayer || _phase == LumelinPhase.ApproachCuriously ? 1.7f : 1f;
            _light = Mathf.MoveTowards(_light, target, Time.deltaTime * 0.8f);
            if (distance > 30f) return;
            float level = _light * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.2f));
            _block.SetColor(Emission, _emission * level);
            _tail.SetPropertyBlock(_block);
            _glow.intensity = 0.28f * level;
        }

        /// <summary>The head follows the player after the animation, within what a neck allows.</summary>
        private void LateUpdate()
        {
            bool curious = _phase == LumelinPhase.ObservePlayer || _phase == LumelinPhase.ApproachCuriously;
            _gaze = Mathf.MoveTowards(_gaze, curious ? 1f : 0f, Time.deltaTime * 2.5f);
            if (_gaze <= 0f) return;
            Vector3 target = _player.transform.position + Vector3.up * (_player.Posture == Posture.Crouching ? 0.95f : 1.5f) - _head.position;
            Vector3 limited = Vector3.RotateTowards(transform.forward, target.normalized, 60f * Mathf.Deg2Rad, 0f);
            _look = Quaternion.Slerp(_look, Quaternion.FromToRotation(transform.forward, limited), 1f - Mathf.Exp(-Time.deltaTime * 6f));
            _head.rotation = Quaternion.Slerp(Quaternion.identity, _look, _gaze) * _head.rotation;
        }
    }
}
