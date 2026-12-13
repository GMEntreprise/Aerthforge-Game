using Aetherforge.Character;
using Unity.Cinemachine;
using UnityEngine;

namespace Aetherforge.CameraRig
{
    /// <summary>Drives the orbit of the Cinemachine camera. Runs before the brain's LateUpdate.</summary>
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineOrbitalFollow _orbit;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private float _mouseDegreesPerPixel = 0.12f;
        [SerializeField] private float _stickDegreesPerSecond = 170f;
        [SerializeField] private Vector2 _distanceRange = new Vector2(2.5f, 6.5f);
        [SerializeField] private float _distance = 4.5f;
        [SerializeField] private float _zoomStep = 0.5f;
        [SerializeField] private float _zoomSmoothTime = 0.15f;

        private float _zoomVelocity;

        public float Sensitivity { get; set; } = 1f;

        private void Update()
        {
            if (!_input.GameplayEnabled) return;
            Vector2 look = _input.Look * Sensitivity;
            look *= _input.LookIsRate ? _stickDegreesPerSecond * Time.deltaTime : _mouseDegreesPerPixel;

            InputAxis yaw = _orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + look.x);
            _orbit.HorizontalAxis = yaw;

            InputAxis pitch = _orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - look.y);
            _orbit.VerticalAxis = pitch;

            float zoom = _input.Zoom;
            if (Mathf.Abs(zoom) > 0.01f)
                _distance = Mathf.Clamp(_distance - Mathf.Sign(zoom) * _zoomStep, _distanceRange.x, _distanceRange.y);
            _orbit.Radius = Mathf.SmoothDamp(_orbit.Radius, _distance, ref _zoomVelocity, _zoomSmoothTime);
        }
    }
}
