using UnityEngine;

namespace Aetherforge.Audio
{
    /// <summary>Declares what a solid object sounds like when walked on.</summary>
    public sealed class SurfaceMarker : MonoBehaviour
    {
        [SerializeField] private GroundSurface _surface = GroundSurface.Stone;
        public GroundSurface Surface => _surface;
    }
}
