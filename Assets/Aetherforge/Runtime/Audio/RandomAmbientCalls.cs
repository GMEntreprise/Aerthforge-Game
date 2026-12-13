using UnityEngine;

namespace Aetherforge.Audio
{
    /// <summary>Birds answering each other around the listener, never with a fixed rhythm.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class RandomAmbientCalls : MonoBehaviour
    {
        [SerializeField] private AudioClip[] _clips;
        [SerializeField] private Vector2 _interval = new Vector2(2.5f, 9f);

        private AudioSource _source;
        private float _wait;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _wait = Random.Range(0f, _interval.y);
        }

        private void Update()
        {
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = Random.Range(_interval.x, _interval.y);
            _source.pitch = Random.Range(0.88f, 1.12f);
            _source.PlayOneShot(_clips[Random.Range(0, _clips.Length)], Random.Range(0.4f, 1f));
        }
    }
}
