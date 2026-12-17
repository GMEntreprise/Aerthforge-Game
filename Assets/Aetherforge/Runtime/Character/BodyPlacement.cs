using System;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// Plants the feet on real ground and turns the head. Runs inside the Animator's IK pass, so it
    /// corrects the animation instead of fighting it. Contact weight comes from the animated foot height.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class BodyPlacement : MonoBehaviour
    {
        private const float ContactHeight = 0.05f, SwingHeight = 0.16f;

        [SerializeField] private LayerMask _ground = 1;
        [SerializeField] private float _reach = 0.45f;
        [SerializeField] private float _maxPelvisDrop = 0.32f;
        [SerializeField] private float _smoothTime = 0.07f;

        private readonly float[] _offset = new float[2], _offsetVelocity = new float[2];
        private readonly Vector3[] _normal = { Vector3.up, Vector3.up };
        private readonly bool[] _planted = new bool[2];
        private Animator _animator;
        private float _weight, _pelvis, _pelvisVelocity, _gaze;
        private Vector3 _gazePoint;

        /// <summary>Left 0, right 1, with what is under that foot.</summary>
        public event Action<int, Collider> FootPlanted;

        /// <summary>Off in the air, in the creator and for distant characters.</summary>
        public bool Grounded { get; set; }

        public Vector3? GazeTarget { get; set; }
        /// <summary>How much the spine follows the gaze, to lean over something; 0 turns the head only.</summary>
        public float LookBody { get; set; }
        public bool HeadOnlyGaze { get; set; }

        /// <summary>Where each hand should go (carrying, drinking, a door handle), or null to follow the animation.</summary>
        public HandGoal? LeftHand { get; set; }
        public HandGoal? RightHand { get; set; }

        /// <summary>Largest distance between a planted sole and the ground, for verification.</summary>
        public float ContactError { get; private set; }

        private void Awake() => _animator = GetComponent<Animator>();

        private void OnDisable()
        {
            _weight = _pelvis = _pelvisVelocity = _gaze = 0f;
            for (int i = 0; i < 2; i++) _offset[i] = _offsetVelocity[i] = 0f;
        }

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || Time.deltaTime <= 0f) return;
            _weight = Mathf.MoveTowards(_weight, Grounded ? 1f : 0f, Time.deltaTime / (Grounded ? 0.12f : 0.06f));
            PlaceFeet();
            Reach(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, LeftHand, ref _hands[0], ref _handGoals[0], -1f);
            Reach(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, RightHand, ref _hands[1], ref _handGoals[1], 1f);
            Gaze();
        }

        private readonly float[] _hands = new float[2];
        private readonly HandGoal[] _handGoals = new HandGoal[2];

        /// <summary>Eases a hand onto its goal and back; the elbow is kept low and outward, as a relaxed arm.</summary>
        private void Reach(AvatarIKGoal goal, AvatarIKHint hint, HandGoal? wanted, ref float weight, ref HandGoal last, float side)
        {
            if (wanted.HasValue) last = wanted.Value;
            weight = Mathf.MoveTowards(weight, wanted.HasValue ? 1f : 0f, Time.deltaTime / 0.22f);
            float eased = weight * weight * (3f - 2f * weight) * last.Weight;
            _animator.SetIKPositionWeight(goal, eased);
            _animator.SetIKRotationWeight(goal, last.Rotation.HasValue ? eased : 0f);
            _animator.SetIKHintPositionWeight(hint, eased * 0.6f);
            if (eased <= 0f) return;
            _animator.SetIKPosition(goal, last.Position);
            if (last.Rotation.HasValue) _animator.SetIKRotation(goal, last.Rotation.Value);
            Transform body = transform;
            _animator.SetIKHintPosition(hint, body.position + body.up * 1.0f + body.right * (side * 0.45f) - body.forward * 0.1f);
        }

        private void PlaceFeet()
        {
            if (_weight <= 0f)
            {
                SetGoal(AvatarIKGoal.LeftFoot, 0f);
                SetGoal(AvatarIKGoal.RightFoot, 0f);
                _planted[0] = _planted[1] = false;
                return;
            }
            float root = transform.position.y;
            ContactError = 0f;
            float lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                AvatarIKGoal goal = i == 0 ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                Vector3 animated = _animator.GetIKPosition(goal);
                float height = animated.y - root - SoleHeight(i);
                float contact = 1f - Mathf.InverseLerp(ContactHeight, SwingHeight, height);

                float target = 0f;
                Vector3 normal = Vector3.up;
                Collider surface = null;
                var ray = new Ray(new Vector3(animated.x, root + _reach, animated.z), Vector3.down);
                if (Physics.Raycast(ray, out RaycastHit hit, _reach * 2f, _ground, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
                {
                    target = hit.point.y - root;
                    normal = hit.normal;
                    surface = hit.collider;
                }
                _offset[i] = Mathf.SmoothDamp(_offset[i], target, ref _offsetVelocity[i], _smoothTime);
                _normal[i] = Vector3.Slerp(_normal[i], normal, 1f - Mathf.Exp(-Time.deltaTime / _smoothTime));
                lowest = Mathf.Min(lowest, _offset[i]);
                Announce(i, contact, surface);
                if (contact > 0.9f) ContactError = Mathf.Max(ContactError, Mathf.Abs(_offset[i] - target));

                // Feet in swing still clear a higher step, but are not pulled down to a lower one.
                float lift = _offset[i] > 0f ? _offset[i] : _offset[i] * contact;
                _animator.SetIKPosition(goal, animated + Vector3.up * lift);
                Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, _normal[i]), contact);
                _animator.SetIKRotation(goal, tilt * _animator.GetIKRotation(goal));
                SetGoal(goal, _weight);
            }
            _pelvis = Mathf.SmoothDamp(_pelvis, Mathf.Max(lowest, -_maxPelvisDrop), ref _pelvisVelocity, _smoothTime * 1.4f);
            _animator.bodyPosition += Vector3.up * (_pelvis * _weight);
        }

        private void Announce(int foot, float contact, Collider surface)
        {
            if (_planted[foot])
            {
                if (contact < 0.35f) _planted[foot] = false;
            }
            else if (contact > 0.8f)
            {
                _planted[foot] = true;
                FootPlanted?.Invoke(foot, surface);
            }
        }

        /// <summary>
        /// The point looked at, brought within a natural pitch of the eyes: 15° down to 20° up. He may turn his head
        /// towards something at his feet, not stare down at it (17/12 13.53: head bowed 36°, PostureIdleTests).
        /// </summary>
        private Vector3 Comfortable(Vector3 point)
        {
            Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) return point;
            Vector3 to = point - head.position;
            Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
            float distance = Mathf.Max(flat.magnitude, 0.5f);
            float pitch = Mathf.Clamp(Mathf.Atan2(to.y, distance) * Mathf.Rad2Deg, -15f, 20f);
            Vector3 along = flat.sqrMagnitude > 1e-4f ? flat.normalized : transform.forward;
            return head.position + along * distance + Vector3.up * (Mathf.Tan(pitch * Mathf.Deg2Rad) * distance);
        }

        private void Gaze()
        {
            _gaze = Mathf.MoveTowards(_gaze, GazeTarget.HasValue ? 1f : 0f, Time.deltaTime * 2.2f);
            if (GazeTarget.HasValue) _gazePoint = _gaze < 0.02f ? GazeTarget.Value : Vector3.Lerp(_gazePoint, GazeTarget.Value, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            float eased = _gaze * _gaze * (3f - 2f * _gaze);
            _animator.SetLookAtWeight(eased, HeadOnlyGaze ? 0f : Mathf.Max(0.12f, LookBody), 0.75f, 0f, 0.62f);
            if (_gaze > 0f) _animator.SetLookAtPosition(Comfortable(_gazePoint));
        }

        private float SoleHeight(int foot) => (foot == 0 ? _animator.leftFeetBottomHeight : _animator.rightFeetBottomHeight) * transform.lossyScale.y;

        private void SetGoal(AvatarIKGoal goal, float weight)
        {
            _animator.SetIKPositionWeight(goal, weight);
            _animator.SetIKRotationWeight(goal, weight);
        }
    }

    /// <summary>A target for one hand, in world space.</summary>
    public struct HandGoal
    {
        public Vector3 Position;
        public Quaternion? Rotation;
        public float Weight;

        public HandGoal(Vector3 position, Quaternion? rotation = null, float weight = 1f)
        {
            Position = position;
            Rotation = rotation;
            Weight = weight;
        }
    }
}
