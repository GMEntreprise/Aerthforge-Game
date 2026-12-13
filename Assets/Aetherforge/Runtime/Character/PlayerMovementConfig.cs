using Aetherforge.Domain.Movement;
using UnityEngine;

namespace Aetherforge.Character
{
    [CreateAssetMenu(menuName = "Aetherforge/Player Movement")]
    public sealed class PlayerMovementConfig : ScriptableObject
    {
        [SerializeField] private MovementSettings _settings = new MovementSettings();
        [SerializeField, Range(1f, 89f)] private float _maxSlope = 45f;
        [SerializeField, Range(0f, 1f)] private float _stepOffset = 0.3f;
        [SerializeField, Range(0.01f, 0.5f)] private float _turnSmoothTime = 0.09f;
        [SerializeField] private float _recoveryHeight = -15f;
        [SerializeField, Range(0.8f, 1.5f)] private float _crouchHeight = 1.15f;
        [SerializeField, Range(0.05f, 0.6f)] private float _crouchTime = 0.22f;

        public MovementSettings Settings => _settings;
        public float MaxSlope => _maxSlope;
        public float StepOffset => _stepOffset;
        public float TurnSmoothTime => _turnSmoothTime;
        public float RecoveryHeight => _recoveryHeight;
        public float CrouchHeight => _crouchHeight;
        public float CrouchTime => _crouchTime;

        private void OnValidate()
        {
            foreach (string error in _settings.Validate()) Debug.LogError(name + ": " + error, this);
        }
    }
}
