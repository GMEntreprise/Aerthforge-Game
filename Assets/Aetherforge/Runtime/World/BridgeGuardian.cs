using System;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Creatures;
using Aetherforge.Interaction;
using Aetherforge.Session;
using UnityEngine;
using Random = System.Random;

namespace Aetherforge.World
{
    /// <summary>Elwen. Performs the routine decided by <see cref="GuardianRoutine"/> and can be spoken to.</summary>
    public sealed class BridgeGuardian : MonoBehaviour, IInteractable, ISpeaker
    {
        private static readonly int Speed = Animator.StringToHash("Speed"), CycleRate = Animator.StringToHash("CycleRate"), Talking = Animator.StringToHash("Talking"),
            Greet = Animator.StringToHash("Greet"), Grounded = Animator.StringToHash("Grounded"), Observing = Animator.StringToHash("Observing");
        private const float DecisionInterval = 0.2f, FarAway = 45f;

        [SerializeField] private CharacterView _view;
        [SerializeField] private Transform _player;
        [SerializeField] private string _nameKey = "npc.elwen";
        [SerializeField] private string _promptKey = "interaction.talk_elwen";
        /// <summary>field=value pairs, like a creator preset.</summary>
        [SerializeField] private string[] _appearance = Array.Empty<string>();
        [SerializeField] private Vector3[] _waypoints = Array.Empty<Vector3>();
        /// <summary>Where she looks when she observes, one per waypoint.</summary>
        [SerializeField] private Vector3[] _views = Array.Empty<Vector3>();
        [SerializeField] private LayerMask _ground = 1;
        [SerializeField] private LayerMask _bodies;
        [SerializeField] private float _pace = 1.25f;
        [SerializeField] private float _eyeHeight = 1.5f;

        private GuardianRoutine _routine;
        private GroundWalker _walker;
        private BodyPlacement _placement;
        private Animator _animator;
        private GuardianPhase _phase;
        private float _sinceDecision;

        public string NameKey => _nameKey;
        public GuardianPhase Phase => _routine.Phase;
        public float CurrentSpeed => _walker.Speed;
        public Vector3 Face => _animator != null && _animator.isHuman && _animator.GetBoneTransform(HumanBodyBones.Head) is Transform head
            ? head.position : transform.position + Vector3.up * _eyeHeight;

        public string PromptKey => _promptKey;
        public Vector3 FocusPoint => transform.position + Vector3.up * 1.3f;
        public bool IsAvailable => Phase != GuardianPhase.Dialogue;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;

        private void Start()
        {
            CharacterLibrary library = GameContext.Current.Assets.Characters;
            _view.PostureIdentity = "elwen";
            _view.Apply(CharacterLook.StartingOutfit(library.Apply(new LookPreset { Values = _appearance })));
            _animator = _view.Body.Animator;
            _placement = _view.Body.GetComponent<BodyPlacement>();
            _routine = new GuardianRoutine(_waypoints.Length, new Random());
            _walker = new GroundWalker(transform, _ground, _bodies, 0.32f, -0.4f);
            _animator.SetBool(Grounded, true);
        }

        public bool Begin(InteractionAttempt attempt) => IsAvailable;

        public InteractionReport Complete()
        {
            _routine.BeginDialogue();
            return InteractionReport.Silent;
        }

        public void Cancel() { }

        public void EndDialogue() => _routine.EndDialogue();

        private void Update()
        {
            float distance = Vector3.Distance(_player.position, transform.position);
            _sinceDecision += Time.deltaTime;
            if (_sinceDecision >= DecisionInterval || _routine.Phase != _phase)
            {
                _routine.Step(_sinceDecision, distance, _walker.HasArrived);
                _sinceDecision = 0f;
                if (_routine.Phase != _phase) Enter(_routine.Phase);
            }

            bool attentive = _phase == GuardianPhase.GreetPlayer || _phase == GuardianPhase.Dialogue;
            Vector3? facing = attentive ? _player.position - transform.position : _phase == GuardianPhase.ObserveEnvironment ? _views[_routine.Waypoint] - transform.position : (Vector3?)null;
            _walker.Step(Time.deltaTime, _pace, 150f, facing);

            bool turning = _walker.Speed < 0.2f && Mathf.Abs(_walker.TurnRate) > 25f;
            float speed = Mathf.Max(_walker.Speed, turning ? 0.6f : 0f);
            _animator.SetFloat(Speed, speed, 0.1f, Time.deltaTime);
            _animator.SetFloat(CycleRate, speed > 0.3f ? 1f / _view.transform.lossyScale.y : 1f);
            _placement.ActualSpeed = _walker.Speed;
            _placement.GazeForward = transform.forward;
            _placement.Grounded = distance < FarAway;
            _placement.GazeTarget = attentive || distance < 4f && InFront(_player.position) ? _player.position + Vector3.up * 1.5f : (Vector3?)null;
        }

        private bool InFront(Vector3 point) => Vector3.Dot(transform.forward, (point - transform.position).normalized) > 0.1f;

        private void Enter(GuardianPhase phase)
        {
            _phase = phase;
            if (phase == GuardianPhase.WalkToPoint) _walker.GoTo(_waypoints[_routine.Waypoint]);
            else _walker.Stop();
            if (phase == GuardianPhase.GreetPlayer) _animator.SetTrigger(Greet);
            _animator.SetBool(Talking, phase == GuardianPhase.Dialogue);
            _animator.SetBool(Observing, phase == GuardianPhase.ObserveEnvironment);
        }
    }
}
