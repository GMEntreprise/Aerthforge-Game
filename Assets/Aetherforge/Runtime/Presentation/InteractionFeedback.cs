using Aetherforge.Audio;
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

        /// <summary>Only resources chime: a door or a villager does not need to announce itself.</summary>
        private void OnTargetChanged(IInteractable target)
        {
            if (!(target is ResourcePickup) || target == _announced) return;
            _announced = target;
            _source.PlayOneShot(_bank.Discover, 0.5f);
        }

        private void OnStarted(IInteractable target)
        {
            if (target is ResourcePickup) _source.PlayOneShot(_bank.Gather, 0.6f);
        }

        private void OnCompleted(IInteractable target, InteractionReport report)
        {
            if (report.Gained != null && report.Gained.Length > 0) _source.PlayOneShot(_bank.Collect);
            else if (!report.Success && !(target is Door)) _source.PlayOneShot(_bank.Denied);
        }
    }
}
