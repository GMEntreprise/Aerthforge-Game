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
        private FishingPhase _lastPhase;

        /// <summary>The catch went to the bag (item), the fish escaped, or the line snapped: text keys for the HUD.</summary>
        public event Action<string, ItemId?> Ended;

        public bool IsActive => _spot != null;
        public FishingSession Session => _session;
        public FishingSpot Spot => _spot;

        private static GameContext Game => GameContext.Current;

        private void Awake() => Show(false);

        /// <summary>Takes the rod out at the spot; nothing is cast yet.</summary>
        public void Begin(FishingSpot spot)
        {
            _spot = spot;
            _session = new FishingSession(Game.Assets.BuildFish(), Game.State.Inventory, new Random(), new FishingRules { Assisted = Game.Settings.IsOn(SettingId.FishingAssist) });
            _session.PhaseChanged += OnPhase;
            _motor.MovementLocked = true;
            _motor.JumpLocked = true;
            _lastPhase = FishingPhase.Idle;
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
                    _animation.PlayUse();
                    _float.gameObject.SetActive(true);
                    _line.enabled = true;
                    break;
                case FishingPhase.Waiting:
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
        }

        private void LateUpdate()
        {
            if (_spot == null) return;
            Transform body = _motor.transform;
            Vector3 toWater = _spot.Target - body.position;
            toWater.y = 0f;
            Vector3 forward = toWater.sqrMagnitude > 0.01f ? toWater.normalized : body.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            // The rod rises in front of the body, held by both hands along its butt.
            Vector3 grip = body.position + Vector3.up * 1.0f + forward * 0.3f + right * 0.12f;
            Vector3 along = (forward + Vector3.up * 0.75f).normalized;
            _rod.SetPositionAndRotation(grip, Quaternion.LookRotation(along, Vector3.up));
            Quaternion hold = Quaternion.LookRotation(along, Vector3.up);
            _animation.Placement.RightHand = new HandGoal(grip, hold * Quaternion.Euler(0f, 0f, -90f));
            _animation.Placement.LeftHand = new HandGoal(grip + along * 0.32f, hold * Quaternion.Euler(0f, 0f, 90f));
            _animation.SetGrip(0.85f, 0.85f);

            if (!_float.gameObject.activeSelf) return;
            // The float rides the water, dips on a bite, and comes in as the fish is reeled.
            Vector3 target = _spot.Target;
            float bob = Mathf.Sin(Time.time * 2.3f) * 0.012f;
            FishingPhase phase = _session.Phase;
            if (phase == FishingPhase.Bite) bob -= 0.05f + Mathf.Sin(Time.time * 18f) * 0.02f;
            if (phase == FishingPhase.Reeling) target = Vector3.Lerp(_spot.Target, _spot.Stand + forward * 0.8f + Vector3.up * (_spot.Target.y - _spot.Stand.y), _session.Progress) + right * Mathf.Sin(Time.time * 3f) * 0.3f * _session.Tension;
            _float.position = target + Vector3.up * bob;
            _line.SetPosition(0, _tip.position);
            _line.SetPosition(1, _float.position);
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
