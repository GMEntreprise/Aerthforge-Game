using System;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>Hinged leaf driven by a <see cref="DoorState"/>. Swings away from whoever opens it and never pushes anyone.</summary>
    public sealed class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _doorId;
        [SerializeField] private Transform _hinge;
        [SerializeField] private BoxCollider _leaf;
        [SerializeField] private Transform _focus;
        [SerializeField] private float _angle = 100f;
        [SerializeField] private float _duration = 0.85f;
        [SerializeField] private bool _locked;
        [SerializeField] private LayerMask _bodies;
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _opening, _closing, _refused;

        private readonly Collider[] _hits = new Collider[4];
        private DoorState _state;
        private Quaternion _rest;
        private float _side = 1f;

        public DoorPhase Phase => _state.Phase;
        public float Progress => _state.Progress;
        public string PromptKey => _state.Phase == DoorPhase.Locked ? "interaction.door_locked" : _state.Progress > 0.5f ? "interaction.close_door" : "interaction.open_door";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => !_state.IsMoving;
        public float Duration => 0f;
        public InteractionGesture Gesture => _state.Phase == DoorPhase.Locked ? InteractionGesture.None : InteractionGesture.Use;

        private static WorldState World => GameContext.Current.State.World;

        private void Awake()
        {
            _rest = _hinge.localRotation;
            _state = new DoorState(_duration, World.Has(WorldFact.DoorOpen, _doorId), _locked);
            Pose(_state.Progress);
        }

        public void Unlock() => _state.Unlock();

        public bool Begin(InteractionAttempt attempt)
        {
            if (_state.IsMoving) return false;
            if (_state.Progress <= 0f) _side = Vector3.Dot(transform.forward, attempt.From - transform.position) >= 0f ? 1f : -1f;
            return true;
        }

        public InteractionReport Complete()
        {
            DoorResult result = _state.Interact();
            AudioClip sound = result == DoorResult.Locked ? _refused : result == DoorResult.Opening ? _opening : _closing;
            if (sound != null) _source.PlayOneShot(sound);
            return result == DoorResult.Locked ? new InteractionReport(false, "interaction.door_locked") : InteractionReport.Silent;
        }

        public void Cancel() { }

        private void Update()
        {
            if (!_state.IsMoving) return;
            float next = Mathf.Clamp01(_state.Progress + (_state.Phase == DoorPhase.Opening ? 1f : -1f) * Time.deltaTime / _duration);
            _state.Step(Time.deltaTime, IsBlockedAt(next));
            Pose(_state.Progress);
            if (_state.IsMoving) return;
            World.Set(WorldFact.DoorOpen, _doorId, _state.Phase == DoorPhase.Open);
        }

        private void Pose(float progress) => _hinge.localRotation = RotationAt(progress);

        private Quaternion RotationAt(float progress) => _rest * Quaternion.Euler(0f, _side * _angle * Mathf.SmoothStep(0f, 1f, progress), 0f);

        /// <summary>Tests the volume the leaf is about to occupy, before moving it there.</summary>
        private bool IsBlockedAt(float progress)
        {
            Quaternion turn = _hinge.parent.rotation * RotationAt(progress);
            Transform leaf = _leaf.transform;
            Vector3 local = _hinge.InverseTransformPoint(leaf.TransformPoint(_leaf.center));
            Quaternion relative = Quaternion.Inverse(_hinge.rotation) * leaf.rotation;
            Vector3 centre = _hinge.position + turn * Vector3.Scale(local, _hinge.lossyScale);
            Vector3 half = Vector3.Scale(_leaf.size, leaf.lossyScale) / 2f;
            return Physics.OverlapBoxNonAlloc(centre, new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z)), _hits, turn * relative, _bodies, QueryTriggerInteraction.Ignore) > 0;
        }
    }
}
