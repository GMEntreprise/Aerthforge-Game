using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// A place where the player can drink: a gentle river bank or the fountain basin. The water point is real
    /// water at reach; the spot faces it and its stand position is dry, flat ground.
    /// </summary>
    public sealed class WaterSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _id;
        [SerializeField] private Transform _water;
        /// <summary>Kneel at a river bank, lean over a fountain rim.</summary>
        [SerializeField] private bool _kneel = true;
        [SerializeField] private ParticleSystem _ripple;
        [SerializeField] private AudioSource _sound;

        public string Id => _id;
        public Vector3 Water => _water.position;
        public bool Kneel => _kneel;
        public Vector3 Stand => transform.position;

        public string PromptKey => "interaction.drink";
        /// <summary>The bank, where the player looks and reaches from; the water itself may be hidden below its edge.</summary>
        public Vector3 FocusPoint => transform.position + Vector3.up * 0.6f;
        public bool IsAvailable => isActiveAndEnabled;
        public float Duration => 2.9f;
        public InteractionGesture Gesture => _kneel ? InteractionGesture.Drink : InteractionGesture.DrinkStanding;

        /// <summary>From the dry side, within a few steps of the stand position: never through a wall or across the stream.</summary>
        public bool Begin(InteractionAttempt attempt)
        {
            Vector3 offset = attempt.From - transform.position;
            offset.y = 0f;
            return attempt.HasLineOfSight && offset.magnitude < 2.6f && Vector3.Dot(offset, transform.forward) < 0.4f;
        }

        public void Touch()
        {
            if (_ripple) _ripple.Play();
            if (_sound) _sound.Play();
        }

        public InteractionReport Complete() => InteractionReport.Silent;
        public void Cancel() { }
    }
}
