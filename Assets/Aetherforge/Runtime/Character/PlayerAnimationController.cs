using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Mirrors authoritative movement state into the Animator. Computes no gameplay value.</summary>
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int VerticalVelocity = Animator.StringToHash("VerticalVelocity");
        private static readonly int Jump = Animator.StringToHash("Jump");
        private static readonly int Gathering = Animator.StringToHash("Gathering");

        [SerializeField] private Animator _animator;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField, Range(0f, 0.3f)] private float _speedDamping = 0.08f;

        private void OnEnable() => _motor.Jumped += OnJumped;
        private void OnDisable() => _motor.Jumped -= OnJumped;

        public void SetGathering(bool value) => _animator.SetBool(Gathering, value);

        private void OnJumped() => _animator.SetTrigger(Jump);

        private void LateUpdate()
        {
            _animator.SetFloat(Speed, _motor.Speed, _speedDamping, Time.deltaTime);
            _animator.SetFloat(VerticalVelocity, _motor.VerticalVelocity);
            _animator.SetBool(Grounded, _motor.IsGrounded);
        }
    }
}
