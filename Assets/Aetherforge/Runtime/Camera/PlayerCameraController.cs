using Aetherforge.Character;
using Aetherforge.Session;
using Aetherforge.Settings;
using Unity.Cinemachine;
using UnityEngine;

namespace Aetherforge.CameraRig
{
    /// <summary>Drives the orbit of the Cinemachine camera. Runs before the brain's LateUpdate.</summary>
    public sealed class PlayerCameraController : MonoBehaviour
    {
        private const float RecentreDelay = 2.5f;

        [SerializeField] private CinemachineCamera _camera;
        [SerializeField] private CinemachineOrbitalFollow _orbit;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private Transform _target;
        [SerializeField] private float _mouseDegreesPerPixel = 0.12f;
        [SerializeField] private float _stickDegreesPerSecond = 170f;
        [SerializeField] private Vector2 _distanceRange = new Vector2(2.5f, 6.5f);
        [SerializeField] private float _zoomStep = 0.5f;
        [SerializeField] private float _zoomSmoothTime = 0.15f;
        [SerializeField] private float _standingHeight = 1.55f;
        [SerializeField] private float _crouchedHeight = 1.02f;
        [SerializeField] private float _sprintWidening = 4f;

        [Header("Conversation")]
        [SerializeField] private float _dialogueDistance = 3.1f;
        [SerializeField] private float _dialogueHeight = 0.98f;
        [SerializeField] private float _dialogueAngle = 58f;

        private Transform _partner;
        private float _dialogueYaw;
        private Vector3 _offset, _offsetVelocity;
        private GameSettings _settings;
        private float _distance, _preferredDistance, _zoomVelocity, _widening, _wideningVelocity, _sinceLook;

        /// <summary>Shows both speakers, from whichever side is closest to the current view. The view then stays where it is.</summary>
        public void Frame(Transform partner)
        {
            _partner = partner;
            if (partner == null) return;
            float line = Quaternion.LookRotation(partner.position - _motor.transform.position).eulerAngles.y, yaw = _orbit.HorizontalAxis.Value;
            float left = line - _dialogueAngle, right = line + _dialogueAngle;
            _dialogueYaw = Mathf.Abs(Mathf.DeltaAngle(yaw, left)) < Mathf.Abs(Mathf.DeltaAngle(yaw, right)) ? left : right;
        }

        private void Start()
        {
            _settings = GameContext.Current.Settings;
            _settings.Changed += ApplySettings;
            _distance = _preferredDistance = _settings[SettingId.CameraDistance];
            _offset = Vector3.up * _standingHeight;
            ApplySettings();
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= ApplySettings;
        }

        private void ApplySettings()
        {
            if (!Mathf.Approximately(_preferredDistance, _settings[SettingId.CameraDistance])) _distance = _preferredDistance = _settings[SettingId.CameraDistance];
            float damping = _settings[SettingId.CameraSmoothing] * 0.3f;
            _orbit.TrackerSettings.PositionDamping = new Vector3(damping, damping * 1.5f, damping);
            ApplyLens();
        }

        private void Update()
        {
            FollowPosture();
            Widen();
            _orbit.Radius = Mathf.SmoothDamp(_orbit.Radius, _partner != null ? _dialogueDistance : _distance, ref _zoomVelocity, _partner != null ? 0.35f : _zoomSmoothTime);
            if (_partner != null && !_settings.IsOn(SettingId.ReducedMotion)) TurnToSpeakers();
            if (!_input.GameplayEnabled) return;

            Vector2 look = _input.Look;
            look = _input.LookIsRate
                ? look * (_settings[SettingId.PadSensitivity] * _stickDegreesPerSecond * Time.deltaTime)
                : Vector2.Scale(look, new Vector2(_settings[SettingId.MouseX], _settings[SettingId.MouseY])) * _mouseDegreesPerPixel;
            if (_settings.IsOn(SettingId.InvertX)) look.x = -look.x;
            if (_settings.IsOn(SettingId.InvertY)) look.y = -look.y;
            _sinceLook = look.sqrMagnitude > 1e-4f ? 0f : _sinceLook + Time.deltaTime;

            InputAxis yaw = _orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + look.x + Recentring(yaw.Value));
            _orbit.HorizontalAxis = yaw;

            InputAxis pitch = _orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - look.y);
            _orbit.VerticalAxis = pitch;

            float zoom = _input.Zoom;
            if (Mathf.Abs(zoom) > 0.01f)
                _distance = Mathf.Clamp(_distance - Mathf.Sign(zoom) * _zoomStep, _distanceRange.x, _distanceRange.y);
        }

        /// <summary>Optional slow return behind a moving player. Never acts while the camera is being steered.</summary>
        private float Recentring(float yaw)
        {
            if (!_settings.IsOn(SettingId.Recentre) || _sinceLook < RecentreDelay || _motor.Speed < 1f) return 0f;
            float difference = Mathf.DeltaAngle(yaw, _motor.transform.eulerAngles.y);
            return Mathf.Abs(difference) > 150f ? 0f : difference * (1f - Mathf.Exp(-Time.deltaTime * 0.8f));
        }

        private void FollowPosture()
        {
            Vector3 wanted = Vector3.up * Mathf.Lerp(_standingHeight, _crouchedHeight, _motor.Crouch);
            if (_partner != null) wanted = (_partner.position - _motor.transform.position) * 0.5f + Vector3.up * _dialogueHeight;
            bool posture = _partner == null && new Vector2(_offset.x, _offset.z).sqrMagnitude < 1e-3f;
            _offset = Vector3.SmoothDamp(_offset, wanted, ref _offsetVelocity, posture ? 0.09f : 0.3f);
            _target.position = _motor.transform.position + _offset;
        }

        private void TurnToSpeakers()
        {
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 3.2f);
            InputAxis yaw = _orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + Mathf.DeltaAngle(yaw.Value, _dialogueYaw) * blend);
            _orbit.HorizontalAxis = yaw;
            InputAxis pitch = _orbit.VerticalAxis;
            pitch.Value = Mathf.Lerp(pitch.Value, 7f, blend);
            _orbit.VerticalAxis = pitch;
        }

        private void Widen()
        {
            bool sprinting = _motor.Speed > _motor.Settings.RunSpeed + 0.6f && !_settings.IsOn(SettingId.ReducedMotion);
            float previous = _widening;
            _widening = Mathf.SmoothDamp(_widening, sprinting ? _sprintWidening : 0f, ref _wideningVelocity, 0.35f);
            if (!Mathf.Approximately(previous, _widening)) ApplyLens();
        }

        private void ApplyLens()
        {
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = _settings[SettingId.FieldOfView] + _widening;
            _camera.Lens = lens;
        }
    }
}
