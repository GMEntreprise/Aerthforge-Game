using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>Remembers that the player has been here.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ExploredPlace : MonoBehaviour
    {
        [SerializeField] private string _placeId;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) GameContext.Current.State.Explore(_placeId);
        }
    }
}
