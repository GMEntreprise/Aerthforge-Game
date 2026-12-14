using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>A place in a resident's day: where to stand and what to look at while working or watching.</summary>
    public sealed class ResidentSpot : MonoBehaviour
    {
        [SerializeField] private string _id;
        [SerializeField] private Transform _lookAt;

        public string Id => _id;
        public Vector3 Position => transform.position;
        public Vector3 Facing => transform.forward;
        public Vector3? LookAt => _lookAt != null ? _lookAt.position : (Vector3?)null;
    }
}
