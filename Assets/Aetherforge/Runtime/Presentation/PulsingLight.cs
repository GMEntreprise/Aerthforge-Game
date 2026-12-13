using UnityEngine;

namespace Aetherforge.Presentation
{
    /// <summary>Slow breathing glow with a gentle hover, for living crystals.</summary>
    public sealed class PulsingLight : MonoBehaviour
    {
        [SerializeField] private Light _light;
        [SerializeField] private Vector2 _intensity = new Vector2(2f, 5f);
        [SerializeField] private float _period = 2.8f;

        private void Update()
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / _period);
            _light.intensity = Mathf.Lerp(_intensity.x, _intensity.y, wave);
        }
    }
}
