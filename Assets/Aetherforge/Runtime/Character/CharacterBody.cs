using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>One rigged body and its switchable parts.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterBody : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer[] _parts = Array.Empty<SkinnedMeshRenderer>();

        private Dictionary<string, SkinnedMeshRenderer> _byName;
        private Animator _animator;
        private RuntimeAnimatorController _sourceController;
        private AnimatorOverrideController _restOverride;
        private string _posture;

        public IReadOnlyList<SkinnedMeshRenderer> Parts => _parts;
        public Animator Animator => _animator != null ? _animator : _animator = GetComponent<Animator>();

        private IdentityPosture _profile;
        private AnimationClip _guard;

        private Quaternion? _authoredFacing;

        internal void AlignModel(float yaw)
        {
            _authoredFacing ??= transform.localRotation;
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * _authoredFacing.Value;
        }

        internal void ApplyPosture(IdentityPosture posture)
        {
            if (_posture == posture.Name) return;
            _posture = posture.Name;
            _profile = posture;
            ApplyOverrides();
        }

        internal void SetPreviewGuard(AnimationClip guard)
        {
            if (_guard == guard) return;
            _guard = guard;
            ApplyOverrides();
        }

        private void ApplyOverrides()
        {
            Animator animator = Animator;
            if (_restOverride == null || animator.runtimeAnimatorController != _restOverride)
                _sourceController = animator.runtimeAnimatorController;
            AnimationClip rest = _profile.Rest;
            AnimationClip run = _profile.Run, sprint = _profile.Sprint;
            if (!animator.isHuman || _sourceController == null || (rest == null && run == null && sprint == null && _guard == null))
            {
                ReleaseOverride();
                return;
            }

            var inherited = _sourceController as AnimatorOverrideController;
            if (_restOverride == null)
                _restOverride = new AnimatorOverrideController(inherited != null ? inherited.runtimeAnimatorController : _sourceController);

            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(_restOverride.overridesCount);
            if (inherited != null) inherited.GetOverrides(clips);
            else foreach (AnimationClip source in _sourceController.animationClips)
            {
                if (!clips.Exists(pair => pair.Key == source))
                    clips.Add(new KeyValuePair<AnimationClip, AnimationClip>(source, source));
            }

            Replace("Idle_17", rest);
            Replace("Jog_Fwd_Loop", run);
            Replace("Sprint_Loop", sprint);
            Replace("Sword_And_Shield_Idle", _guard);
            _restOverride.ApplyOverrides(clips);
            if (animator.runtimeAnimatorController != _restOverride) animator.runtimeAnimatorController = _restOverride;

            void Replace(string name, AnimationClip clip)
            {
                if (clip == null) return;
                int index = clips.FindIndex(pair => pair.Key.name == name);
                if (index >= 0) clips[index] = new KeyValuePair<AnimationClip, AnimationClip>(clips[index].Key, clip);
            }
        }

        private void ReleaseOverride()
        {
            if (_restOverride == null) return;
            if (Animator.runtimeAnimatorController == _restOverride) Animator.runtimeAnimatorController = _sourceController;
            Destroy(_restOverride);
            _restOverride = null;
        }

        private void OnDestroy()
        {
            if (_restOverride != null) Destroy(_restOverride);
        }

        public SkinnedMeshRenderer Find(string part)
        {
            if (_byName == null)
            {
                _byName = new Dictionary<string, SkinnedMeshRenderer>(StringComparer.Ordinal);
                foreach (SkinnedMeshRenderer renderer in _parts) _byName.Add(renderer.name, renderer);
            }
            return _byName.TryGetValue(part, out SkinnedMeshRenderer found) ? found : throw new ArgumentException(name + " has no part " + part);
        }

        public bool IsShown(string part) => Find(part).enabled;

        public void Show(HashSet<string> visible)
        {
            foreach (SkinnedMeshRenderer renderer in _parts) renderer.enabled = visible.Contains(renderer.name);
        }

        /// <summary>Carries the animation state over so that changing body does not restart the pose.</summary>
        public void MatchPose(CharacterBody other)
        {
            Animator from = other.Animator, to = Animator;
            if (!to.isInitialized) to.Update(0f);
            if (!from.isInitialized || !to.isInitialized) return;
            AnimatorControllerParameter[] sourceParameters = from.parameters;
            foreach (AnimatorControllerParameter parameter in to.parameters)
            {
                if (!Array.Exists(sourceParameters, old => old.nameHash == parameter.nameHash && old.type == parameter.type))
                    continue;
                if (parameter.type == AnimatorControllerParameterType.Float) to.SetFloat(parameter.nameHash, from.GetFloat(parameter.nameHash));
                else if (parameter.type == AnimatorControllerParameterType.Bool) to.SetBool(parameter.nameHash, from.GetBool(parameter.nameHash));
            }
            AnimatorStateInfo state = from.GetCurrentAnimatorStateInfo(0);
            if (to.HasState(0, state.fullPathHash)) to.Play(state.fullPathHash, 0, state.normalizedTime);
            to.Update(0f);
        }
    }
}
