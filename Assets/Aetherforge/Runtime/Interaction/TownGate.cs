using Aetherforge.Domain.Life;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// Béthel's south gate (phase 1.6B): two leaves driven by one shared <see cref="GateState"/>, which also sets their
    /// collision and the prompt. The leaves test the volume they are about to sweep, ends included, before moving:
    /// someone there holds them at their angle; someone standing in their way is asked to step back before closing.
    /// Opened or closed from either side; the state is saved.
    /// </summary>
    public sealed class TownGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _id = "bethel.gate.south";
        [SerializeField] private Transform _leftHinge, _rightHinge;
        [SerializeField] private BoxCollider _leftLeaf, _rightLeaf;
        [SerializeField] private float _angle = 92f;
        [SerializeField] private float _duration = 3.2f;
        [SerializeField] private LayerMask _bodies;
        [SerializeField] private Transform _focus;
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _opening, _closing;

        private readonly Collider[] _hits = new Collider[8];
        private GateState _state;
        private Quaternion _leftRest, _rightRest;

        public GateState State => _state;
        public string Id => _id;
        public string PromptKey => _state.Phase == GatePhase.Open && !SweepIsClear() ? "gate.step_back" : _state.PromptKey ?? "gate.wait";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => !_state.IsMoving;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.Use;

        private void Awake()
        {
            // Closed is each hinge's own frame; the scene is saved with the leaves open, as they stand by day.
            _leftRest = _rightRest = Quaternion.identity;
            _state = GameContext.Current.State.Life.Gate(_id, _duration, openByDefault: true);
            Pose(_state.Progress);
        }

        public bool Begin(InteractionAttempt attempt) => attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range + 1.5f && !_state.IsMoving;

        public InteractionReport Complete()
        {
            GateCommand command = _state.Phase == GatePhase.Closed ? GateCommand.Open : GateCommand.Close;
            GateReply reply = _state.Request(command, command == GateCommand.Open || SweepIsClear());
            switch (reply)
            {
                case GateReply.Opening:
                    if (_opening) _source.PlayOneShot(_opening);
                    return InteractionReport.Silent;
                case GateReply.Closing:
                    if (_closing) _source.PlayOneShot(_closing);
                    return InteractionReport.Silent;
                case GateReply.StepBack: return new InteractionReport(false, "gate.step_back");
                case GateReply.Locked: return new InteractionReport(false, "gate.locked");
                default: return InteractionReport.Silent;
            }
        }

        public void Cancel() { }

        private void Update()
        {
            if (!_state.IsMoving && _state.Phase != GatePhase.Held) return;
            float next = Mathf.Clamp01(_state.Progress + _state.Heading * Time.deltaTime / _duration);
            _state.Step(Time.deltaTime, IsBlockedAt(next));
            Pose(_state.Progress);
        }

        private void Pose(float progress)
        {
            float a = _angle * Mathf.SmoothStep(0f, 1f, progress);
            _leftHinge.localRotation = _leftRest * Quaternion.Euler(0f, -a, 0f);
            _rightHinge.localRotation = _rightRest * Quaternion.Euler(0f, a, 0f);
        }

        /// <summary>Nobody stands anywhere the leaves pass between open and closed.</summary>
        public bool SweepIsClear()
        {
            for (float p = 0f; p <= 1.001f; p += 0.2f)
                if (IsBlockedAt(p)) return false;
            return true;
        }

        private bool IsBlockedAt(float progress)
        {
            float a = _angle * Mathf.SmoothStep(0f, 1f, progress);
            return Overlaps(_leftLeaf, _leftHinge, _leftRest * Quaternion.Euler(0f, -a, 0f)) || Overlaps(_rightLeaf, _rightHinge, _rightRest * Quaternion.Euler(0f, a, 0f));
        }

        private bool Overlaps(BoxCollider leaf, Transform hinge, Quaternion local)
        {
            Quaternion turn = hinge.parent.rotation * local;
            Vector3 centre = hinge.position + turn * Vector3.Scale(hinge.InverseTransformPoint(leaf.transform.TransformPoint(leaf.center)), hinge.lossyScale);
            Quaternion relative = Quaternion.Inverse(hinge.rotation) * leaf.transform.rotation;
            Vector3 half = Vector3.Scale(leaf.size, leaf.transform.lossyScale) / 2f;
            int count = Physics.OverlapBoxNonAlloc(centre, new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z)), _hits, turn * relative, _bodies, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!_hits[i].transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
