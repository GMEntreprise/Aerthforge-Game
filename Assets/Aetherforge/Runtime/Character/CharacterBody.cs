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

        public IReadOnlyList<SkinnedMeshRenderer> Parts => _parts;
        public Animator Animator => _animator != null ? _animator : _animator = GetComponent<Animator>();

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
            if (!from.isInitialized || !to.isInitialized) return;
            foreach (AnimatorControllerParameter parameter in from.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Float) to.SetFloat(parameter.nameHash, from.GetFloat(parameter.nameHash));
                else if (parameter.type == AnimatorControllerParameterType.Bool) to.SetBool(parameter.nameHash, from.GetBool(parameter.nameHash));
            }
            AnimatorStateInfo state = from.GetCurrentAnimatorStateInfo(0);
            to.Play(state.fullPathHash, 0, state.normalizedTime);
        }
    }
}
