using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>
    /// Provenance of a model placed in the world: the entry of the source manifest it was made from
    /// (Documentation/Assets/MANIFESTE_3D.csv). Lets tests and the manifest prove which sources are really used.
    /// </summary>
    public sealed class SourceAsset : MonoBehaviour
    {
        [SerializeField] private string _manifestId;
        [SerializeField] private string _sha256;

        public string ManifestId => _manifestId;
        public string Sha256 => _sha256;
    }
}
