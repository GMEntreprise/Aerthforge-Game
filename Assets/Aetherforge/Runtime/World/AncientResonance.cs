using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>The arch runes wake gently as someone comes near.</summary>
    public sealed class AncientResonance : MonoBehaviour
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Transform _visitor;
        [SerializeField] private Renderer[] _runes;
        [SerializeField] private Light _glow;
        [SerializeField] private Vector2 _range = new Vector2(4f, 15f);
        [SerializeField] private float _awakened = 3.2f;

        private MaterialPropertyBlock _block;
        private Color[] _base;
        private int[] _slots;
        private float _level = -1f;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _base = new Color[_runes.Length];
            _slots = new int[_runes.Length];
            for (int i = 0; i < _runes.Length; i++)
            {
                Material[] materials = _runes[i].sharedMaterials;
                _slots[i] = Mathf.Max(0, System.Array.FindIndex(materials, m => m.name.Contains("Rune")));
                _base[i] = materials[_slots[i]].GetColor(Emission);
            }
        }

        private void Update()
        {
            float near = 1f - Mathf.InverseLerp(_range.x, _range.y, Vector3.Distance(_visitor.position, transform.position));
            float target = near * (0.85f + 0.15f * Mathf.Sin(Time.time * 1.7f));
            float level = Mathf.MoveTowards(Mathf.Max(0f, _level), target, Time.deltaTime * 0.6f);
            if (Mathf.Abs(level - _level) < 0.002f) return;
            _level = level;
            for (int i = 0; i < _runes.Length; i++)
            {
                _block.SetColor(Emission, _base[i] * (1f + (_awakened - 1f) * level));
                _runes[i].SetPropertyBlock(_block, _slots[i]);
            }
            _glow.intensity = 3f * level;
        }
    }
}
