using System;
using Aetherforge.Character;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.Inventory;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using Random = System.Random;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// The player fishing at a spot. The rules (bite, strike, tension, catch once) belong to <see cref="FishingSession"/>;
    /// this component holds the rod by IK, floats the bob on the real water, draws the line and plays the sounds.
    /// Interact casts, strikes, and reels while held; Escape puts the rod away at any moment.
    /// </summary>
    public sealed class FishingController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerAnimationController _animation;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _rod;
        [SerializeField] private Transform _tip;
        [SerializeField] private Transform _float;
        [SerializeField] private LineRenderer _line;
        [SerializeField] private ParticleSystem _ripple;
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _cast, _bite, _reel, _catch;

        private FishingSession _session;
        private FishingSpot _spot;
        private float _sinceEnd = -1f, _reelSound;
        private const int LinePoints = 13;
        private const float CastDuration = 0.6f;
        private float _castTime;
        private readonly Vector3[] _linePoints = new Vector3[LinePoints];

        /// <summary>The catch went to the bag (item), the fish escaped, or the line snapped: text keys for the HUD.</summary>
        public event Action<string, ItemId?> Ended;

        public bool IsActive => _spot != null;
        public FishingSession Session => _session;
        public FishingSpot Spot => _spot;

        private static GameContext Game => GameContext.Current;

        private void Awake()
        {
            _line.positionCount = LinePoints;
            _line.widthMultiplier = 0.003f;
            Show(false);
        }

        /// <summary>Takes the rod out at the spot; nothing is cast yet.</summary>
        public void Begin(FishingSpot spot)
        {
            _spot = spot;
            _session = new FishingSession(Game.Assets.BuildFish(), Game.State.Inventory, new Random(), new FishingRules { Assisted = Game.Settings.IsOn(SettingId.FishingAssist) });
            _session.PhaseChanged += OnPhase;
            _motor.MovementLocked = true;
            _motor.JumpLocked = true;
            _sinceEnd = -1f;
            _castTime = CastDuration;
            Show(true);
            _float.gameObject.SetActive(false);
            _line.enabled = false;
        }

        /// <summary>The interact control: cast when ready, strike when the float dips.</summary>
        public void Press()
        {
            if (_session == null) return;
            switch (_session.Phase)
            {
                case FishingPhase.Caught when _session.HasCatchOnLine:
                    // The bag was full: try again, now that the player may have made room.
                    ItemId? kept = _session.Collect();
                    Ended?.Invoke(kept.HasValue ? "fishing.caught" : "fishing.full", _session.Fish.Item);
                    if (kept.HasValue) HideLine();
                    break;
                case FishingPhase.Idle:
                case FishingPhase.Caught:
                case FishingPhase.Failed:
                    var where = new FishingConditions { Water = _spot.Water, Hour = Game.State.Clock.Hour, Weather = Game.State.Weather.Current };
                    if (!_session.Cast(where))
                    {
                        Ended?.Invoke("fishing.nothing", null);
                        return;
                    }
                    Play(_cast);
                    _castTime = 0f;
                    _float.gameObject.SetActive(true);
                    _line.enabled = true;
                    break;
                case FishingPhase.Bite:
                    _session.Hook();
                    break;
            }
        }

        /// <summary>Reels in and puts the rod away, whatever the moment; nothing is gained, and a fish waiting
        /// on the line for room in the bag is released.</summary>
        public bool Stop()
        {
            if (_spot == null) return false;
            _session.PhaseChanged -= OnPhase;
            _session.Cancel();
            _session = null;
            _spot = null;
            Show(false);
            _motor.MovementLocked = false;
            _motor.JumpLocked = false;
            _animation.Placement.LeftHand = _animation.Placement.RightHand = null;
            _animation.FishingGaze = null;
            _animation.SetGrip(0f, 0f);
            return true;
        }

        private void OnDisable() => Stop();

        private void OnPhase(FishingPhase phase)
        {
            switch (phase)
            {
                case FishingPhase.Bite:
                    Play(_bite);
                    if (_ripple != null)
                    {
                        _ripple.transform.position = _spot.Target + Vector3.up * 0.01f;
                        _ripple.Play();
                    }
                    break;
                case FishingPhase.Caught:
                    ItemId? fish = _session.Collect();
                    Play(_catch);
                    Game.State.Tutorials.Report(TutorialAction.Fished);
                    Ended?.Invoke(fish.HasValue ? "fishing.caught" : "fishing.full", fish ?? _session.Fish?.Item);
                    _sinceEnd = 0f;
                    break;
                case FishingPhase.Failed:
                    Ended?.Invoke(_session.Tension >= 0.99f ? "fishing.snapped" : "fishing.escaped", null);
                    _sinceEnd = 0f;
                    break;
            }
        }

        private void Update()
        {
            if (_session == null) return;
            // After a catch or an escape the line comes in, unless a fish waits on it for room in the bag.
            if (_sinceEnd >= 0f && (_sinceEnd += Time.deltaTime) > 1.5f)
            {
                _sinceEnd = -1f;
                if (!_session.HasCatchOnLine) HideLine();
            }
            bool reeling = _session.Phase == FishingPhase.Reeling && _input.InteractHeld;
            _session.Tick(Time.deltaTime, reeling);
            if (reeling && (_reelSound -= Time.deltaTime) <= 0f)
            {
                Play(_reel);
                _reelSound = 0.5f;
            }
            _motor.FaceTowards(_spot.Target);
            _castTime += Time.deltaTime;
            Vector3 forward = Vector3.ProjectOnPlane(_spot.Target - _motor.transform.position, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = _motor.transform.forward;
            PoseRod(forward, Vector3.Cross(Vector3.up, forward));
        }

        // Called before Animator IK. The rod and grip targets share the same world pose.
        private void PoseRod(Vector3 forward, Vector3 right)
        {
            float scale = _animation.View.transform.lossyScale.y;
            float cast = Mathf.Clamp01(_castTime / CastDuration);
            float swing = Mathf.Sin(cast * Mathf.PI * 2f) * (1f - cast);
            float pull = _session.Phase == FishingPhase.Reeling ? _session.Tension : 0f;
            float dip = _session.Phase == FishingPhase.Bite ? -0.07f : 0f;
            float breath = Mathf.Sin(Time.time * 1.65f) * 0.007f;
            Vector3 grip = _motor.transform.position + (Vector3.up * (1.13f + breath + swing * 0.12f)
                + forward * (0.25f - swing * 0.14f) + right * 0.16f) * scale;
            grip = WithinReach(grip);
            Vector3 along = (forward - right * 0.45f + Vector3.up * (0.24f + swing * 1.35f + pull * 0.18f + dip)).normalized;
            Quaternion hold = Quaternion.LookRotation(along, Vector3.up);
            _rod.SetPositionAndRotation(grip, hold);
            // Hand positions only, on the grip: imposed ±90° hand rotations twisted the wrists (106° once the relaxed
            // idle changed the arms' base pose). The wrists now follow the forearms.
            _animation.Placement.RightHand = new HandGoal(grip);
            _animation.Placement.LeftHand = new HandGoal(grip + along * (0.26f * scale));
            _animation.SetGrip(0.85f, 0.7f);
            _animation.FishingGaze = _spot.Target;
        }

        /// <summary>
        /// Keeps the grip where this body's right hand can actually hold it: the realistic Aubin's arms are shorter
        /// than the modular body's, and at the top of the cast the hand fell 14 cm short of the rod.
        /// </summary>
        private Vector3 WithinReach(Vector3 grip)
        {
            Animator body = _animation.Placement != null ? _animation.Placement.GetComponent<Animator>() : null;
            if (body == null || !body.isHuman) return grip;
            Transform shoulder = body.GetBoneTransform(HumanBodyBones.RightUpperArm), elbow = body.GetBoneTransform(HumanBodyBones.RightLowerArm), hand = body.GetBoneTransform(HumanBodyBones.RightHand);
            float reach = (Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, hand.position)) * 0.93f;
            Vector3 offset = grip - shoulder.position;
            return offset.magnitude <= reach ? grip : shoulder.position + offset.normalized * reach;
        }

        private void LateUpdate()
        {
            if (_spot == null) return;
            Transform body = _motor.transform;
            Vector3 toWater = _spot.Target - body.position;
            toWater.y = 0f;
            Vector3 forward = toWater.sqrMagnitude > 0.01f ? toWater.normalized : body.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            if (!_float.gameObject.activeSelf) return;
            // The float rides the water, dips on a bite, and comes in as the fish is reeled.
            Vector3 target = _spot.Target;
            float bob = Mathf.Sin(Time.time * 2.3f) * 0.012f;
            FishingPhase phase = _session.Phase;
            if (phase == FishingPhase.Bite) bob -= 0.05f + Mathf.Sin(Time.time * 18f) * 0.02f;
            if (phase == FishingPhase.Reeling) target = Vector3.Lerp(_spot.Target, _spot.Stand + forward * 0.8f + Vector3.up * (_spot.Target.y - _spot.Stand.y), _session.Progress) + right * Mathf.Sin(Time.time * 3f) * 0.3f * _session.Tension;
            _float.position = target + Vector3.up * bob;
            Vector3 tip = _tip.position;
            Vector3 bobber = _float.position;
            float slack = Mathf.Min(0.35f, Vector3.Distance(tip, bobber) * 0.1f)
                * (1f - (_session.Phase == FishingPhase.Reeling ? _session.Tension : 0f));
            for (int i = 0; i < _linePoints.Length; i++)
            {
                float t = (float)i / (_linePoints.Length - 1);
                Vector3 point = Vector3.Lerp(tip, bobber, t);
                point.y = Mathf.Max(_spot.Target.y, point.y - slack * (4f * t * (1f - t)));
                _linePoints[i] = point;
            }
            _linePoints[0] = tip;
            _linePoints[^1] = bobber;
            _line.SetPositions(_linePoints);
        }

        private void HideLine()
        {
            _float.gameObject.SetActive(false);
            _line.enabled = false;
        }

        private void Show(bool visible)
        {
            if (_rod != null) _rod.gameObject.SetActive(visible);
            if (_float != null) _float.gameObject.SetActive(visible);
            if (_line != null) _line.enabled = visible;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && _source != null) _source.PlayOneShot(clip, 0.8f);
        }
    }
}
