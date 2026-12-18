using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>A bounded cloth movement on the free ends. The collar stays attached to the chest.</summary>
    internal sealed class ScarfMotion : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private Animator _animator;
        private Transform _ends;
        private Quaternion _rest;
        private float _pitch, _sway;

        public void Bind(Animator animator, Transform ends)
        {
            _animator = animator;
            _ends = ends;
            _rest = ends.localRotation;
        }

        private void LateUpdate()
        {
            if (_ends == null || !_animator.isInitialized) return;
            float time = _animator.updateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (time <= 0f) return;
            float pace = Mathf.InverseLerp(0.7f, 6.5f, _animator.GetFloat(Speed));
            float phase = Mathf.Repeat(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f) * 2f * Mathf.PI;
            float damping = 1f - Mathf.Exp(-time * 9f);
            _pitch = Mathf.Lerp(_pitch, (-4f + 2f * Mathf.Cos(phase * 2f)) * pace, damping);
            _sway = Mathf.Lerp(_sway, 3f * Mathf.Sin(phase) * pace, damping);
            _ends.localRotation = _rest * Quaternion.Euler(_pitch, 0f, _sway);
        }
    }
}
