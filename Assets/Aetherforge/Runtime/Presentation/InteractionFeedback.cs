using Aetherforge.Audio;
using Aetherforge.Domain.Interaction;
using Aetherforge.Interaction;
using UnityEngine;

namespace Aetherforge.Presentation
{
    /// <summary>Sound for interactions. Reacts to results; never decides them.</summary>
    public sealed class InteractionFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private AudioSource _source;
        [SerializeField] private SoundBank _bank;

        private IInteractable _announced;

        private void OnEnable()
        {
            _interactor.TargetChanged += OnTargetChanged;
            _interactor.Started += OnStarted;
            _interactor.Completed += OnCompleted;
        }

        private void OnDisable()
        {
            _interactor.TargetChanged -= OnTargetChanged;
            _interactor.Started -= OnStarted;
            _interactor.Completed -= OnCompleted;
        }

        private void OnTargetChanged(IInteractable target)
        {
            if (target == null || target == _announced) return;
            _announced = target;
            _source.PlayOneShot(_bank.Discover, 0.5f);
        }

        private void OnStarted(IInteractable target) => _source.PlayOneShot(_bank.Gather, 0.6f);

        private void OnCompleted(IInteractable target, GatherResult result) =>
            _source.PlayOneShot(result == GatherResult.Collected ? _bank.Collect : _bank.Denied);
    }
}
