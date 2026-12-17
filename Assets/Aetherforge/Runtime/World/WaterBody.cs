using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>
    /// The valley's open water (phase 1.6C): a flat surface over the terrain wherever the bed lies below it, the stream
    /// and its deep pool. The fountain's basin is not part of it: nobody swims there.
    /// </summary>
    public sealed class WaterBody : MonoBehaviour
    {
        [SerializeField] private float _level = -0.5f;
        [SerializeField] private Terrain _terrain;

        public static WaterBody Current { get; private set; }
        public float Level => _level;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>The surface and the bottom under a point; false where there is no water.</summary>
        public bool TryDepth(Vector3 position, out float surface, out float floor)
        {
            surface = _level;
            floor = _terrain.SampleHeight(position) + _terrain.transform.position.y;
            return floor < _level - 0.02f;
        }
    }
}
